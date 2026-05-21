using System;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.Player
{
    public sealed class PlayerStateFactory
    {
        private readonly GameDataStore store;
        private readonly CharacterInstanceFactory characterFactory;

        public PlayerStateFactory(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            characterFactory = new CharacterInstanceFactory(store, seed);
        }

        public PlayerRuntimeState CreateInitialState()
        {
            var state = new PlayerRuntimeState
            {
                Characters = characterFactory.CreateInitialCharacters(),
            };
            if (!store.TryGetConfigInt("TowerStaminaMax", out state.Stamina) || state.Stamina <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: TowerStaminaMax");
            }

            state.LastStaminaRecoverUnixSeconds = CurrentUnixSeconds();
            state.LastTerritoryGoldCollectUnixSeconds = state.LastStaminaRecoverUnixSeconds;
            state.NextCharacterInstanceIndex = state.Characters.Count;
            state.TeamPresets = new System.Collections.Generic.List<TeamPresetState>();
            state.DungeonProgress = new System.Collections.Generic.List<DungeonProgressState>();
            state.Territories = new System.Collections.Generic.List<TerritoryState>();

            foreach (var row in store.InitialPlayerData)
            {
                if (row.DataType == "Gold")
                {
                    state.Gold += row.Count;
                }
                else if (row.DataType == "Diamond")
                {
                    state.Diamond += row.Count;
                }
                else if (row.DataType == "StackableItem")
                {
                    AddStackableItem(state, row.RefId, row.Count);
                }
                else if (row.DataType == "Tower")
                {
                    state.CurrentStage = Math.Max(1, row.Count);
                    state.StageProgress = 0;
                }
            }

            state.CurrentAutoTowerId = "tower_origin";
            state.AutoTowerProgress.Add(new AutoTowerProgressState
            {
                TowerId = state.CurrentAutoTowerId,
                CurrentStage = state.CurrentStage,
                StageProgress = 0,
                HighestClearedStage = 0,
                FarmingStage = 1,
                NextStageReady = false,
            });

            return state;
        }

        private static void AddStackableItem(PlayerRuntimeState state, string itemId, int count)
        {
            if (state == null || string.IsNullOrWhiteSpace(itemId) || count <= 0)
            {
                return;
            }

            state.StackableItems = state.StackableItems ?? new System.Collections.Generic.List<StackableItemState>();
            foreach (var item in state.StackableItems)
            {
                if (item != null && item.ItemId == itemId)
                {
                    item.Count += count;
                    return;
                }
            }

            state.StackableItems.Add(new StackableItemState { ItemId = itemId, Count = count });
        }

        private static long CurrentUnixSeconds()
        {
            return (long)Math.Floor((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds);
        }
    }
}
