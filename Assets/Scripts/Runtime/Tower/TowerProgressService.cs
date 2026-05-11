using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Rewards;

namespace SuperTower.Runtime.Tower
{
    public sealed class TowerProgressService
    {
        private const float PostBattleRecoveryHpRatio = 0.20f;
        private const string PostBattleRecoverySkillId = "post_battle_recovery";
        private readonly TowerBattleFactory battleFactory;
        private readonly RewardSettlementService rewardSettlement;

        public TowerProgressService(TowerBattleFactory battleFactory, RewardSettlementService rewardSettlement)
        {
            this.battleFactory = battleFactory;
            this.rewardSettlement = rewardSettlement;
        }

        public TowerRunResult RunMonsterBattle(PlayerRuntimeState state)
        {
            var setup = battleFactory.CreateMonsterBattle(state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCarryover(state, setup);
            var battle = battleFactory.Simulate(setup);
            ApplyPostBattleRecovery(battle);
            var rewards = rewardSettlement.SettleMonsterBattle(state, battle);
            return new TowerRunResult { Setup = setup, Battle = battle, Rewards = rewards };
        }

        public TowerRunResult CreateMonsterBattle(PlayerRuntimeState state)
        {
            var setup = battleFactory.CreateMonsterBattle(state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCarryover(state, setup);
            var battle = battleFactory.Simulate(setup);
            ApplyPostBattleRecovery(battle);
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

            var setup = battleFactory.CreateBossBattle(state.CurrentStage, state.StageProgress, GetTeam(state));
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

            var setup = battleFactory.CreateBossBattle(state.CurrentStage, state.StageProgress, GetTeam(state));
            ApplyCarryover(state, setup);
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
                return new TowerStageRunResult { Success = false, StopReason = "玩家状态为空" };
            }

            var stageId = state.CurrentStage;
            var team = GetTeam(state);
            if (team == null || team.Count == 0)
            {
                return new TowerStageRunResult { Success = false, StageId = stageId, StopReason = "请先配置主线队伍" };
            }

            var result = new TowerStageRunResult
            {
                Success = true,
                StageId = stageId,
                StopReason = "挑战完成",
            };
            var carryoverHp = new Dictionary<string, int>(StringComparer.Ordinal);
            var carryoverBuffs = new Dictionary<string, List<BattleBuffState>>(StringComparer.Ordinal);
            var count = TowerStageRoute.GetSubStageCount(stageId);
            for (var completed = 0; completed < count; completed++)
            {
                var encounterType = TowerStageRoute.GetEncounterType(stageId, completed);
                var setup = encounterType == TowerStageRoute.EncounterBoss
                    ? battleFactory.CreateBossBattle(stageId, completed, team)
                    : battleFactory.CreateMonsterBattle(stageId, completed, team);
                ApplyCarryover(setup, carryoverHp, carryoverBuffs);
                var battle = battleFactory.Simulate(setup);
                if (encounterType != TowerStageRoute.EncounterBoss)
                {
                    ApplyPostBattleRecovery(battle);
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
                    result.StopReason = "挑战失败";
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

        private static void ApplyPostBattleRecovery(BattleResult battle)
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
                var recover = Math.Max(1, (int)Math.Round(maxHp * PostBattleRecoveryHpRatio));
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
