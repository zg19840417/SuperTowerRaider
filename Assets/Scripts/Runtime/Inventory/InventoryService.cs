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

        public InventoryOperationResult SellInscription(PlayerRuntimeState state, string inscriptionInstanceId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var inscription = FindInscription(state, inscriptionInstanceId);
            if (inscription == null)
            {
                return Fail("印记不存在");
            }

            var gold = 0;
            if (store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var record))
            {
                gold = Math.Max(0, record.SellGold);
            }

            state.Inscriptions.Remove(inscription);
            state.Gold += gold;
            return Ok(gold);
        }

        public InventoryOperationResult UseInscription(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var inscription = FindInscription(state, inscriptionInstanceId);
            if (inscription == null)
            {
                return Fail("印记不存在");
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
                if (slot.Unlocked && CanWriteToSlot(inscription.InscriptionType, slot.SlotType))
                {
                    unlocked.Add(slot);
                }
            }

            if (unlocked.Count == 0)
            {
                return Fail("该角色没有可用印记槽");
            }

            var selected = PickWeightedSlot(unlocked);
            var replaced = !string.IsNullOrWhiteSpace(selected.InscriptionInstanceId);

            selected.InscriptionInstanceId = inscription.InstanceId;
            selected.TemplateId = inscription.TemplateId;
            selected.FamilyId = inscription.FamilyId;
            selected.InscriptionType = inscription.InscriptionType;
            selected.QualityId = inscription.QualityId;
            selected.MainStat = inscription.MainStat;
            selected.MainValue = inscription.MainValue;
            selected.SubStat1 = inscription.SubStat1;
            selected.SubValue1 = inscription.SubValue1;
            selected.SubStat2 = inscription.SubStat2;
            selected.SubValue2 = inscription.SubValue2;
            selected.ExclusiveCharacterModelId = inscription.ExclusiveCharacterModelId;
            selected.SpecialEffectId = inscription.SpecialEffectId;
            selected.SpecialEffectValue = inscription.SpecialEffectValue;

            state.Inscriptions.Remove(inscription);
            attributeCalculator.RefreshRating(character);

            return new InventoryOperationResult
            {
                Success = true,
                AppliedInscriptionInstanceId = inscription.InstanceId,
                SlotIndex = selected.SlotIndex,
                ReplacedExistingInscription = replaced,
            };
        }

        public InventoryOperationResult UseInscriptionInSlot(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId, int slotIndex)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var inscription = FindInscription(state, inscriptionInstanceId);
            if (inscription == null)
            {
                return Fail("印记不存在");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("角色不存在");
            }

            character.EnsureInscriptionSlots();
            var selected = FindInscriptionSlot(character, slotIndex);
            if (selected == null)
            {
                return Fail("印记槽不存在");
            }

            selected.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, selected.SlotIndex);
            if (!selected.Unlocked)
            {
                return Fail("印记槽尚未解锁");
            }

            if (!CanWriteToSlot(inscription.InscriptionType, selected.SlotType))
            {
                return Fail("印记类型不匹配");
            }

            var replaced = !string.IsNullOrWhiteSpace(selected.InscriptionInstanceId);
            ApplyInscriptionToSlot(selected, inscription);
            state.Inscriptions.Remove(inscription);
            attributeCalculator.RefreshRating(character);

            return new InventoryOperationResult
            {
                Success = true,
                AppliedInscriptionInstanceId = inscription.InstanceId,
                SlotIndex = selected.SlotIndex,
                ReplacedExistingInscription = replaced,
            };
        }

        public InscriptionInstance CreateInscriptionInstance(PlayerRuntimeState state, InscriptionBookRecord template)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            var inscription = new InscriptionInstance
            {
                InstanceId = state.CreateInscriptionInstanceId(),
                TemplateId = template.Id,
                FamilyId = template.FamilyId,
                InscriptionType = template.InscriptionType,
                QualityId = template.QualityId,
                MainStat = template.MainStat,
                MainValue = RollInscriptionStatValue(template.QualityId, template.MainStat),
                SubStat1 = string.Empty,
                SubValue1 = 0f,
                SubStat2 = string.Empty,
                SubValue2 = 0f,
            };

            RollSubStats(template, inscription);
            RollSpecialEffect(template, inscription);
            return inscription;
        }

        private void RollSpecialEffect(InscriptionBookRecord template, InscriptionInstance inscription)
        {
            if (template == null
                || inscription == null
                || !string.Equals(template.QualityId, "UR", StringComparison.Ordinal))
            {
                return;
            }

            var candidates = new List<CharacterModelRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (model != null && model.Enabled && model.PlayerObtainable && !model.IsMonster)
                {
                    candidates.Add(model);
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            var target = candidates[random.Next(candidates.Count)];
            inscription.ExclusiveCharacterModelId = target.Id;
            inscription.SpecialEffectId = "HpAtkPercent";
            inscription.SpecialEffectValue = 0.10f;
        }

        private InscriptionSlotState PickWeightedSlot(List<InscriptionSlotState> slots)
        {
            var total = 0;
            foreach (var slot in slots)
            {
                total += string.IsNullOrWhiteSpace(slot.InscriptionInstanceId)
                    ? 5
                    : 1;
            }

            var roll = random.Next(1, total + 1);
            var cursor = 0;
            foreach (var slot in slots)
            {
                cursor += string.IsNullOrWhiteSpace(slot.InscriptionInstanceId)
                    ? 5
                    : 1;
                if (roll <= cursor)
                {
                    return slot;
                }
            }

            return slots[slots.Count - 1];
        }

        public static bool CanWriteToSlot(string inscriptionType, string slotType)
        {
            return inscriptionType == "Universal" || slotType == "Universal" || inscriptionType == slotType;
        }

        private float RollValue(float min, float max, bool integer)
        {
            if (max <= min)
            {
                return integer ? (int)Math.Round(max, MidpointRounding.AwayFromZero) : RoundOneDecimalPercent(max);
            }

            var value = min + (max - min) * (float)random.NextDouble();
            return integer ? (int)Math.Round(value, MidpointRounding.AwayFromZero) : RoundOneDecimalPercent(value);
        }

        private static float RoundOneDecimalPercent(float value)
        {
            return (float)(Math.Round(value * 1000f, MidpointRounding.AwayFromZero) / 1000f);
        }

        private void RollSubStats(InscriptionBookRecord template, InscriptionInstance inscription)
        {
            var pool = SplitPool(template.SubStatPool);
            pool.RemoveAll(item => item == template.MainStat);
            var count = Math.Min(Math.Max(0, template.SubStatCount), Math.Min(2, pool.Count));
            for (var i = 0; i < count; i++)
            {
                var index = random.Next(pool.Count);
                var stat = pool[index];
                pool.RemoveAt(index);
                var value = RollInscriptionStatValue(template.QualityId, stat);
                if (i == 0)
                {
                    inscription.SubStat1 = stat;
                    inscription.SubValue1 = value;
                }
                else
                {
                    inscription.SubStat2 = stat;
                    inscription.SubValue2 = value;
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

        private float RollInscriptionStatValue(string qualityId, string stat)
        {
            var range = RollInscriptionTierRange(qualityId);
            if (stat == "SpdFlat")
            {
                return RollValue(range.Min * 100f, range.Max * 100f, true);
            }

            return RollValue(range.Min, range.Max, false);
        }

        private (float Min, float Max) RollInscriptionTierRange(string qualityId)
        {
            var tier = RollInscriptionTier();
            var range = GetQualityStatRange(qualityId);
            if (tier == 0)
            {
                return (range.C, range.B);
            }

            if (tier == 1)
            {
                return (range.B, range.A);
            }

            return tier == 2 ? (range.A, range.S) : (range.S, range.S);
        }

        private static (float C, float B, float A, float S) GetQualityStatRange(string qualityId)
        {
            switch (qualityId)
            {
                case "R": return (0.072f, 0.108f, 0.144f, 0.18f);
                case "SR": return (0.054f, 0.081f, 0.108f, 0.14f);
                case "SSR": return (0.048f, 0.072f, 0.096f, 0.12f);
                case "UR": return (0.048f, 0.072f, 0.096f, 0.12f);
                default: return (0.048f, 0.072f, 0.096f, 0.12f);
            }
        }

        private int RollInscriptionTier()
        {
            var s = GetConfigPermille("InscriptionTierRateSPermille", 10);
            var a = GetConfigPermille("InscriptionTierRateAPermille", 30);
            var b = GetConfigPermille("InscriptionTierRateBPermille", 50);
            var c = GetConfigPermille("InscriptionTierRateCPermille", 80);
            var total = c + b + a + s;
            if (total <= 0)
            {
                s = 10;
                a = 30;
                b = 50;
                c = 80;
                total = 170;
            }

            var roll = random.Next(total);
            if (roll < s)
            {
                return 3;
            }

            if (roll < s + a)
            {
                return 2;
            }

            return roll < s + a + b ? 1 : 0;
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

        private static InscriptionInstance FindInscription(PlayerRuntimeState state, string inscriptionInstanceId)
        {
            return state.Inscriptions.Find(item => item != null && item.InstanceId == inscriptionInstanceId);
        }

        private static InscriptionSlotState FindInscriptionSlot(CharacterInstance character, int slotIndex)
        {
            if (character == null || character.InscriptionSlots == null)
            {
                return null;
            }

            return character.InscriptionSlots.Find(slot => slot != null && slot.SlotIndex == slotIndex);
        }

        private static void ApplyInscriptionToSlot(InscriptionSlotState selected, InscriptionInstance inscription)
        {
            selected.InscriptionInstanceId = inscription.InstanceId;
            selected.TemplateId = inscription.TemplateId;
            selected.FamilyId = inscription.FamilyId;
            selected.InscriptionType = inscription.InscriptionType;
            selected.QualityId = inscription.QualityId;
            selected.MainStat = inscription.MainStat;
            selected.MainValue = inscription.MainValue;
            selected.SubStat1 = inscription.SubStat1;
            selected.SubValue1 = inscription.SubValue1;
            selected.SubStat2 = inscription.SubStat2;
            selected.SubValue2 = inscription.SubValue2;
            selected.ExclusiveCharacterModelId = inscription.ExclusiveCharacterModelId;
            selected.SpecialEffectId = inscription.SpecialEffectId;
            selected.SpecialEffectValue = inscription.SpecialEffectValue;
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
