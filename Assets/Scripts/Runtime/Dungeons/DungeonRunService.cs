using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;

namespace SuperTower.Runtime.Dungeons
{
    public sealed class DungeonRunService
    {
        private readonly GameDataStore store;
        private readonly CharacterInstanceFactory characterFactory;
        private readonly CharacterAttributeCalculator attributeCalculator;
        private readonly BattleSimulator battleSimulator;
        private readonly RewardSettlementService rewardSettlement;

        public DungeonRunService(GameDataStore store, RewardSettlementService rewardSettlement, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.rewardSettlement = rewardSettlement ?? throw new ArgumentNullException(nameof(rewardSettlement));
            characterFactory = new CharacterInstanceFactory(store, seed);
            attributeCalculator = new CharacterAttributeCalculator(store);
            battleSimulator = new BattleSimulator(store);
        }

        public DungeonRunResult Run(PlayerRuntimeState state, string dungeonId, int stageIndex, int requestedRuns, List<CharacterInstance> team)
        {
            var result = CreatePlan(state, dungeonId, stageIndex, requestedRuns, team);
            if (!result.Success)
            {
                return result;
            }

            foreach (var record in result.Records)
            {
                if (!BeginRun(state, result, out var reason))
                {
                    result.StopReason = reason;
                    break;
                }

                SettleRecord(state, result, record);
            }

            return result;
        }

        public DungeonRunResult CreatePlan(PlayerRuntimeState state, string dungeonId, int stageIndex, int requestedRuns, List<CharacterInstance> team)
        {
            var result = new DungeonRunResult
            {
                DungeonId = dungeonId,
                StageIndex = stageIndex,
                RequestedRuns = Math.Max(1, requestedRuns),
            };

            if (!ValidateStart(state, dungeonId, stageIndex, team, out var dungeon, out var stage, out var failReason))
            {
                result.Success = false;
                result.StopReason = failReason;
                return result;
            }

            var maxFailures = requestedRuns >= 30 ? 3 : 1;
            var isRepeat = dungeon.RewardMode == "Repeat";
            var runCount = isRepeat ? Math.Max(1, requestedRuns) : 1;
            if (stage.StaminaCost > 0)
            {
                runCount = Math.Min(runCount, Math.Max(0, state.Stamina / stage.StaminaCost));
                if (runCount <= 0)
                {
                    result.Success = false;
                    result.StopReason = "体力不足";
                    return result;
                }
            }

            for (var runIndex = 1; runIndex <= runCount; runIndex++)
            {
                var run = RunOneClear(dungeon, stage, team, runIndex, runCount);
                result.Records.Add(run);
                if (run.Win)
                {
                    continue;
                }

                if (CountPlanFailures(result) >= maxFailures)
                {
                    result.StopReason = "失败次数达到上限";
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(result.StopReason))
            {
                result.StopReason = result.Records.Count >= runCount ? "挑战完成" : "挑战停止";
            }

            result.Success = result.Records.Count > 0;
            return result;
        }

        public bool BeginRun(PlayerRuntimeState state, DungeonRunResult result, out string reason)
        {
            reason = string.Empty;
            if (!ResolveStage(result, out _, out var stage, out reason))
            {
                return false;
            }

            if (stage.StaminaCost <= 0)
            {
                return true;
            }

            if (state.Stamina < stage.StaminaCost)
            {
                reason = "体力不足";
                return false;
            }

            state.Stamina -= stage.StaminaCost;
            result.StaminaSpent += stage.StaminaCost;
            return true;
        }

        public void SettleRecord(PlayerRuntimeState state, DungeonRunResult result, DungeonRunRecord record)
        {
            if (state == null || result == null || record == null)
            {
                return;
            }

            if (!ResolveStage(result, out var dungeon, out var stage, out _))
            {
                return;
            }

            result.CompletedRuns++;
            if (!record.Win)
            {
                result.FailedRuns++;
                return;
            }

            result.WinRuns++;
            if (dungeon.RewardMode == "Repeat")
            {
                var firstClearReward = GetHighestClearedStage(state, dungeon.Id) < stage.StageIndex;
                rewardSettlement.GrantDropTable(state, record.Rewards, stage.DropTableId, firstClearReward);
                AddRewards(result.TotalRewards, record.Rewards);
                MarkDungeonCleared(state, dungeon.Id, stage.StageIndex);
            }
            else
            {
                GrantElementTowerReward(state, result, record, dungeon.Id, stage.StageIndex);
                var firstClearReward = GetHighestClearedStage(state, dungeon.Id) < stage.StageIndex;
                rewardSettlement.GrantDropTable(state, record.Rewards, stage.DropTableId, firstClearReward);
                result.TotalRewards.PermanentReputation += record.Rewards.PermanentReputation;
                result.TotalRewards.SeasonReputation += record.Rewards.SeasonReputation;
                MarkDungeonCleared(state, dungeon.Id, stage.StageIndex);
            }
        }

        private DungeonRunRecord RunOneClear(DungeonDefinitionRecord dungeon, DungeonStageRecord stage, List<CharacterInstance> team, int runIndex, int totalRuns)
        {
            var record = new DungeonRunRecord
            {
                RunIndex = runIndex,
                TotalRuns = totalRuns,
            };

            var carryoverHp = new Dictionary<string, int>(StringComparer.Ordinal);
            var carryoverBuffs = new Dictionary<string, List<BattleBuffState>>(StringComparer.Ordinal);
            for (var substage = 1; substage <= 5; substage++)
            {
                var setup = CreateBattleSetup(dungeon, stage, substage, team, carryoverHp, carryoverBuffs);
                var battle = battleSimulator.Simulate(setup.Players, setup.Enemies, setup.Options);
                battle.EncounterType = setup.EncounterType;
                record.Setups.Add(setup);
                record.Battles.Add(battle);
                record.LastSubStage = substage;
                if (battle.Status != BattleResultStatus.PlayerWin)
                {
                    record.Win = false;
                    return record;
                }

                SaveCarryover(battle, carryoverHp, carryoverBuffs);
            }

            record.Win = true;
            return record;
        }

        private TowerBattleSetup CreateBattleSetup(
            DungeonDefinitionRecord dungeon,
            DungeonStageRecord stage,
            int substage,
            List<CharacterInstance> team,
            Dictionary<string, int> carryoverHp,
            Dictionary<string, List<BattleBuffState>> carryoverBuffs)
        {
            var encounterKey = dungeon.Id + ":" + stage.StageIndex + ":" + substage;
            if (!store.DungeonEncounterByKey.TryGetValue(encounterKey, out var encounter))
            {
                throw new InvalidOperationException("Missing dungeon encounter: " + encounterKey);
            }

            if (!store.DungeonEnemyGroupsByGroupId.TryGetValue(encounter.EnemyGroupId, out var group))
            {
                throw new InvalidOperationException("Missing dungeon enemy group: " + encounter.EnemyGroupId);
            }

            var players = CloneTeam(team);
            var enemies = new List<CharacterInstance>();
            group.Sort((left, right) => left.SlotIndex.CompareTo(right.SlotIndex));
            foreach (var row in group)
            {
                var enemy = characterFactory.CreateEnemyBattleCharacter(
                    row.CharacterModelId,
                    Math.Max(1, encounter.EnemyLevel),
                    row.Row,
                    row.Column,
                    1f,
                    store.SplitIds(row.SkillOverride),
                    row.EnemyType);
                if (row.EnemyType == "精英" || row.EnemyType == "首领")
                {
                    enemy.Profession = RuntimeGameRules.ProfessionAllRound;
                }

                enemy.HpStatMultiplier = Math.Max(0.01f, row.HpMultiplier);
                enemy.AtkStatMultiplier = Math.Max(0.01f, row.AtkMultiplier);
                ApplyEncounterEnemyMultiplier(enemy, encounter);
                enemies.Add(enemy);
            }

            var options = new BattleOptions
            {
                RoundLimit = 220,
            };
            foreach (var item in carryoverHp)
            {
                options.InitialPlayerHpByCharacterId[item.Key] = item.Value;
            }
            foreach (var item in carryoverBuffs)
            {
                options.InitialPlayerBuffsByCharacterId[item.Key] = item.Value;
            }

            return new TowerBattleSetup
            {
                Players = players,
                Enemies = enemies,
                Options = options,
                EncounterType = encounter.EncounterType,
                SubStageIndex = substage,
                EncounterLevel = encounter.EnemyLevel,
            };
        }

        private void ApplyEncounterEnemyMultiplier(CharacterInstance enemy, DungeonEncounterRecord encounter)
        {
            var hpMultiplier = Math.Max(0.01f, encounter.EnemyHpMultiplier);
            var atkMultiplier = Math.Max(0.01f, encounter.EnemyAtkMultiplier);
            enemy.HpStatMultiplier *= hpMultiplier;
            enemy.AtkStatMultiplier *= atkMultiplier;
            attributeCalculator.RefreshRating(enemy);
        }

        private static List<CharacterInstance> CloneTeam(List<CharacterInstance> team)
        {
            var result = new List<CharacterInstance>();
            foreach (var character in team)
            {
                if (character == null)
                {
                    continue;
                }

                result.Add(character);
            }

            return result;
        }

        private static void SaveCarryover(BattleResult battle, Dictionary<string, int> hp, Dictionary<string, List<BattleBuffState>> buffs)
        {
            hp.Clear();
            buffs.Clear();
            foreach (var unit in battle.FinalUnits)
            {
                if (unit == null || unit.Side != BattleSide.Player)
                {
                    continue;
                }

                var id = StripPlayerUnitPrefix(unit.UnitId);
                hp[id] = unit.CurrentHp;
                buffs[id] = unit.Buffs ?? new List<BattleBuffState>();
            }
        }

        private static string StripPlayerUnitPrefix(string unitId)
        {
            const string prefix = "player:";
            return !string.IsNullOrWhiteSpace(unitId) && unitId.StartsWith(prefix, StringComparison.Ordinal)
                ? unitId.Substring(prefix.Length)
                : unitId;
        }

        private void GrantElementTowerReward(PlayerRuntimeState state, DungeonRunResult result, DungeonRunRecord record, string dungeonId, int stageIndex)
        {
            if (GetHighestClearedStage(state, dungeonId) >= stageIndex)
            {
                return;
            }

            var diamond = stageIndex % 5 == 0 ? 200 : 50;
            var gold = (stageIndex + 9) * 20;
            state.Diamond += diamond;
            state.Gold += gold;
            result.TotalRewards.Diamond += diamond;
            result.TotalRewards.Gold += gold;
            record.Rewards.Diamond += diamond;
            record.Rewards.Gold += gold;
        }

        private static void AddRewards(RewardResult total, RewardResult add)
        {
            if (total == null || add == null)
            {
                return;
            }

            total.Gold += add.Gold;
            total.Diamond += add.Diamond;
            total.Exp += add.Exp;
            total.PermanentReputation += add.PermanentReputation;
            total.SeasonReputation += add.SeasonReputation;
            total.StageAdvanced = total.StageAdvanced || add.StageAdvanced;
            total.CharacterBagFull = total.CharacterBagFull || add.CharacterBagFull;
            total.InscriptionBagFull = total.InscriptionBagFull || add.InscriptionBagFull;
            total.Inscriptions.AddRange(add.Inscriptions);
            total.Characters.AddRange(add.Characters);
            total.FamilyPrestiges.AddRange(add.FamilyPrestiges);
        }

        private static void MarkDungeonCleared(PlayerRuntimeState state, string dungeonId, int stageIndex)
        {
            var progress = state.DungeonProgress.Find(item => item != null && item.DungeonId == dungeonId);
            if (progress == null)
            {
                progress = new DungeonProgressState { DungeonId = dungeonId };
                state.DungeonProgress.Add(progress);
            }

            progress.HighestClearedStage = Math.Max(progress.HighestClearedStage, stageIndex);
        }

        public static int GetHighestClearedStage(PlayerRuntimeState state, string dungeonId)
        {
            var progress = state == null || state.DungeonProgress == null
                ? null
                : state.DungeonProgress.Find(item => item != null && item.DungeonId == dungeonId);
            return progress == null ? 0 : Math.Max(0, progress.HighestClearedStage);
        }

        private bool ResolveStage(DungeonRunResult result, out DungeonDefinitionRecord dungeon, out DungeonStageRecord stage, out string reason)
        {
            dungeon = null;
            stage = null;
            reason = string.Empty;
            if (result == null || !store.DungeonDefinitionById.TryGetValue(result.DungeonId, out dungeon))
            {
                reason = "副本不存在";
                return false;
            }

            var key = result.DungeonId + ":" + result.StageIndex;
            if (!store.DungeonStageByKey.TryGetValue(key, out stage))
            {
                reason = "副本层数不存在";
                return false;
            }

            return true;
        }

        private static int CountPlanFailures(DungeonRunResult result)
        {
            var count = 0;
            foreach (var record in result.Records)
            {
                if (record != null && !record.Win)
                {
                    count++;
                }
            }

            return count;
        }

        private bool ValidateStart(
            PlayerRuntimeState state,
            string dungeonId,
            int stageIndex,
            List<CharacterInstance> team,
            out DungeonDefinitionRecord dungeon,
            out DungeonStageRecord stage,
            out string reason)
        {
            dungeon = null;
            stage = null;
            reason = string.Empty;
            if (state == null)
            {
                reason = "玩家状态为空";
                return false;
            }

            if (!store.DungeonDefinitionById.TryGetValue(dungeonId, out dungeon))
            {
                reason = "副本不存在";
                return false;
            }

            if (state.LegionReputation < dungeon.UnlockLegionReputation)
            {
                reason = "TXT_UI_REPUTATION_LOCK_REASON";
                return false;
            }

            if (team == null || team.Count == 0)
            {
                reason = "请先配置队伍";
                return false;
            }

            var key = dungeonId + ":" + stageIndex;
            if (!store.DungeonStageByKey.TryGetValue(key, out stage))
            {
                reason = "副本层数不存在";
                return false;
            }

            var highest = GetHighestClearedStage(state, dungeonId);
            if (stageIndex > highest + 1)
            {
                reason = "请先通关前一层";
                return false;
            }

            if (dungeon.DungeonType == "ElementTower" && !ValidateElementTowerTeam(dungeon.ElementRule, team, out reason))
            {
                return false;
            }

            return true;
        }

        private static bool ValidateElementTowerTeam(string rule, List<CharacterInstance> team, out string reason)
        {
            reason = string.Empty;
            var required = rule != null && rule.Contains("RequireWind3") ? "Wind"
                : rule != null && rule.Contains("RequireWater3") ? "Water"
                : rule != null && rule.Contains("RequireFire3") ? "Fire"
                : string.Empty;
            if (string.IsNullOrWhiteSpace(required))
            {
                return true;
            }

            var count = 0;
            foreach (var character in team)
            {
                if (character != null && character.Element == required)
                {
                    count++;
                }
            }

            if (count >= 3)
            {
                return true;
            }

            reason = "需要至少 3 名" + ElementZh(required) + "属性角色";
            return false;
        }

        private static string ElementZh(string element)
        {
            switch (element)
            {
                case "Water": return "水";
                case "Fire": return "火";
                case "Wind": return "风";
                default: return element;
            }
        }
    }

    public sealed class DungeonRunResult
    {
        public bool Success;
        public string StopReason;
        public string DungeonId;
        public int StageIndex;
        public int RequestedRuns;
        public int CompletedRuns;
        public int WinRuns;
        public int FailedRuns;
        public int StaminaSpent;
        public RewardResult TotalRewards = new RewardResult();
        public List<DungeonRunRecord> Records = new List<DungeonRunRecord>();
    }

    public sealed class DungeonRunRecord
    {
        public int RunIndex;
        public int TotalRuns;
        public int LastSubStage;
        public bool Win;
        public RewardResult Rewards = new RewardResult();
        public List<TowerBattleSetup> Setups = new List<TowerBattleSetup>();
        public List<BattleResult> Battles = new List<BattleResult>();
    }
}
