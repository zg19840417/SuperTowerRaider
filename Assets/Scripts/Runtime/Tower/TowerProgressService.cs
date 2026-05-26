using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Rewards;

namespace SuperTower.Runtime.Tower
{
    public sealed class TowerProgressService
    {
        private const float OriginPostBattleRecoveryHpRatio = 0.15f;
        private const string PostBattleRecoverySkillId = "post_battle_recovery";
        private readonly TowerBattleFactory battleFactory;
        private readonly RewardSettlementService rewardSettlement;
        private readonly AutoTowerService autoTowers;

        public TowerProgressService(TowerBattleFactory battleFactory, RewardSettlementService rewardSettlement, AutoTowerService autoTowers)
        {
            this.battleFactory = battleFactory;
            this.rewardSettlement = rewardSettlement;
            this.autoTowers = autoTowers;
        }

        public TowerRunResult RunMonsterBattle(PlayerRuntimeState state)
        {
            var setup = battleFactory.CreateMonsterBattle(GetCurrentStageSetId(state), state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCurrentTowerBattleRules(state, setup);
            ApplyCarryover(state, setup);
            var battle = battleFactory.Simulate(setup);
            ApplyPostBattleRecoveryIfNeeded(state, battle);
            var rewards = rewardSettlement.SettleMonsterBattle(state, battle);
            return new TowerRunResult { Setup = setup, Battle = battle, Rewards = rewards };
        }

        public TowerRunResult CreateMonsterBattle(PlayerRuntimeState state)
        {
            var setup = battleFactory.CreateMonsterBattle(GetCurrentStageSetId(state), state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCurrentTowerBattleRules(state, setup);
            ApplyCarryover(state, setup);
            var battle = battleFactory.Simulate(setup);
            ApplyPostBattleRecoveryIfNeeded(state, battle);
            return new TowerRunResult { Setup = setup, Battle = battle };
        }

        public RewardResult SettleMonsterBattle(PlayerRuntimeState state, BattleResult battle)
        {
            return rewardSettlement.SettleMonsterBattle(state, battle);
        }

        public TowerRunResult RunBossBattle(PlayerRuntimeState state)
        {
            if (!rewardSettlement.CanChallengeBoss(state))
            {
                return new TowerRunResult { BossLocked = true };
            }

            var setup = battleFactory.CreateBossBattle(GetCurrentStageSetId(state), state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCurrentTowerBattleRules(state, setup);
            ApplyCarryover(state, setup);
            var battle = battleFactory.Simulate(setup);
            var rewards = rewardSettlement.SettleBossBattle(state, battle);
            return new TowerRunResult { Setup = setup, Battle = battle, Rewards = rewards };
        }

        public TowerRunResult CreateBossBattle(PlayerRuntimeState state)
        {
            if (!rewardSettlement.CanChallengeBoss(state))
            {
                return new TowerRunResult { BossLocked = true };
            }

            var setup = battleFactory.CreateBossBattle(GetCurrentStageSetId(state), state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCurrentTowerBattleRules(state, setup);
            ApplyCarryover(state, setup);
            var battle = battleFactory.Simulate(setup);
            return new TowerRunResult { Setup = setup, Battle = battle };
        }

        public TowerRunResult CreateChapterWildBattle(PlayerRuntimeState state, ChapterWildNodeRecord wildNode)
        {
            return CreateChapterWildBattle(state, wildNode, 0);
        }

        public TowerRunResult CreateChapterWildBattle(PlayerRuntimeState state, ChapterWildNodeRecord wildNode, int completedSubStages)
        {
            var setup = battleFactory.CreateChapterWildBattle(wildNode, completedSubStages, GetTeam(state));
            var battle = battleFactory.Simulate(setup);
            return new TowerRunResult { Setup = setup, Battle = battle };
        }

        public RewardResult SettleBossBattle(PlayerRuntimeState state, BattleResult battle)
        {
            return rewardSettlement.SettleBossBattle(state, battle);
        }

        public TowerStageRunResult CreateStageRunPlan(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return new TowerStageRunResult { Success = false, StopReason = "Invalid player state" };
            }

            var stageId = state.CurrentStage;
            var team = GetTeam(state);
            if (team == null || team.Count == 0)
            {
                return new TowerStageRunResult { Success = false, StageId = stageId, StopReason = "Team is empty" };
            }

            var result = new TowerStageRunResult
            {
                Success = true,
                StageId = stageId,
                StopReason = "Challenge completed",
            };
            var carryoverHp = new Dictionary<string, int>(StringComparer.Ordinal);
            var carryoverBuffs = new Dictionary<string, List<BattleBuffState>>(StringComparer.Ordinal);
            var count = TowerStageRoute.GetSubStageCount(stageId);
            for (var completed = 0; completed < count; completed++)
            {
                var encounterType = TowerStageRoute.GetEncounterType(stageId, completed);
                var setup = encounterType == TowerStageRoute.EncounterBoss
                    ? battleFactory.CreateBossBattle(GetCurrentStageSetId(state), stageId, completed, team)
                    : battleFactory.CreateMonsterBattle(GetCurrentStageSetId(state), stageId, completed, team);
                ApplyCurrentTowerBattleRules(state, setup);
                ApplyCarryover(setup, carryoverHp, carryoverBuffs);
                var battle = battleFactory.Simulate(setup);
                if (encounterType != TowerStageRoute.EncounterBoss && IsOriginTower(state))
                {
                    ApplyPostBattleRecovery(battle, OriginPostBattleRecoveryHpRatio);
                }

                result.Records.Add(new TowerStageRunRecord
                {
                    Setup = setup,
                    Battle = battle,
                    SubStageIndex = completed + 1,
                    Boss = encounterType == TowerStageRoute.EncounterBoss,
                });

                if (battle.Status != BattleResultStatus.PlayerWin)
                {
                    result.StopReason = "Challenge failed";
                    break;
                }

                SaveCarryover(battle, carryoverHp, carryoverBuffs);
            }

            return result;
        }

        public static void ResetStageRun(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            state.StageProgress = 0;
            state.BattleCarryovers.Clear();
        }

        private static System.Collections.Generic.List<Characters.CharacterInstance> GetTeam(PlayerRuntimeState state)
        {
            return state.Characters.FindAll(character => character.TeamSlot > 0);
        }

        private static void ApplyCarryover(PlayerRuntimeState state, TowerBattleSetup setup)
        {
            if (state == null || setup == null || setup.Options == null || state.BattleCarryovers == null)
            {
                return;
            }

            foreach (var carryover in state.BattleCarryovers)
            {
                if (carryover == null || string.IsNullOrWhiteSpace(carryover.CharacterInstanceId))
                {
                    continue;
                }

                setup.Options.InitialPlayerHpByCharacterId[carryover.CharacterInstanceId] = carryover.CurrentHp;
                setup.Options.InitialPlayerBuffsByCharacterId[carryover.CharacterInstanceId] = carryover.Buffs;
            }
        }

        private static void ApplyCarryover(
            TowerBattleSetup setup,
            Dictionary<string, int> hp,
            Dictionary<string, List<BattleBuffState>> buffs)
        {
            if (setup == null || setup.Options == null)
            {
                return;
            }

            foreach (var item in hp)
            {
                setup.Options.InitialPlayerHpByCharacterId[item.Key] = item.Value;
            }

            foreach (var item in buffs)
            {
                setup.Options.InitialPlayerBuffsByCharacterId[item.Key] = item.Value;
            }
        }

        private static void SaveCarryover(
            BattleResult battle,
            Dictionary<string, int> hp,
            Dictionary<string, List<BattleBuffState>> buffs)
        {
            hp.Clear();
            buffs.Clear();
            if (battle == null || battle.FinalUnits == null)
            {
                return;
            }

            foreach (var unit in battle.FinalUnits)
            {
                if (unit == null || unit.Side != BattleSide.Player)
                {
                    continue;
                }

                var characterId = StripPlayerUnitPrefix(unit.UnitId);
                if (string.IsNullOrWhiteSpace(characterId))
                {
                    continue;
                }

                hp[characterId] = unit.CurrentHp;
                buffs[characterId] = unit.Buffs ?? new List<BattleBuffState>();
            }
        }

        private static string StripPlayerUnitPrefix(string unitId)
        {
            const string prefix = "player:";
            return !string.IsNullOrWhiteSpace(unitId) && unitId.StartsWith(prefix, StringComparison.Ordinal)
                ? unitId.Substring(prefix.Length)
                : unitId;
        }

        private void ApplyCurrentTowerBattleRules(PlayerRuntimeState state, TowerBattleSetup setup)
        {
            if (autoTowers == null || state == null || setup == null || setup.Players == null)
            {
                return;
            }

            var tower = autoTowers.GetCurrentTower(state);
            if (tower == null || tower.RuleType != "ElementCounterBuff" || string.IsNullOrWhiteSpace(tower.RuleElement))
            {
                return;
            }

            foreach (var character in setup.Players)
            {
                if (character == null || character.Element != tower.RuleElement)
                {
                    continue;
                }

                character.HpStatMultiplier = Math.Max(0f, character.HpStatMultiplier) + 0.30f;
                character.AtkStatMultiplier = Math.Max(0f, character.AtkStatMultiplier) + 0.30f;
            }
        }

        private string GetCurrentStageSetId(PlayerRuntimeState state)
        {
            return GameDataStore.ResolveStageSetId(autoTowers.GetCurrentTower(state));
        }

        private void ApplyPostBattleRecoveryIfNeeded(PlayerRuntimeState state, BattleResult battle)
        {
            if (IsOriginTower(state))
            {
                ApplyPostBattleRecovery(battle, OriginPostBattleRecoveryHpRatio);
            }
        }

        private bool IsOriginTower(PlayerRuntimeState state)
        {
            if (autoTowers == null || state == null)
            {
                return true;
            }

            var tower = autoTowers.GetCurrentTower(state);
            return tower == null || tower.RuleType == "OriginRecover";
        }

        private static void ApplyPostBattleRecovery(BattleResult battle, float hpRatio)
        {
            if (battle == null
                || battle.Status != BattleResultStatus.PlayerWin
                || battle.FinalUnits == null
                || battle.FinalUnits.Count == 0)
            {
                return;
            }

            var changes = new List<BattleTargetChangeLog>();
            foreach (var unit in battle.FinalUnits)
            {
                if (unit == null
                    || unit.Side != BattleSide.Player
                    || string.IsNullOrWhiteSpace(unit.UnitId)
                    || unit.CurrentHp <= 0)
                {
                    continue;
                }

                var maxHp = Math.Max(1, unit.MaxHp);
                var before = Math.Max(0, Math.Min(maxHp, unit.CurrentHp));
                var recover = Math.Max(1, (int)Math.Round(maxHp * hpRatio));
                var after = Math.Min(maxHp, before + recover);
                var actualRecover = after - before;
                unit.CurrentHp = after;

                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = unit.UnitId,
                    BeforeHp = before,
                    AfterHp = after,
                    MaxHp = maxHp,
                    Value = actualRecover,
                    DisplayKind = "Heal",
                });
            }

            if (changes.Count == 0)
            {
                return;
            }

            var log = new BattleActionLog
            {
                Round = Math.Max(1, battle.Rounds),
                SkillId = PostBattleRecoverySkillId,
                ActionType = "Heal",
            };

            foreach (var change in changes)
            {
                log.TargetIds.Add(change.TargetId);
                log.TargetChanges.Add(change);
            }

            battle.Logs.Add(log);
        }
    }

    public sealed class TowerRunResult
    {
        public TowerBattleSetup Setup;
        public BattleResult Battle;
        public RewardResult Rewards;
        public bool BossLocked;
    }

    public sealed class TowerStageRunResult
    {
        public bool Success;
        public string StopReason;
        public int StageId;
        public int CompletedSubStages;
        public bool Win;
        public RewardResult TotalRewards = new RewardResult();
        public List<TowerStageRunRecord> Records = new List<TowerStageRunRecord>();
    }

    public sealed class TowerStageRunRecord
    {
        public TowerBattleSetup Setup;
        public BattleResult Battle;
        public RewardResult Rewards;
        public int SubStageIndex;
        public bool Boss;
    }
}
