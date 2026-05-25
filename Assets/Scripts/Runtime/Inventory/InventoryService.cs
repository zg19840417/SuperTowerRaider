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
                return Fail("TXT_INVENTORY_ERROR_EMPTY_STATE");
            }

            var inscription = FindInscription(state, inscriptionInstanceId);
            if (inscription == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EQUIPMENT_NOT_FOUND");
            }

            var gold = 0;
            if (store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var record))
            {
                gold = CalculateEquipmentRecycleGold(record);
            }

            state.Inscriptions.Remove(inscription);
            state.Gold += gold;
            return Ok(gold);
        }

        public InventoryOperationResult UseInscription(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EMPTY_STATE");
            }

            var inscription = FindInscription(state, inscriptionInstanceId);
            if (inscription == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EQUIPMENT_NOT_FOUND");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_INVENTORY_ERROR_CHARACTER_NOT_FOUND");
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
                if (slot.SlotIndex >= 1
                    && slot.SlotIndex <= 6
                    && CanWriteToSlot(inscription.InscriptionType, slot.SlotType))
                {
                    unlocked.Add(slot);
                }
            }

            if (unlocked.Count == 0)
            {
                return Fail("TXT_INVENTORY_ERROR_NO_AVAILABLE_SLOT");
            }

            var selected = PickWeightedSlot(unlocked);
            if (!CanEquipByProfession(character, inscription) || !CanEquipByTier(character, inscription))
            {
                return Fail("TXT_INVENTORY_ERROR_TYPE_MISMATCH");
            }

            var replaced = !string.IsNullOrWhiteSpace(selected.InscriptionInstanceId);
            var recycle = RecycleEquippedInscription(state, selected);

            selected.InscriptionInstanceId = inscription.InstanceId;
            selected.TemplateId = inscription.TemplateId;
            selected.FamilyId = inscription.FamilyId;
            selected.InscriptionType = inscription.InscriptionType;
            selected.QualityId = inscription.QualityId;
            selected.MainStat = inscription.MainStat;
            selected.MainValue = inscription.MainValue;
            selected.MainTier = inscription.MainTier;
            selected.SubStat1 = inscription.SubStat1;
            selected.SubValue1 = inscription.SubValue1;
            selected.SubTier1 = inscription.SubTier1;
            selected.SubStat2 = inscription.SubStat2;
            selected.SubValue2 = inscription.SubValue2;
            selected.SubTier2 = inscription.SubTier2;
            selected.SubStat3 = inscription.SubStat3;
            selected.SubValue3 = inscription.SubValue3;
            selected.SubTier3 = inscription.SubTier3;
            selected.SubStat4 = inscription.SubStat4;
            selected.SubValue4 = inscription.SubValue4;
            selected.SubTier4 = inscription.SubTier4;
            selected.RuneRarity = inscription.RuneRarity;
            selected.UpgradeLevel = inscription.UpgradeLevel;
            selected.SlotNumber = inscription.SlotNumber;
            selected.BonusConditionType = inscription.BonusConditionType;
            selected.BonusConditionValue = inscription.BonusConditionValue;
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
                GoldChanged = recycle.Gold,
                FragmentItemId = recycle.FragmentItemId,
                FragmentChanged = recycle.FragmentCount,
            };
        }

        public InventoryOperationResult UseInscriptionInSlot(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId, int slotIndex)
        {
            if (state == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EMPTY_STATE");
            }

            var inscription = FindInscription(state, inscriptionInstanceId);
            if (inscription == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EQUIPMENT_NOT_FOUND");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_INVENTORY_ERROR_CHARACTER_NOT_FOUND");
            }

            character.EnsureInscriptionSlots();
            var selected = FindInscriptionSlot(character, slotIndex);
            if (selected == null)
            {
                return Fail("TXT_INVENTORY_ERROR_SLOT_NOT_FOUND");
            }

            if (!CanEquipInscriptionInSlot(character, inscription, selected.SlotIndex))
            {
                return Fail("TXT_INVENTORY_ERROR_TYPE_MISMATCH");
            }

            selected.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, selected.SlotIndex);
            var replaced = !string.IsNullOrWhiteSpace(selected.InscriptionInstanceId);
            var recycle = RecycleEquippedInscription(state, selected);
            ApplyInscriptionToSlot(selected, inscription);
            state.Inscriptions.Remove(inscription);
            attributeCalculator.RefreshRating(character);

            return new InventoryOperationResult
            {
                Success = true,
                AppliedInscriptionInstanceId = inscription.InstanceId,
                SlotIndex = selected.SlotIndex,
                ReplacedExistingInscription = replaced,
                GoldChanged = recycle.Gold,
                FragmentItemId = recycle.FragmentItemId,
                FragmentChanged = recycle.FragmentCount,
            };
        }

        public InventoryOperationResult UpgradeInscription(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId = null, int slotIndex = 0)
        {
            if (state == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EMPTY_STATE");
            }

            return Fail("TXT_INVENTORY_ERROR_UPGRADE_DISABLED");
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
                MainStat = "HpFlat",
                MainValue = Math.Max(0f, template.MainMin),
                MainTier = "BASE",
                SubStat1 = string.Empty,
                SubValue1 = 0f,
                SubTier1 = string.Empty,
                SubStat2 = string.Empty,
                SubValue2 = 0f,
                SubTier2 = string.Empty,
                SubStat3 = string.Empty,
                SubValue3 = 0f,
                SubTier3 = string.Empty,
                SubStat4 = string.Empty,
                SubValue4 = 0f,
                SubTier4 = string.Empty,
                RuneRarity = QualityAffixTier(template.QualityId),
                UpgradeLevel = 0,
                SlotNumber = template.SlotNumber,
            };

            RollStructuredAffixes(template, inscription);
            return inscription;
        }

        private void RollStructuredAffixes(InscriptionBookRecord template, InscriptionInstance inscription)
        {
            if (template == null || inscription == null)
            {
                return;
            }

            inscription.MainStat = "HpFlat";
            inscription.MainValue = Math.Max(0f, template.MainMin);
            inscription.MainTier = "BASE";
            SetSubStat(inscription, 1, "AtkFlat", Math.Max(0f, template.MainMax), "BASE");

            var quality = template.QualityId ?? string.Empty;
            var affixCount = AdditionalAffixCount(quality);
            if (affixCount >= 1)
            {
                var stat = RollAffixFromPool(ParseAffixPool(template.SubStatPool));
                var rolled = RollInscriptionStatValue(quality, stat);
                SetSubStat(inscription, 2, stat, rolled.Value, rolled.Tier);
            }

            if (affixCount >= 2)
            {
                var stat = RollAffixFromPool(ParseAffixPool(template.SubStatPool));
                var rolled = RollInscriptionStatValue(quality, stat);
                SetSubStat(inscription, 3, stat, rolled.Value, rolled.Tier);
            }

            if (affixCount >= 3)
            {
                var stat = RollAffixFromPool(ParseAffixPool(template.SubStatPool));
                var rolled = RollInscriptionStatValue(quality, stat);
                SetSubStat(inscription, 4, stat, rolled.Value, rolled.Tier);
            }
        }

        private string RollAffixFromPool(IReadOnlyList<string> pool)
        {
            return pool == null || pool.Count == 0 ? "HpPercent" : pool[random.Next(pool.Count)];
        }

        private static IReadOnlyList<string> ParseAffixPool(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return new[] { "HpPercent", "AtkPercent", "CritRate", "CritDamage", "Accuracy", "Resistance", "SpdFlat" };
            }

            var result = new List<string>();
            var parts = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var stat = part.Trim();
                if (!string.IsNullOrWhiteSpace(stat) && !result.Contains(stat))
                {
                    result.Add(stat);
                }
            }

            return result.Count == 0 ? new[] { "HpPercent", "AtkPercent" } : result;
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
            if (string.IsNullOrWhiteSpace(inscriptionType) || string.IsNullOrWhiteSpace(slotType))
            {
                return false;
            }

            if (inscriptionType == "Universal" || slotType == "Universal" || inscriptionType == slotType)
            {
                return true;
            }

            return ResolveEquipmentSlot(inscriptionType) == slotType;
        }

        private static bool IsEquipmentType(string value)
        {
            return ResolveEquipmentSlot(value) != value;
        }

        private static string ResolveEquipmentSlot(string inscriptionType)
        {
            if (string.IsNullOrWhiteSpace(inscriptionType))
            {
                return string.Empty;
            }

            if (inscriptionType.StartsWith("Weapon", StringComparison.Ordinal))
            {
                return "Weapon";
            }

            if (inscriptionType.StartsWith("Top", StringComparison.Ordinal))
            {
                return "Top";
            }

            if (inscriptionType.StartsWith("Bottom", StringComparison.Ordinal))
            {
                return "Bottom";
            }

            if (inscriptionType.StartsWith("Shoes", StringComparison.Ordinal))
            {
                return "Shoes";
            }

            if (inscriptionType.StartsWith("Hands", StringComparison.Ordinal))
            {
                return "Hands";
            }

            if (inscriptionType.StartsWith("Accessory", StringComparison.Ordinal))
            {
                return "Accessory";
            }

            return inscriptionType;
        }

        private float RollValue(float min, float max, float step)
        {
            if (max <= min)
            {
                return RoundToStep(max, step);
            }

            var normalizedStep = Math.Max(0.0001f, step);
            const float epsilon = 0.00001f;
            var minStep = (int)Math.Ceiling((min - epsilon) / normalizedStep);
            var maxStep = (int)Math.Floor((max + epsilon) / normalizedStep);
            if (maxStep < minStep)
            {
                return RoundToStep(max, normalizedStep);
            }

            var rolledStep = random.Next(minStep, maxStep + 1);
            return RoundToStep(rolledStep * normalizedStep, normalizedStep);
        }

        private static float RoundToStep(float value, float step)
        {
            var normalizedStep = Math.Max(0.0001f, step);
            return (float)(Math.Round(value / normalizedStep, MidpointRounding.AwayFromZero) * normalizedStep);
        }

        private (float Value, string Tier) RollInscriptionStatValue(string qualityId, string stat)
        {
            var tier = RollInscriptionTierName();
            if (stat == "SpdFlat")
            {
                var speedRange = SliceTierRange(0f, EquipmentExtraSpeedMax(), tier);
                return (RollValue(speedRange.Min, speedRange.Max, 1f), tier);
            }

            var maxPercent = EquipmentExtraPercentMax();
            var percentRange = SliceTierRange(0f, maxPercent, tier);
            return (RollValue(percentRange.Min, percentRange.Max, 0.001f), tier);
        }

        private static (float Min, float Max) SliceTierRange(float min, float max, string tier)
        {
            var ratioMin = 0.2f;
            var ratioMax = 0.4f;
            switch (tier)
            {
                case "S":
                    ratioMin = 0.8f;
                    ratioMax = 1f;
                    break;
                case "A":
                    ratioMin = 0.6f;
                    ratioMax = 0.8f;
                    break;
                case "B":
                    ratioMin = 0.4f;
                    ratioMax = 0.6f;
                    break;
            }

            return (Math.Max(min, max * ratioMin), Math.Max(min, max * ratioMax));
        }

        private static int AdditionalAffixCount(string qualityId)
        {
            switch (qualityId)
            {
                case "BLUE": return 1;
                case "PURPLE": return 2;
                case "ORANGE": return 3;
                default: return 0;
            }
        }

        private float EquipmentExtraPercentMax()
        {
            return GetConfigPermille("InscriptionAffixPercentMaxPermille", 180) / 1000f;
        }

        private float EquipmentExtraSpeedMax()
        {
            return GetConfigPermille("InscriptionAffixSpeedMax", 13);
        }

        private static string QualityAffixTier(string qualityId)
        {
            return "Affix" + AdditionalAffixCount(qualityId);
        }

        private static void SetSubStat(InscriptionInstance inscription, int index, string stat, float value, string tier)
        {
            switch (index)
            {
                case 1:
                    inscription.SubStat1 = stat;
                    inscription.SubValue1 = value;
                    inscription.SubTier1 = tier;
                    break;
                case 2:
                    inscription.SubStat2 = stat;
                    inscription.SubValue2 = value;
                    inscription.SubTier2 = tier;
                    break;
                case 3:
                    inscription.SubStat3 = stat;
                    inscription.SubValue3 = value;
                    inscription.SubTier3 = tier;
                    break;
                case 4:
                    inscription.SubStat4 = stat;
                    inscription.SubValue4 = value;
                    inscription.SubTier4 = tier;
                    break;
            }
        }

        private static void SetSubStat(InscriptionSlotState slot, int index, string stat, float value, string tier)
        {
            switch (index)
            {
                case 1:
                    slot.SubStat1 = stat;
                    slot.SubValue1 = value;
                    slot.SubTier1 = tier;
                    break;
                case 2:
                    slot.SubStat2 = stat;
                    slot.SubValue2 = value;
                    slot.SubTier2 = tier;
                    break;
                case 3:
                    slot.SubStat3 = stat;
                    slot.SubValue3 = value;
                    slot.SubTier3 = tier;
                    break;
                case 4:
                    slot.SubStat4 = stat;
                    slot.SubValue4 = value;
                    slot.SubTier4 = tier;
                    break;
            }
        }

        private static int GetSubStatCount(InscriptionInstance inscription)
        {
            if (inscription == null)
            {
                return 0;
            }

            return CountSubStats(inscription.SubStat1, inscription.SubStat2, inscription.SubStat3, inscription.SubStat4);
        }

        private static int GetSubStatCount(InscriptionSlotState slot)
        {
            if (slot == null)
            {
                return 0;
            }

            return CountSubStats(slot.SubStat1, slot.SubStat2, slot.SubStat3, slot.SubStat4);
        }

        private static int CountSubStats(params string[] stats)
        {
            var count = 0;
            if (stats == null)
            {
                return count;
            }

            foreach (var stat in stats)
            {
                if (!string.IsNullOrWhiteSpace(stat))
                {
                    count++;
                }
            }

            return count;
        }

        private string RollInscriptionTierName()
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
                return "S";
            }

            if (roll < s + a)
            {
                return "A";
            }

            return roll < s + a + b ? "B" : "C";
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
                return Fail("TXT_INVENTORY_ERROR_CHARACTER_NOT_FOUND");
            }

            if (character.TeamSlot > 0)
            {
                return Fail("TXT_INVENTORY_ERROR_DEPLOYED_CHARACTER_CANNOT_SELL");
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
                return Fail("TXT_INVENTORY_ERROR_CHARACTER_NOT_FOUND");
            }

            if (character.TeamSlot > 0)
            {
                return Fail("TXT_INVENTORY_ERROR_DEPLOYED_CHARACTER_CANNOT_RELEASE");
            }

            state.Characters.Remove(character);
            return Ok();
        }

        private static InscriptionInstance FindInscription(PlayerRuntimeState state, string inscriptionInstanceId)
        {
            return state.Inscriptions.Find(item => item != null && item.InstanceId == inscriptionInstanceId);
        }

        public bool CanEquipInscriptionInSlot(CharacterInstance character, InscriptionInstance inscription, int slotIndex)
        {
            if (character == null || inscription == null || slotIndex < 1 || slotIndex > 6)
            {
                return false;
            }

            var slotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slotIndex);
            return CanWriteToSlot(inscription.InscriptionType, slotType)
                && CanEquipByProfession(character, inscription)
                && CanEquipByTier(character, inscription);
        }

        private static bool CanEquipByProfession(CharacterInstance character, InscriptionInstance inscription)
        {
            if (character == null || inscription == null)
            {
                return false;
            }

            return string.IsNullOrWhiteSpace(inscription.FamilyId)
                || string.Equals(inscription.FamilyId, character.Profession, StringComparison.Ordinal);
        }

        private bool CanEquipByTier(CharacterInstance character, InscriptionInstance inscription)
        {
            if (character == null || inscription == null || string.IsNullOrWhiteSpace(inscription.TemplateId))
            {
                return false;
            }

            return store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var record)
                && ResolveEquipmentTier(record) <= character.Level
                && ResolveEquipmentRequirementTier(record) == ResolveCurrentEquipmentTier(character.Level);
        }

        public bool HasFullEquipmentTier(CharacterInstance character, int tier)
        {
            if (character == null)
            {
                return false;
            }

            character.EnsureInscriptionSlots();
            for (var slotIndex = 1; slotIndex <= 6; slotIndex++)
            {
                var slot = FindInscriptionSlot(character, slotIndex);
                if (slot == null
                    || string.IsNullOrWhiteSpace(slot.TemplateId)
                    || !string.Equals(slot.FamilyId, character.Profession, StringComparison.Ordinal)
                    || !store.InscriptionBookById.TryGetValue(slot.TemplateId, out var record)
                    || ResolveEquipmentRequirementTier(record) != tier)
                {
                    return false;
                }
            }

            return true;
        }

        public void ClearEquippedEquipmentTier(PlayerRuntimeState state, CharacterInstance character, int tier)
        {
            if (state == null || character == null)
            {
                return;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null
                    || string.IsNullOrWhiteSpace(slot.TemplateId)
                    || !store.InscriptionBookById.TryGetValue(slot.TemplateId, out var record)
                    || ResolveEquipmentRequirementTier(record) != tier)
                {
                    continue;
                }

                ClearInscriptionSlot(slot);
            }
        }

        public static int ResolveCurrentEquipmentTier(int characterLevel)
        {
            var level = Math.Max(1, characterLevel);
            if (level < 10)
            {
                return 1;
            }

            return Math.Min(90, (level / 10) * 10);
        }

        public static int ResolveBreakthroughEquipmentTier(int currentLevel)
        {
            var targetLevel = Math.Max(1, currentLevel) + 1;
            if (targetLevel % 10 != 0)
            {
                return 0;
            }

            return currentLevel < 10 ? 1 : Math.Min(90, (currentLevel / 10) * 10);
        }

        public static int ResolveEquipmentTier(InscriptionBookRecord record)
        {
            if (record == null || !int.TryParse(record.Tier, out var tier))
            {
                return 1;
            }

            return Math.Max(1, tier);
        }

        public static int ResolveEquipmentRequirementTier(InscriptionBookRecord record)
        {
            var tier = ResolveEquipmentTier(record);
            return Math.Max(1, tier - EquipmentQualityLevelOffset(record?.QualityId));
        }

        private static int EquipmentQualityLevelOffset(string qualityId)
        {
            switch (qualityId)
            {
                case "BLUE": return 3;
                case "PURPLE": return 5;
                case "ORANGE": return 7;
                default: return 0;
            }
        }

        private EquipmentRecycleResult RecycleEquippedInscription(PlayerRuntimeState state, InscriptionSlotState slot)
        {
            var result = new EquipmentRecycleResult();
            if (state == null || slot == null || string.IsNullOrWhiteSpace(slot.TemplateId))
            {
                return result;
            }

            if (store.InscriptionBookById.TryGetValue(slot.TemplateId, out var record))
            {
                result.Gold = CalculateEquipmentRecycleGold(record);
                result.FragmentItemId = GetEquipmentFragmentItemId(slot.QualityId);
                result.FragmentCount = GetEquipmentRecycleFragmentCount(slot.QualityId);
            }

            state.Gold += Math.Max(0, result.Gold);
            AddStackableItem(state, result.FragmentItemId, result.FragmentCount);
            ClearInscriptionSlot(slot);
            return result;
        }

        private static int CalculateEquipmentRecycleGold(InscriptionBookRecord record)
        {
            return record == null ? 0 : Math.Max(0, record.SellGold);
        }

        private static string GetEquipmentFragmentItemId(string qualityId)
        {
            switch (qualityId)
            {
                case "BLUE": return "item_blue_equipment_fragment";
                case "PURPLE": return "item_purple_equipment_fragment";
                case "ORANGE": return "item_orange_equipment_fragment";
                default: return string.Empty;
            }
        }

        private static int GetEquipmentRecycleFragmentCount(string qualityId)
        {
            switch (qualityId)
            {
                case "BLUE": return 1;
                case "PURPLE": return 3;
                case "ORANGE": return 10;
                default: return 0;
            }
        }

        private static void AddStackableItem(PlayerRuntimeState state, string itemId, int count)
        {
            if (state == null || string.IsNullOrWhiteSpace(itemId) || count <= 0)
            {
                return;
            }

            state.StackableItems = state.StackableItems ?? new List<StackableItemState>();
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

        private static InscriptionSlotState FindInscriptionSlot(CharacterInstance character, int slotIndex)
        {
            if (character == null || character.InscriptionSlots == null)
            {
                return null;
            }

            return character.InscriptionSlots.Find(slot => slot != null && slot.SlotIndex == slotIndex);
        }

        private static void ClearInscriptionSlot(InscriptionSlotState slot)
        {
            if (slot == null)
            {
                return;
            }

            var slotIndex = slot.SlotIndex;
            var slotType = slot.SlotType;
            slot.InscriptionInstanceId = string.Empty;
            slot.TemplateId = string.Empty;
            slot.FamilyId = string.Empty;
            slot.InscriptionType = string.Empty;
            slot.QualityId = string.Empty;
            slot.MainStat = string.Empty;
            slot.MainValue = 0f;
            slot.MainTier = string.Empty;
            slot.SubStat1 = string.Empty;
            slot.SubValue1 = 0f;
            slot.SubTier1 = string.Empty;
            slot.SubStat2 = string.Empty;
            slot.SubValue2 = 0f;
            slot.SubTier2 = string.Empty;
            slot.SubStat3 = string.Empty;
            slot.SubValue3 = 0f;
            slot.SubTier3 = string.Empty;
            slot.SubStat4 = string.Empty;
            slot.SubValue4 = 0f;
            slot.SubTier4 = string.Empty;
            slot.RuneRarity = string.Empty;
            slot.UpgradeLevel = 0;
            slot.SlotNumber = slotIndex;
            slot.BonusConditionType = string.Empty;
            slot.BonusConditionValue = string.Empty;
            slot.ExclusiveCharacterModelId = string.Empty;
            slot.SpecialEffectId = string.Empty;
            slot.SpecialEffectValue = 0f;
            slot.SlotIndex = slotIndex;
            slot.SlotType = slotType;
            slot.Unlocked = true;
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
            selected.MainTier = inscription.MainTier;
            selected.SubStat1 = inscription.SubStat1;
            selected.SubValue1 = inscription.SubValue1;
            selected.SubTier1 = inscription.SubTier1;
            selected.SubStat2 = inscription.SubStat2;
            selected.SubValue2 = inscription.SubValue2;
            selected.SubTier2 = inscription.SubTier2;
            selected.SubStat3 = inscription.SubStat3;
            selected.SubValue3 = inscription.SubValue3;
            selected.SubTier3 = inscription.SubTier3;
            selected.SubStat4 = inscription.SubStat4;
            selected.SubValue4 = inscription.SubValue4;
            selected.SubTier4 = inscription.SubTier4;
            selected.RuneRarity = inscription.RuneRarity;
            selected.UpgradeLevel = inscription.UpgradeLevel;
            selected.SlotNumber = inscription.SlotNumber;
            selected.BonusConditionType = inscription.BonusConditionType;
            selected.BonusConditionValue = inscription.BonusConditionValue;
            selected.ExclusiveCharacterModelId = inscription.ExclusiveCharacterModelId;
            selected.SpecialEffectId = inscription.SpecialEffectId;
            selected.SpecialEffectValue = inscription.SpecialEffectValue;
            selected.Unlocked = true;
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

        private sealed class EquipmentRecycleResult
        {
            public int Gold;
            public string FragmentItemId;
            public int FragmentCount;
        }
    }
}
