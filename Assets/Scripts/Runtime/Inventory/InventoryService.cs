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

        public InventoryOperationResult UpgradeInscription(PlayerRuntimeState state, string inscriptionInstanceId, string characterInstanceId = null, int slotIndex = 0)
        {
            if (state == null)
            {
                return Fail("账号不存在");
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
                return Fail("装备不存在");
            }

            if (currentLevel >= 15)
            {
                return Fail("装备已强化到上限");
            }

            var qualityId = bagInscription != null ? bagInscription.QualityId : equippedSlot.QualityId;
            var cost = CalculateRuneUpgradeGoldCost(qualityId, currentLevel + 1);
            if (state.Gold < cost)
            {
                return Fail("金币不足");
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
                RuneRarity = RollRuneRarity(),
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

            var quality = template.QualityId ?? string.Empty;
            var usedStats = new List<string>();
            var rolledMain = RollRuneMainStatValue(quality, inscription.MainStat);
            inscription.MainValue = rolledMain.Value;
            inscription.MainTier = "MAIN";
            usedStats.Add(inscription.MainStat);

            var subCount = InitialRuneSubStatCount(inscription.RuneRarity);
            for (var index = 1; index <= subCount; index++)
            {
                var subStat = RollSecondaryAffixStat(usedStats);
                var rolledSub = RollInscriptionStatValue(quality, subStat);
                SetSubStat(inscription, index, subStat, rolledSub.Value, rolledSub.Tier);
                usedStats.Add(subStat);
            }
        }

        private void RollConditionAndSpecialEffect(InscriptionBookRecord template, InscriptionInstance inscription)
        {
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

        private (float Value, string Tier) RollRuneMainStatValue(string qualityId, string stat)
        {
            return (GetRuneMainStatValue(qualityId, stat, 0), "MAIN");
        }

        private void UpgradeInscriptionInstance(InscriptionInstance inscription)
        {
            if (inscription == null)
            {
                return;
            }

            var nextLevel = Math.Max(0, Math.Min(15, inscription.UpgradeLevel + 1));
            inscription.UpgradeLevel = nextLevel;
            inscription.MainValue = GetRuneMainStatValue(inscription.QualityId, inscription.MainStat, nextLevel);
            ApplyRuneSubStatUpgrade(inscription.QualityId, inscription.MainStat, nextLevel, GetSubStatCount(inscription), GetSubStat, SetSubStatValue);

            string GetSubStat(int index)
            {
                switch (index)
                {
                    case 1: return inscription.SubStat1;
                    case 2: return inscription.SubStat2;
                    case 3: return inscription.SubStat3;
                    case 4: return inscription.SubStat4;
                    default: return string.Empty;
                }
            }

            void SetSubStatValue(int index, string stat, float addValue, string tier, bool append)
            {
                if (append)
                {
                    SetSubStat(inscription, index, stat, addValue, tier);
                    return;
                }

                switch (index)
                {
                    case 1:
                        inscription.SubValue1 += addValue;
                        inscription.SubTier1 = tier;
                        break;
                    case 2:
                        inscription.SubValue2 += addValue;
                        inscription.SubTier2 = tier;
                        break;
                    case 3:
                        inscription.SubValue3 += addValue;
                        inscription.SubTier3 = tier;
                        break;
                    case 4:
                        inscription.SubValue4 += addValue;
                        inscription.SubTier4 = tier;
                        break;
                }
            }
        }

        private void UpgradeEquippedInscription(InscriptionSlotState slot)
        {
            if (slot == null)
            {
                return;
            }

            var nextLevel = Math.Max(0, Math.Min(15, slot.UpgradeLevel + 1));
            slot.UpgradeLevel = nextLevel;
            slot.MainValue = GetRuneMainStatValue(slot.QualityId, slot.MainStat, nextLevel);
            ApplyRuneSubStatUpgrade(slot.QualityId, slot.MainStat, nextLevel, GetSubStatCount(slot), GetSubStat, SetSubStatValue);

            string GetSubStat(int index)
            {
                switch (index)
                {
                    case 1: return slot.SubStat1;
                    case 2: return slot.SubStat2;
                    case 3: return slot.SubStat3;
                    case 4: return slot.SubStat4;
                    default: return string.Empty;
                }
            }

            void SetSubStatValue(int index, string stat, float addValue, string tier, bool append)
            {
                if (append)
                {
                    SetSubStat(slot, index, stat, addValue, tier);
                    return;
                }

                switch (index)
                {
                    case 1:
                        slot.SubValue1 += addValue;
                        slot.SubTier1 = tier;
                        break;
                    case 2:
                        slot.SubValue2 += addValue;
                        slot.SubTier2 = tier;
                        break;
                    case 3:
                        slot.SubValue3 += addValue;
                        slot.SubTier3 = tier;
                        break;
                    case 4:
                        slot.SubValue4 += addValue;
                        slot.SubTier4 = tier;
                        break;
                }
            }
        }

        private void ApplyRuneSubStatUpgrade(string qualityId, string mainStat, int upgradeLevel, int existingCount, Func<int, string> getSubStat, Action<int, string, float, string, bool> setSubStat)
        {
            if (upgradeLevel != 3 && upgradeLevel != 6 && upgradeLevel != 9 && upgradeLevel != 12)
            {
                return;
            }

            existingCount = Math.Max(0, Math.Min(4, existingCount));
            if (existingCount < 4)
            {
                var usedStats = new List<string>();
                if (!string.IsNullOrWhiteSpace(mainStat))
                {
                    usedStats.Add(mainStat);
                }

                for (var index = 1; index <= existingCount; index++)
                {
                    var stat = getSubStat(index);
                    if (!string.IsNullOrWhiteSpace(stat))
                    {
                        usedStats.Add(stat);
                    }
                }

                var newStat = RollSecondaryAffixStat(usedStats);
                var rolled = RollInscriptionStatValue(qualityId, newStat);
                setSubStat(existingCount + 1, newStat, rolled.Value, rolled.Tier, true);
                return;
            }

            var targetIndex = random.Next(1, existingCount + 1);
            var targetStat = getSubStat(targetIndex);
            if (string.IsNullOrWhiteSpace(targetStat))
            {
                return;
            }

            var roll = RollInscriptionStatValue(qualityId, targetStat);
            setSubStat(targetIndex, targetStat, roll.Value, roll.Tier, false);
        }

        private (float Min, float Max, string Tier) RollInscriptionTierRange(string qualityId, string stat)
        {
            var range = GetRuneSubStatRollRange(qualityId, stat);
            return (range.Min, range.Max, "ROLL");
        }

        private static (float Min, float Max) GetRuneSubStatRollRange(string qualityId, string stat)
        {
            var stars = RuneStarsForQuality(qualityId);
            switch (stat)
            {
                case "SpdFlat":
                    return stars >= 6 ? (4f, 6f) : stars >= 5 ? (3f, 5f) : stars >= 4 ? (3f, 4f) : stars >= 3 ? (2f, 3f) : (1f, 2f);
                case "CritRate":
                    return stars >= 6 ? (0.04f, 0.06f) : stars >= 5 ? (0.03f, 0.05f) : stars >= 4 ? (0.03f, 0.04f) : stars >= 3 ? (0.02f, 0.03f) : (0.01f, 0.02f);
                case "CritDamage":
                    return stars >= 6 ? (0.04f, 0.07f) : stars >= 5 ? (0.03f, 0.06f) : stars >= 4 ? (0.03f, 0.05f) : stars >= 3 ? (0.02f, 0.04f) : (0.01f, 0.03f);
                case "Accuracy":
                case "Resistance":
                    return stars >= 6 ? (0.04f, 0.08f) : stars >= 5 ? (0.03f, 0.07f) : stars >= 4 ? (0.03f, 0.06f) : stars >= 3 ? (0.02f, 0.05f) : (0.01f, 0.04f);
                default:
                    return stars >= 6 ? (0.05f, 0.08f) : stars >= 5 ? (0.04f, 0.07f) : stars >= 4 ? (0.03f, 0.06f) : stars >= 3 ? (0.02f, 0.05f) : (0.01f, 0.04f);
            }
        }

        private static float GetRuneMainStatMaxValue(string qualityId, string stat)
        {
            return GetRuneMainStatValue(qualityId, stat, 15);
        }

        private static float GetRuneMainStatValue(string qualityId, string stat, int upgradeLevel)
        {
            var stars = RuneStarsForQuality(qualityId);
            var level = Math.Max(0, Math.Min(15, upgradeLevel));
            var bounds = GetRuneMainStatBounds(stars, stat);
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

        private static (float Min, float Max) GetRuneMainStatBounds(int stars, string stat)
        {
            if (stat == "SpdFlat")
            {
                switch (stars)
                {
                    case 6: return (7f, 42f);
                    case 5: return (5f, 39f);
                    case 4: return (4f, 30f);
                    case 3: return (3f, 25f);
                    case 2: return (2f, 19f);
                    default: return (1f, 18f);
                }
            }

            if (stat == "CritRate")
            {
                switch (stars)
                {
                    case 6: return (0.07f, 0.58f);
                    case 5: return (0.05f, 0.47f);
                    case 4: return (0.04f, 0.41f);
                    case 3: return (0.03f, 0.37f);
                    case 2: return (0.02f, 0.20f);
                    default: return (0.01f, 0.18f);
                }
            }

            if (stat == "CritDamage")
            {
                switch (stars)
                {
                    case 6: return (0.11f, 0.80f);
                    case 5: return (0.08f, 0.65f);
                    case 4: return (0.06f, 0.58f);
                    case 3: return (0.04f, 0.43f);
                    case 2: return (0.03f, 0.37f);
                    default: return (0.02f, 0.20f);
                }
            }

            if (stat == "Accuracy" || stat == "Resistance")
            {
                switch (stars)
                {
                    case 6: return (0.12f, 0.64f);
                    case 5: return (0.09f, 0.51f);
                    case 4: return (0.06f, 0.44f);
                    case 3: return (0.04f, 0.38f);
                    case 2: return (0.02f, 0.20f);
                    default: return (0.01f, 0.18f);
                }
            }

            switch (stars)
            {
                case 6: return (0.11f, 0.63f);
                case 5: return (0.08f, 0.51f);
                case 4: return (0.05f, 0.43f);
                case 3: return (0.04f, 0.38f);
                case 2: return (0.02f, 0.20f);
                default: return (0.01f, 0.18f);
            }
        }

        private static int RuneStarsForQuality(string qualityId)
        {
            switch (qualityId)
            {
                case "LE": return 6;
                case "UR": return 5;
                case "SSR": return 4;
                case "SR": return 3;
                case "R": return 2;
                default: return 1;
            }
        }

        private string RollRuneRarity()
        {
            var roll = random.Next(1000);
            if (roll < 40) return "Legend";
            if (roll < 160) return "Hero";
            if (roll < 410) return "Rare";
            if (roll < 700) return "Magic";
            return "Normal";
        }

        private static int InitialRuneSubStatCount(string rarity)
        {
            switch (rarity)
            {
                case "Legend": return 4;
                case "Hero": return 3;
                case "Rare": return 2;
                case "Magic": return 1;
                default: return 0;
            }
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
            var stars = RuneStarsForQuality(qualityId);
            var level = Math.Max(1, Math.Min(15, targetLevel));
            var starScale = stars * stars;
            var levelScale = new[]
            {
                0, 1, 1, 2, 3, 4, 6, 9, 13, 19, 28, 42, 63, 95, 145, 220
            };
            return Math.Max(10, (int)Math.Round(starScale * levelScale[level] * 12f / 10f) * 10);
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
