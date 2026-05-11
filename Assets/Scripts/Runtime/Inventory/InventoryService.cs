using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Inventory
{
    public sealed class InventoryService
    {
        private readonly GameDataStore store;
        private readonly CharacterAttributeCalculator attributeCalculator;
        private readonly Random random;

        public InventoryService(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            attributeCalculator = new CharacterAttributeCalculator(store);
            random = seed == 0 ? new Random() : new Random(seed);
        }

        public InventoryOperationResult SellInscriptionBook(PlayerRuntimeState state, string inscriptionBookId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var stack = state.InscriptionBookBag.Find(item => item != null && item.InscriptionBookId == inscriptionBookId);
            if (stack == null || stack.Count <= 0)
            {
                return Fail("印记书不存在");
            }

            var gold = 0;
            if (store.InscriptionBookById.TryGetValue(stack.InscriptionBookId, out var record))
            {
                gold = Math.Max(0, record.SellGold);
            }

            stack.Count--;
            if (stack.Count <= 0)
            {
                state.InscriptionBookBag.Remove(stack);
            }

            state.Gold += gold;
            return Ok(gold);
        }

        public InventoryOperationResult UseInscriptionBook(PlayerRuntimeState state, string inscriptionBookId, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var stack = state.InscriptionBookBag.Find(item => item != null && item.InscriptionBookId == inscriptionBookId);
            if (stack == null || stack.Count <= 0)
            {
                return Fail("印记书不存在");
            }

            if (!store.InscriptionBookById.TryGetValue(inscriptionBookId, out var book) || book == null || !book.Enabled)
            {
                return Fail("印记书配置不存在");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("角色不存在");
            }

            character.EnsureInscriptionSlots();
            var unlocked = new List<InscriptionSlotState>();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
                if (slot.Unlocked && CanWriteToSlot(book.InscriptionType, slot.SlotType))
                {
                    unlocked.Add(slot);
                }
            }

            if (unlocked.Count == 0)
            {
                return Fail("该角色没有可用印记槽");
            }

            var selected = PickWeightedSlot(unlocked);
            var replaced = false;
            replaced = !string.IsNullOrWhiteSpace(selected.InscriptionBookId);
            selected.InscriptionBookId = book.Id;
            selected.FamilyId = book.FamilyId;
            selected.InscriptionType = book.InscriptionType;
            selected.QualityId = book.QualityId;
            selected.MainStat = book.MainStat;
            selected.MainValue = RollInscriptionStatValue(book.MainStat);
            selected.SubStat1 = string.Empty;
            selected.SubValue1 = 0f;
            selected.SubStat2 = string.Empty;
            selected.SubValue2 = 0f;
            RollSubStats(book, selected);

            stack.Count--;
            if (stack.Count <= 0)
            {
                state.InscriptionBookBag.Remove(stack);
            }

            attributeCalculator.RefreshRating(character);

            return new InventoryOperationResult
            {
                Success = true,
                AppliedInscriptionBookId = book.Id,
                SlotIndex = selected.SlotIndex,
                ReplacedExistingInscription = replaced,
            };
        }

        private InscriptionSlotState PickWeightedSlot(List<InscriptionSlotState> slots)
        {
            var total = 0;
            foreach (var slot in slots)
            {
                total += string.IsNullOrWhiteSpace(slot.InscriptionBookId) ? 5 : 1;
            }

            var roll = random.Next(1, total + 1);
            var cursor = 0;
            foreach (var slot in slots)
            {
                cursor += string.IsNullOrWhiteSpace(slot.InscriptionBookId) ? 5 : 1;
                if (roll <= cursor)
                {
                    return slot;
                }
            }

            return slots[slots.Count - 1];
        }

        private static bool CanWriteToSlot(string inscriptionType, string slotType)
        {
            return slotType == "Universal" || inscriptionType == slotType;
        }

        private float RollValue(float min, float max)
        {
            if (max <= min)
            {
                return max;
            }

            return (float)Math.Round(min + (max - min) * random.NextDouble(), 3, MidpointRounding.AwayFromZero);
        }

        private void RollSubStats(InscriptionBookRecord book, InscriptionSlotState slot)
        {
            var pool = SplitPool(book.SubStatPool);
            var count = Math.Min(Math.Max(0, book.SubStatCount), Math.Min(2, pool.Count));
            for (var i = 0; i < count; i++)
            {
                var index = random.Next(pool.Count);
                var stat = pool[index];
                pool.RemoveAt(index);
                var value = RollInscriptionStatValue(stat);
                if (i == 0)
                {
                    slot.SubStat1 = stat;
                    slot.SubValue1 = value;
                }
                else
                {
                    slot.SubStat2 = stat;
                    slot.SubValue2 = value;
                }
            }
        }

        private static List<string> SplitPool(string pool)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(pool))
            {
                return result;
            }

            foreach (var raw in pool.Split(','))
            {
                var stat = raw.Trim();
                if (!string.IsNullOrWhiteSpace(stat))
                {
                    result.Add(stat);
                }
            }

            return result;
        }

        private float RollInscriptionStatValue(string stat)
        {
            if (stat == "SpdFlat")
            {
                return RollInscriptionSpeedValue();
            }

            var range = RollInscriptionPercentTierRange();
            return RollValue(range.Min, range.Max);
        }

        private (float Min, float Max) RollInscriptionPercentTierRange()
        {
            var tier = RollInscriptionTier();
            if (tier == 0)
            {
                return (0.021f, 0.04f);
            }

            if (tier == 1)
            {
                return (0.041f, 0.06f);
            }

            return tier == 2 ? (0.061f, 0.08f) : (0.081f, 0.10f);
        }

        private float RollInscriptionSpeedValue()
        {
            var tier = RollInscriptionTier();
            if (tier == 0)
            {
                return random.Next(2, 5);
            }

            if (tier == 1)
            {
                return random.Next(5, 7);
            }

            return tier == 2 ? random.Next(7, 9) : random.Next(9, 11);
        }

        private int RollInscriptionTier()
        {
            var c = GetConfigPermille("InscriptionTierRateCPermille", 500);
            var b = GetConfigPermille("InscriptionTierRateBPermille", 300);
            var a = GetConfigPermille("InscriptionTierRateAPermille", 150);
            var s = GetConfigPermille("InscriptionTierRateSPermille", 50);
            var total = c + b + a + s;
            if (total <= 0)
            {
                c = 500;
                b = 300;
                a = 150;
                s = 50;
                total = 1000;
            }

            var roll = random.Next(total);
            if (roll < c)
            {
                return 0;
            }

            if (roll < c + b)
            {
                return 1;
            }

            return roll < c + b + a ? 2 : 3;
        }

        private int GetConfigPermille(string id, int fallback)
        {
            return store.TryGetConfigInt(id, out var value) && value >= 0 ? value : fallback;
        }

        public InventoryOperationResult SellCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("小人不存在");
            }

            if (character.TeamSlot > 0)
            {
                return Fail("上阵小人不能出售");
            }

            var gold = CalculateCharacterSellGold(character);
            state.Characters.Remove(character);
            state.Gold += gold;
            return Ok(gold);
        }

        public InventoryOperationResult ReleaseCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("小人不存在");
            }

            if (character.TeamSlot > 0)
            {
                return Fail("上阵小人不能放生");
            }

            state.Characters.Remove(character);
            return Ok();
        }

        private static CharacterInstance FindCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            return state.Characters.Find(character => character.InstanceId == characterInstanceId);
        }

        private static int CalculateCharacterSellGold(CharacterInstance character)
        {
            var qualityBase = 20;
            if (character.Quality == CharacterQuality.R)
            {
                qualityBase = 50;
            }
            else if (character.Quality == CharacterQuality.SR)
            {
                qualityBase = 90;
            }
            else if (character.Quality == CharacterQuality.SSR)
            {
                qualityBase = 140;
            }
            else if (character.Quality == CharacterQuality.UR)
            {
                qualityBase = 220;
            }
            else if (character.Quality == CharacterQuality.LE)
            {
                qualityBase = 360;
            }
            else if (character.Quality == CharacterQuality.SP)
            {
                qualityBase = 520;
            }

            return qualityBase + Math.Max(1, character.Level) * 5;
        }

        private static InventoryOperationResult Ok(int goldChanged = 0)
        {
            return new InventoryOperationResult { Success = true, GoldChanged = goldChanged };
        }

        private static InventoryOperationResult Fail(string reason)
        {
            return new InventoryOperationResult { Success = false, Reason = reason };
        }
    }
}

