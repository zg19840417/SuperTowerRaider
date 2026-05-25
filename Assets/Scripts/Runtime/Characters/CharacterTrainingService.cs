using System;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Characters
{
    public sealed class CharacterTrainingService
    {
        private readonly GameDataStore store;
        private readonly CharacterAttributeCalculator calculator;

        public CharacterTrainingService(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            calculator = new CharacterAttributeCalculator(store);
        }

        public CharacterTrainingResult TrainOneLevel(PlayerRuntimeState state, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("TXT_TRAINING_ERROR_EMPTY_STATE");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_TRAINING_ERROR_CHARACTER_NOT_FOUND");
            }

            var maxLevel = GetCharacterLevelCap(state);
            if (character.Level >= maxLevel)
            {
                return Fail("TXT_TRAINING_ERROR_LEVEL_CAP");
            }

            var materialCost = GetUpgradeMaterialCost(character.Level);
            var materialId = GetElementMaterialItemId(character.Element);
            var cost = materialCost > 0 ? 0 : GetUpgradeGoldCost(character.Level);
            if (cost <= 0 && materialCost <= 0)
            {
                return Fail("TXT_TRAINING_ERROR_MISSING_COST");
            }

            var breakthroughEquipmentTier = InventoryService.ResolveBreakthroughEquipmentTier(character.Level);
            if (breakthroughEquipmentTier > 0 && !HasFullEquipmentTier(character, breakthroughEquipmentTier))
            {
                return Fail("TXT_TRAINING_ERROR_BREAKTHROUGH_EQUIPMENT_REQUIRED");
            }

            if (state.Gold < cost)
            {
                return Fail("TXT_TRAINING_ERROR_GOLD_NOT_ENOUGH");
            }

            if (materialCost > 0 && GetStackableItemCount(state, materialId) < materialCost)
            {
                return Fail("TXT_TRAINING_ERROR_MATERIAL_NOT_ENOUGH");
            }

            state.Gold -= cost;
            SpendStackableItem(state, materialId, materialCost);
            character.Level++;
            character.Exp = 0;
            CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            if (breakthroughEquipmentTier > 0)
            {
                ClearEquippedEquipmentTier(character, breakthroughEquipmentTier);
            }

            calculator.RefreshRating(character);
            return new CharacterTrainingResult
            {
                Success = true,
                GoldCost = cost,
                MaterialItemId = materialId,
                MaterialCost = materialCost,
                BreakthroughEquipmentTier = breakthroughEquipmentTier,
                NewLevel = character.Level,
                LevelCap = maxLevel,
            };
        }

        public CharacterTrainingResult ResetLevel(PlayerRuntimeState state, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("TXT_TRAINING_ERROR_EMPTY_STATE");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_TRAINING_ERROR_CHARACTER_NOT_FOUND");
            }

            if (character.Level <= 1)
            {
                return Fail("TXT_TRAINING_ERROR_ALREADY_LEVEL_ONE");
            }

            var refund = GetResetGoldRefund(character.Level);
            state.Gold += refund;
            character.Level = 1;
            character.Exp = 0;
            CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            calculator.RefreshRating(character);
            return new CharacterTrainingResult
            {
                Success = true,
                GoldRefund = refund,
                NewLevel = character.Level,
                LevelCap = GetCharacterLevelCap(state),
            };
        }

        public int GetCharacterLevelCap(PlayerRuntimeState state)
        {
            return Math.Min(CharacterAttributeCalculator.MaxCharacterLevel, GetMaxCharacterLevel());
        }

        public int GetUpgradeGoldCost(int currentLevel)
        {
            if (!store.CharacterExpByLevel.TryGetValue(Math.Max(1, currentLevel), out var record))
            {
                return 0;
            }

            return Math.Max(0, record.ExpToNext);
        }

        public int GetUpgradeMaterialCost(int currentLevel)
        {
            var targetLevel = Math.Max(1, currentLevel) + 1;
            return targetLevel % 10 == 0 ? 1 : 0;
        }

        public string GetElementMaterialItemId(string element)
        {
            switch (element)
            {
                case RuntimeGameRules.ElementWater:
                    return "item_water_dew";
                case RuntimeGameRules.ElementFire:
                    return "item_fire_seed";
                case RuntimeGameRules.ElementWind:
                    return "item_wind_leaf";
                case RuntimeGameRules.ElementLight:
                    return "item_light_sunlight";
                case RuntimeGameRules.ElementDark:
                    return "item_dark_energy";
                default:
                    return string.Empty;
            }
        }

        private static int GetStackableItemCount(PlayerRuntimeState state, string itemId)
        {
            if (state == null || state.StackableItems == null || string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            foreach (var item in state.StackableItems)
            {
                if (item != null && item.ItemId == itemId)
                {
                    return Math.Max(0, item.Count);
                }
            }

            return 0;
        }

        private static void SpendStackableItem(PlayerRuntimeState state, string itemId, int count)
        {
            if (state == null || state.StackableItems == null || string.IsNullOrWhiteSpace(itemId) || count <= 0)
            {
                return;
            }

            foreach (var item in state.StackableItems)
            {
                if (item != null && item.ItemId == itemId)
                {
                    item.Count = Math.Max(0, item.Count - count);
                    return;
                }
            }
        }

        public int GetResetGoldRefund(int currentLevel)
        {
            var refund = 0;
            for (var level = 1; level < Math.Max(1, currentLevel); level++)
            {
                refund += GetUpgradeMaterialCost(level) > 0 ? 0 : GetUpgradeGoldCost(level);
            }

            return refund;
        }

        private CharacterInstance FindCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            if (string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return null;
            }

            foreach (var character in state.Characters)
            {
                if (character.InstanceId == characterInstanceId)
                {
                    return character;
                }
            }

            return null;
        }

        private int GetMaxCharacterLevel()
        {
            if (!store.TryGetConfigInt("MaxCharacterLevel", out var value) || value <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: MaxCharacterLevel");
            }

            return value;
        }

        private bool HasFullEquipmentTier(CharacterInstance character, int tier)
        {
            if (character == null)
            {
                return false;
            }

            character.EnsureInscriptionSlots();
            for (var slotIndex = 1; slotIndex <= 6; slotIndex++)
            {
                var slot = character.InscriptionSlots.Find(item => item != null && item.SlotIndex == slotIndex);
                if (slot == null
                    || string.IsNullOrWhiteSpace(slot.TemplateId)
                    || !string.Equals(slot.FamilyId, character.Profession, StringComparison.Ordinal)
                    || !store.InscriptionBookById.TryGetValue(slot.TemplateId, out var record)
                    || InventoryService.ResolveEquipmentRequirementTier(record) != tier)
                {
                    return false;
                }
            }

            return true;
        }

        private void ClearEquippedEquipmentTier(CharacterInstance character, int tier)
        {
            if (character == null || tier <= 0)
            {
                return;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null
                    || string.IsNullOrWhiteSpace(slot.TemplateId)
                    || !store.InscriptionBookById.TryGetValue(slot.TemplateId, out var record)
                    || InventoryService.ResolveEquipmentRequirementTier(record) != tier)
                {
                    continue;
                }

                slot.InscriptionInstanceId = string.Empty;
                slot.TemplateId = string.Empty;
                slot.FamilyId = string.Empty;
                slot.InscriptionType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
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
                slot.SlotNumber = slot.SlotIndex;
                slot.BonusConditionType = string.Empty;
                slot.BonusConditionValue = string.Empty;
                slot.ExclusiveCharacterModelId = string.Empty;
                slot.SpecialEffectId = string.Empty;
                slot.SpecialEffectValue = 0f;
            }
        }

        private static CharacterTrainingResult Fail(string reason)
        {
            return new CharacterTrainingResult { Success = false, Reason = reason };
        }
    }

    public sealed class CharacterTrainingResult
    {
        public bool Success;
        public string Reason;
        public int GoldCost;
        public string MaterialItemId;
        public int MaterialCost;
        public int BreakthroughEquipmentTier;
        public int GoldRefund;
        public int NewLevel;
        public int LevelCap;
    }
}

