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
                if (slot.Unlocked && CanWriteToSlot(inscription.InscriptionType, slot.SlotType))
                {
                    unlocked.Add(slot);
                }
            }

            if (unlocked.Count == 0)
            {
                return Fail("TXT_INVENTORY_ERROR_NO_AVAILABLE_SLOT");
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

            selected.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, selected.SlotIndex);
            if (!selected.Unlocked)
            {
                return Fail("TXT_INVENTORY_ERROR_SLOT_LOCKED");
            }

            if (!CanWriteToSlot(inscription.InscriptionType, selected.SlotType))
            {
                return Fail("TXT_INVENTORY_ERROR_TYPE_MISMATCH");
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

        public InventoryOperationResult UpgradeInscription(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId = null, int slotIndex = 0)
        {
            if (state == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EMPTY_STATE");
            }

            InscriptionInstance bagInscription = null;
            InscriptionSlotState equippedSlot = null;
            CharacterInstance character = null;
            if (!string.IsNullOrWhiteSpace(characterInstanceId) && slotIndex > 0)
            {
                character = FindCharacter(state, characterInstanceId);
                equippedSlot = FindInscriptionSlot(character, slotIndex);
            }
            else
            {
                bagInscription = FindInscription(state, inscriptionInstanceId);
            }

            var currentLevel = bagInscription != null ? bagInscription.UpgradeLevel : equippedSlot != null ? equippedSlot.UpgradeLevel : 0;
            if (bagInscription == null && equippedSlot == null)
            {
                return Fail("TXT_INVENTORY_ERROR_EQUIPMENT_NOT_FOUND");
            }

            if (currentLevel >= 15)
            {
                return Fail("TXT_INVENTORY_ERROR_UPGRADE_MAX");
            }

            var qualityId = bagInscription != null ? bagInscription.QualityId : equippedSlot.QualityId;
            var cost = CalculateRuneUpgradeGoldCost(qualityId, currentLevel + 1);
            if (state.Gold < cost)
            {
                return Fail("TXT_INVENTORY_ERROR_GOLD_NOT_ENOUGH");
            }

            state.Gold -= cost;
            if (bagInscription != null)
            {
                UpgradeInscriptionInstance(bagInscription);
            }
            else
            {
                UpgradeEquippedInscription(equippedSlot);
                if (character != null)
                {
                    attributeCalculator.RefreshRating(character);
                }
            }

            return new InventoryOperationResult
            {
                Success = true,
                GoldChanged = -cost,
                AppliedInscriptionInstanceId = inscriptionInstanceId,
                SlotIndex = slotIndex,
                UpgradeLevel = currentLevel + 1,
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
                MainStat = ResolveMainAffixStat(template),
                MainValue = 0f,
                MainTier = string.Empty,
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
            RollConditionAndSpecialEffect(template, inscription);
            return inscription;
        }

        private void RollStructuredAffixes(InscriptionBookRecord template, InscriptionInstance inscription)
        {
            if (template == null || inscription == null)
            {
                return;
            }

            var quality = template.QualityId ?? string.Empty;
            var rolledMain = RollBaseAffixValue(quality, inscription.MainStat);
            inscription.MainValue = rolledMain.Value;
            inscription.MainTier = "MAIN";

            var affixCount = AdditionalAffixCount(quality);
            if (affixCount >= 1)
            {
                var stat = RollAffixFromPool(GetAffixPool(template.SlotNumber, "Global"));
                var rolled = RollInscriptionStatValue(quality, stat);
                SetSubStat(inscription, 1, stat, rolled.Value, CombineAffixTierAndScope(rolled.Tier, "Global"));
            }

            if (affixCount >= 2)
            {
                var profession = RollProfession();
                var stat = RollAffixFromPool(GetAffixPool(template.SlotNumber, "Profession"));
                var rolled = RollInscriptionStatValue(quality, stat);
                SetSubStat(inscription, 2, stat, rolled.Value, CombineAffixTierAndScope(rolled.Tier, "Profession:" + profession));
            }

            if (affixCount >= 3)
            {
                var element = RollElement();
                var stat = RollAffixFromPool(GetAffixPool(template.SlotNumber, "Element"));
                var rolled = RollInscriptionStatValue(quality, stat);
                SetSubStat(inscription, 3, stat, rolled.Value, CombineAffixTierAndScope(rolled.Tier, "Element:" + element));
            }
        }

        private void RollConditionAndSpecialEffect(InscriptionBookRecord template, InscriptionInstance inscription)
        {
            if (template == null || inscription == null || !string.Equals(template.QualityId, "UR", StringComparison.Ordinal))
            {
                return;
            }

            var skillIndex = SkillIndexForSlot(template.SlotNumber);
            if (skillIndex <= 0)
            {
                return;
            }

            var familyId = RollFamilyForUrSlot(template.SlotNumber, skillIndex);
            if (string.IsNullOrWhiteSpace(familyId))
            {
                familyId = RollPlayerFamilyId();
            }

            if (string.IsNullOrWhiteSpace(familyId))
            {
                return;
            }

            inscription.BonusConditionType = "Family";
            inscription.BonusConditionValue = familyId;
            inscription.SpecialEffectId = "Skill" + skillIndex + "LevelPlus";
            inscription.SpecialEffectValue = 1f;
        }

        private string RollPlayerFamilyId()
        {
            var candidates = new List<string>();
            foreach (var model in store.CharacterModels)
            {
                if (model == null || !model.Enabled || !model.PlayerObtainable || model.IsMonster)
                {
                    continue;
                }

                var familyId = FamilyPrestigeService.GetFamilyId(model.Id);
                if (!string.IsNullOrWhiteSpace(familyId) && !candidates.Contains(familyId))
                {
                    candidates.Add(familyId);
                }
            }

            return candidates.Count == 0 ? string.Empty : candidates[random.Next(candidates.Count)];
        }

        private string RollFamilyForUrSlot(int slotNumber, int skillIndex)
        {
            var candidates = new List<string>();
            foreach (var model in store.CharacterModels)
            {
                if (model == null || !model.Enabled || !model.PlayerObtainable || model.IsMonster)
                {
                    continue;
                }

                var familyId = FamilyPrestigeService.GetFamilyId(model.Id);
                if (string.IsNullOrWhiteSpace(familyId) || candidates.Contains(familyId))
                {
                    continue;
                }

                if (GetFixedUrSkillSlotForFamily(familyId, skillIndex) == slotNumber)
                {
                    candidates.Add(familyId);
                }
            }

            return candidates.Count == 0 ? string.Empty : candidates[random.Next(candidates.Count)];
        }

        public static int GetFixedUrSkillSlotForFamily(string familyId, int skillIndex)
        {
            var first = skillIndex <= 1 ? 1 : skillIndex == 2 ? 3 : 5;
            var second = first + 1;
            var hash = 17;
            var text = (familyId ?? string.Empty) + "#" + skillIndex;
            for (var i = 0; i < text.Length; i++)
            {
                hash = hash * 31 + text[i];
            }

            return (hash & 1) == 0 ? first : second;
        }

        private static int SkillIndexForSlot(int slotNumber)
        {
            if (slotNumber <= 2) return 1;
            if (slotNumber <= 4) return 2;
            return slotNumber <= 6 ? 3 : 0;
        }

        private static string ResolveMainAffixStat(InscriptionBookRecord template)
        {
            if (template == null)
            {
                return "AtkPercent";
            }

            if (!string.IsNullOrWhiteSpace(template.MainStat))
            {
                return template.MainStat;
            }

            return RollMainStatForSlot(template.SlotNumber);
        }

        private string RollSecondaryAffixStat(List<string> usedStats)
        {
            var pool = new List<string>
            {
                "HpPercent",
                "AtkPercent",
                "SpdFlat",
                "CritRate",
                "CritDamage",
                "Accuracy",
                "Resistance",
            };

            if (usedStats != null)
            {
                pool.RemoveAll(stat => usedStats.Contains(stat));
            }

            return pool.Count == 0 ? "AtkPercent" : pool[random.Next(pool.Count)];
        }

        private static IReadOnlyList<string> GetAffixPool(int slotNumber, string scope)
        {
            var group = slotNumber <= 2 ? 1 : slotNumber <= 4 ? 3 : 5;
            if (group == 1)
            {
                if (scope == "Profession") return new[] { "Resistance", "CritDamage", "HpPercent", "AtkPercent" };
                if (scope == "Element") return new[] { "Resistance", "CritDamage", "HpPercent", "AtkPercent", "ElementAdvantage" };
                return new[] { "HpPercent", "AtkPercent" };
            }

            if (group == 3)
            {
                if (scope == "Profession") return new[] { "CritRate", "CritDamage", "AtkPercent", "SpdFlat" };
                if (scope == "Element") return new[] { "CritRate", "CritDamage", "AtkPercent", "SpdFlat", "ElementAdvantage" };
                return new[] { "AtkPercent", "SpdFlat" };
            }

            if (scope == "Profession") return new[] { "Accuracy", "CritDamage", "SpdFlat", "HpPercent" };
            if (scope == "Element") return new[] { "Accuracy", "CritDamage", "SpdFlat", "HpPercent", "ElementAdvantage" };
            return new[] { "SpdFlat", "HpPercent" };
        }

        private string RollAffixFromPool(IReadOnlyList<string> pool)
        {
            return pool == null || pool.Count == 0 ? "HpPercent" : pool[random.Next(pool.Count)];
        }

        private string RollProfession()
        {
            var values = new[] { "Defense", "Attack", "Support" };
            return values[random.Next(values.Length)];
        }

        private string RollElement()
        {
            var values = new[]
            {
                RuntimeGameRules.ElementWater,
                RuntimeGameRules.ElementFire,
                RuntimeGameRules.ElementWind,
                RuntimeGameRules.ElementLight,
                RuntimeGameRules.ElementDark,
            };
            return values[random.Next(values.Length)];
        }

        private static string RollMainStatForSlot(int slotNumber)
        {
            switch (slotNumber)
            {
                case 1: return "AtkPercent";
                case 3: return "HpPercent";
                case 5: return "HpPercent";
                default: return "AtkPercent";
            }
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
            var range = RollInscriptionTierRange(qualityId, stat);
            if (stat == "SpdFlat")
            {
                return (RollValue(range.Min, range.Max, 1f), range.Tier);
            }

            return (RollValue(range.Min, range.Max, 0.001f), range.Tier);
        }

        private (float Value, string Tier) RollBaseAffixValue(string qualityId, string stat)
        {
            return (GetBaseAffixValue(qualityId, stat, 0), "MAIN");
        }

        private void UpgradeInscriptionInstance(InscriptionInstance inscription)
        {
            if (inscription == null)
            {
                return;
            }

            var nextLevel = Math.Max(0, Math.Min(15, inscription.UpgradeLevel + 1));
            inscription.UpgradeLevel = nextLevel;
            inscription.MainValue = GetBaseAffixValue(inscription.QualityId, inscription.MainStat, nextLevel);
        }

        private void UpgradeEquippedInscription(InscriptionSlotState slot)
        {
            if (slot == null)
            {
                return;
            }

            var nextLevel = Math.Max(0, Math.Min(15, slot.UpgradeLevel + 1));
            slot.UpgradeLevel = nextLevel;
            slot.MainValue = GetBaseAffixValue(slot.QualityId, slot.MainStat, nextLevel);
        }

        private (float Min, float Max, string Tier) RollInscriptionTierRange(string qualityId, string stat)
        {
            var range = GetAffixRollRange(stat);
            var tier = RollInscriptionTierName();
            var tierRange = SliceTierRange(range.Min, range.Max, tier);
            return (tierRange.Min, tierRange.Max, tier);
        }

        private (float Min, float Max) GetAffixRollRange(string stat)
        {
            if (stat == "SpdFlat")
            {
                return (1f, Math.Max(1f, GetConfigPermille("InscriptionAffixSpeedMax", 5)));
            }

            var percentMaxPermille = Math.Max(10, GetConfigPermille("InscriptionAffixPercentMaxPermille", 45));
            return (0.01f, percentMaxPermille / 1000f);
        }

        private static (float Min, float Max) SliceTierRange(float min, float max, string tier)
        {
            if (max <= min)
            {
                return (min, max);
            }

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

        private static float GetRuneMainStatMaxValue(string qualityId, string stat)
        {
            return GetBaseAffixValue(qualityId, stat, 15);
        }

        private static float GetBaseAffixValue(string qualityId, string stat, int upgradeLevel)
        {
            var level = Math.Max(0, Math.Min(15, upgradeLevel));
            var bounds = GetBaseAffixBounds(qualityId, stat);
            if (level <= 0)
            {
                return bounds.Min;
            }

            if (level >= 15)
            {
                return bounds.Max;
            }

            var value = bounds.Min + (bounds.Max - bounds.Min) * level / 15f;
            return stat == "SpdFlat" ? (float)Math.Round(value, MidpointRounding.AwayFromZero) : RoundToStep(value, 0.001f);
        }

        private static (float Min, float Max) GetBaseAffixBounds(string qualityId, string stat)
        {
            var qualityScale = QualitySortValue(qualityId);
            if (stat == "SpdFlat")
            {
                return (qualityScale, qualityScale * 4f);
            }

            var min = 0.02f + qualityScale * 0.005f;
            var max = 0.06f + qualityScale * 0.025f;
            return (RoundToStep(min, 0.001f), RoundToStep(max, 0.001f));
        }

        private static int QualitySortValue(string qualityId)
        {
            switch (qualityId)
            {
                case "UR": return 5;
                case "SSR": return 4;
                case "SR": return 3;
                case "R": return 2;
                default: return 1;
            }
        }

        private static int AdditionalAffixCount(string qualityId)
        {
            switch (qualityId)
            {
                case "R": return 1;
                case "SR": return 2;
                case "SSR":
                case "UR":
                    return 3;
                default: return 0;
            }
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

        public static int CalculateRuneUpgradeGoldCost(string qualityId, int targetLevel)
        {
            var stars = QualitySortValue(qualityId);
            var level = Math.Max(1, Math.Min(15, targetLevel));
            var starScale = stars * stars;
            var levelScale = new[]
            {
                0, 1, 1, 2, 3, 4, 6, 9, 13, 19, 28, 42, 63, 95, 145, 220
            };
            return Math.Max(10, (int)Math.Round(starScale * levelScale[level] * 12f / 10f) * 10);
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

        private static string CombineAffixTierAndScope(string tier, string scope)
        {
            var normalizedTier = string.IsNullOrWhiteSpace(tier) ? "C" : tier.Trim().ToUpperInvariant();
            return string.IsNullOrWhiteSpace(scope) ? normalizedTier : normalizedTier + "|" + scope.Trim();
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
