using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Tower
{
    public sealed class AutoTowerService
    {
        public const string DefaultTowerId = "tower_origin";

        private readonly GameDataStore store;

        public AutoTowerService(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public AutoTowerDefinitionRecord GetCurrentTower(PlayerRuntimeState state)
        {
            EnsureCurrentTowerId(state);
            return store.AutoTowerDefinitionById[state.CurrentAutoTowerId];
        }

        public AutoTowerProgressState GetCurrentProgress(PlayerRuntimeState state)
        {
            var tower = GetCurrentTower(state);
            return GetOrCreateProgress(state, tower.Id);
        }

        public bool SwitchTower(PlayerRuntimeState state, string towerId, out string reason)
        {
            reason = string.Empty;
            if (state == null)
            {
                reason = "Invalid player state";
                return false;
            }

            if (string.IsNullOrWhiteSpace(towerId) || !store.AutoTowerDefinitionById.TryGetValue(towerId, out var tower))
            {
                reason = "Tower not found";
                return false;
            }

            if (!IsUnlocked(state, tower))
            {
                reason = "Tower locked";
                return false;
            }

            EnsureCurrentTower(state);
            SaveMirrorProgress(state);
            state.CurrentAutoTowerId = tower.Id;
            LoadMirrorProgress(state, GetOrCreateProgress(state, tower.Id), tower);
            return true;
        }

        public bool IsUnlocked(PlayerRuntimeState state, AutoTowerDefinitionRecord tower)
        {
            if (state == null || tower == null)
            {
                return false;
            }

            if (tower.UnlockType == "Default")
            {
                return true;
            }

            if (tower.UnlockType == "TowerStage")
            {
                var sourceTowerId = string.IsNullOrWhiteSpace(tower.UnlockTowerId) ? DefaultTowerId : tower.UnlockTowerId;
                var source = GetOrCreateProgress(state, sourceTowerId);
                return source.HighestClearedStage >= Math.Max(1, tower.UnlockStage);
            }

            return false;
        }

        public void EnsureCurrentTower(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            EnsureCurrentTowerId(state);
            var progress = GetOrCreateProgress(state, state.CurrentAutoTowerId);
            LoadMirrorProgress(state, progress, store.AutoTowerDefinitionById[state.CurrentAutoTowerId]);
        }

        private void EnsureCurrentTowerId(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(state.CurrentAutoTowerId) || !store.AutoTowerDefinitionById.ContainsKey(state.CurrentAutoTowerId))
            {
                state.CurrentAutoTowerId = DefaultTowerId;
            }
        }

        public void SaveMirrorProgress(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            var towerId = string.IsNullOrWhiteSpace(state.CurrentAutoTowerId) ? DefaultTowerId : state.CurrentAutoTowerId;
            var tower = store.AutoTowerDefinitionById.TryGetValue(towerId, out var definition) ? definition : null;
            var progress = GetOrCreateProgress(state, towerId);
            progress.CurrentStage = ClampStage(state.CurrentStage, tower);
            progress.StageProgress = Math.Max(0, state.StageProgress);
            progress.NextStageReady = state.TowerNextStageReady;
            progress.BattleCarryovers = CloneCarryovers(state.BattleCarryovers);
            progress.FarmingStage = Math.Max(1, progress.FarmingStage);
        }

        public void MarkCurrentStageCleared(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            var progress = GetCurrentProgress(state);
            progress.HighestClearedStage = Math.Max(progress.HighestClearedStage, state.CurrentStage);
            progress.FarmingStage = Math.Max(1, Math.Min(progress.CurrentStage, progress.HighestClearedStage));
        }

        private AutoTowerProgressState GetOrCreateProgress(PlayerRuntimeState state, string towerId)
        {
            state.AutoTowerProgress = state.AutoTowerProgress ?? new List<AutoTowerProgressState>();
            foreach (var progress in state.AutoTowerProgress)
            {
                if (progress != null && progress.TowerId == towerId)
                {
                    return progress;
                }
            }

            var created = new AutoTowerProgressState
            {
                TowerId = towerId,
                CurrentStage = 1,
                StageProgress = 0,
                HighestClearedStage = 0,
                FarmingStage = 1,
                NextStageReady = false,
                BattleCarryovers = new List<CharacterBattleCarryoverState>(),
            };
            state.AutoTowerProgress.Add(created);
            return created;
        }

        private static void LoadMirrorProgress(PlayerRuntimeState state, AutoTowerProgressState progress, AutoTowerDefinitionRecord tower)
        {
            state.CurrentStage = ClampStage(progress.CurrentStage, tower);
            state.StageProgress = Math.Max(0, progress.StageProgress);
            state.TowerNextStageReady = progress.NextStageReady && state.CurrentStage < GetMaxStage(tower);
            state.BattleCarryovers = CloneCarryovers(progress.BattleCarryovers);
        }

        private static int ClampStage(int stage, AutoTowerDefinitionRecord tower)
        {
            return Math.Max(1, Math.Min(GetMaxStage(tower), stage <= 0 ? 1 : stage));
        }

        private static int GetMaxStage(AutoTowerDefinitionRecord tower)
        {
            return tower == null || tower.MaxStage <= 0 ? 300 : tower.MaxStage;
        }

        private static List<CharacterBattleCarryoverState> CloneCarryovers(List<CharacterBattleCarryoverState> source)
        {
            var result = new List<CharacterBattleCarryoverState>();
            if (source == null)
            {
                return result;
            }

            foreach (var carryover in source)
            {
                if (carryover == null)
                {
                    continue;
                }

                result.Add(new CharacterBattleCarryoverState
                {
                    CharacterInstanceId = carryover.CharacterInstanceId,
                    CurrentHp = carryover.CurrentHp,
                    Buffs = carryover.Buffs == null ? new List<BattleBuffState>() : new List<BattleBuffState>(carryover.Buffs),
                });
            }

            return result;
        }
    }
}
