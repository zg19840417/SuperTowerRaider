using System;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Inventory;

namespace SuperTower.Runtime.Player
{
    public sealed class PlayerStateFactory
    {
        private readonly GameDataStore store;
        private readonly CharacterInstanceFactory characterFactory;
        private readonly InventoryService inventory;

        public PlayerStateFactory(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            characterFactory = new CharacterInstanceFactory(store, seed);
            inventory = new InventoryService(store, seed);
        }

        public PlayerRuntimeState CreateInitialState()
        {
            var state = new PlayerRuntimeState
            {
                Characters = characterFactory.CreateInitialCharacters(),
            };
            state.NextCharacterInstanceIndex = state.Characters.Count;
            state.TeamPresets = new System.Collections.Generic.List<TeamPresetState>();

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
                else if (row.DataType == "InscriptionBook")
                {
                    AddInscriptionBook(state, row.RefId, Math.Max(1, row.Count));
                }
                else if (row.DataType == "Tower")
                {
                    state.CurrentStage = Math.Max(1, row.Count);
                    state.StageProgress = 0;
                }
            }

            state.CurrentAutoTowerId = "tower_origin";
            if (store.ChapterDefinitions.Length > 0)
            {
                state.CurrentChapterId = store.ChapterDefinitions[0].ChapterId;
            }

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

        private void AddInscriptionBook(PlayerRuntimeState state, string bookId, int count)
        {
            if (state == null || string.IsNullOrWhiteSpace(bookId) || count <= 0)
            {
                return;
            }

            if (!store.InscriptionBookById.TryGetValue(bookId, out var template) || template == null || !template.Enabled)
            {
                return;
            }

            state.Inscriptions = state.Inscriptions ?? new System.Collections.Generic.List<InscriptionInstance>();
            for (var i = 0; i < count; i++)
            {
                state.Inscriptions.Add(inventory.CreateInscriptionInstance(state, template));
            }
        }

    }
}
