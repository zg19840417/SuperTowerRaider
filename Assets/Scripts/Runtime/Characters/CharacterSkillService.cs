using System;
using SuperTower.Runtime;

namespace SuperTower.Runtime.Characters
{
    public sealed class CharacterSkillService
    {
        public static int GetSkillLevelCap(int characterLevel, int SkillIndex)
        {
            var level = Math.Max(1, Math.Min(CharacterAttributeCalculator.MaxCharacterLevel, characterLevel));
            if (SkillIndex == 0)
            {
                if (level >= 50)
                {
                    return 3;
                }

                if (level >= 20)
                {
                    return 2;
                }

                return 1;
            }

            if (SkillIndex == 1)
            {
                if (level >= 60)
                {
                    return 3;
                }

                if (level >= 30)
                {
                    return 2;
                }

                return 1;
            }

            if (level >= 40)
            {
                return 2;
            }

            if (level >= 10)
            {
                return 1;
            }

            return 0;
        }

        public static int GetSkillUnlockLevel(int SkillIndex)
        {
            if (SkillIndex == 0 || SkillIndex == 1)
            {
                return 1;
            }

            return 10;
        }

        public static int GetSkillLevelRequiredCharacterLevel(int SkillIndex, int skillLevel)
        {
            var level = Math.Max(1, skillLevel);
            if (SkillIndex == 0)
            {
                switch (level)
                {
                    case 1: return 1;
                    case 2: return 20;
                    default: return 50;
                }
            }

            if (SkillIndex == 1)
            {
                switch (level)
                {
                    case 1: return 1;
                    case 2: return 30;
                    default: return 60;
                }
            }

            switch (level)
            {
                case 1: return 10;
                case 2: return 40;
                default: return 0;
            }
        }

        public static string GetSkillLevelUnlockText(int SkillIndex, int skillLevel)
        {
            if (SkillIndex == 2 && skillLevel >= 3)
            {
                return "暂未开放";
            }

            return GetSkillLevelRequiredCharacterLevel(SkillIndex, skillLevel) + "级解锁";
        }

        public static int GetEffectiveSkillLevel(CharacterInstance character, string skillId)
        {
            if (character == null || string.IsNullOrWhiteSpace(skillId))
            {
                return 0;
            }

            var level = character.GetSkillLevel(skillId);
            return Math.Min(RuntimeGameRules.MaxSkillLevel, level + GetActiveSkillLevelInscriptionBonus(character, skillId));
        }

        public static bool HasActiveSkill3InscriptionBonus(CharacterInstance character)
        {
            return character != null && GetActiveSkillLevelInscriptionBonus(character, character.SkillIds != null && character.SkillIds.Length >= 3 ? character.SkillIds[2] : string.Empty) > 0;
        }

        public static bool HasActiveSkillLevelInscriptionBonus(CharacterInstance character, string skillId)
        {
            return GetActiveSkillLevelInscriptionBonus(character, skillId) > 0;
        }

        private static int GetActiveSkillLevelInscriptionBonus(CharacterInstance character, string skillId)
        {
            var skillIndex = GetSkillIndex(character, skillId);
            if (skillIndex <= 0 || character.InscriptionSlots == null)
            {
                return 0;
            }

            var expectedEffectId = "Skill" + skillIndex + "LevelPlus";
            var familyId = FamilyPrestigeService.GetFamilyId(character.ModelId);
            var bonus = 0;
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null
                    || string.IsNullOrWhiteSpace(slot.InscriptionInstanceId)
                    || !string.Equals(slot.SpecialEffectId, expectedEffectId, StringComparison.Ordinal)
                    || slot.SpecialEffectValue <= 0f
                    || !string.Equals(slot.BonusConditionType, "Family", StringComparison.Ordinal)
                    || !string.Equals(slot.BonusConditionValue, familyId, StringComparison.Ordinal))
                {
                    continue;
                }

                bonus += Math.Max(1, (int)Math.Round(slot.SpecialEffectValue));
            }

            return bonus;
        }

        private static int GetSkillIndex(CharacterInstance character, string skillId)
        {
            if (character == null || character.SkillIds == null || string.IsNullOrWhiteSpace(skillId))
            {
                return 0;
            }

            for (var i = 0; i < character.SkillIds.Length; i++)
            {
                if (string.Equals(character.SkillIds[i], skillId, StringComparison.Ordinal))
                {
                    return i + 1;
                }
            }

            return 0;
        }

        public static int GetUnlockedInscriptionSlots(int characterLevel)
        {
            var level = Math.Max(1, characterLevel);
            if (level >= 55) return 6;
            if (level >= 45) return 5;
            if (level >= 35) return 4;
            if (level >= 25) return 3;
            if (level >= 15) return 2;
            if (level >= 5) return 1;
            return 0;
        }

        public static int GetInscriptionSlotUnlockLevel(int slotIndex)
        {
            switch (slotIndex)
            {
                case 1: return 5;
                case 2: return 15;
                case 3: return 25;
                case 4: return 35;
                case 5: return 45;
                case 6: return 55;
                default: return 0;
            }
        }

        public static string GetInscriptionSlotType(string profession, int slotIndex)
        {
            switch (slotIndex)
            {
                case 1: return "Weapon";
                case 2: return "Top";
                case 3: return "Bottom";
                case 4: return "Shoes";
                case 5: return "Hands";
                case 6: return "Accessory";
                default: return "Weapon";
            }
        }

        public static void SyncSkillLevelsToCharacterLevel(CharacterInstance character)
        {
            SyncEnemySkillLevelsToCharacterLevel(character);
        }

        public static void InitializePlayerSkillLevels(CharacterInstance character)
        {
            if (character == null || character.SkillIds == null)
            {
                return;
            }

            character.EnsureSkillLevels(0);
            for (var i = 0; i < character.SkillIds.Length; i++)
            {
                character.SetSkillLevel(character.SkillIds[i], i == 2 ? 0 : 1);
            }
        }

        public static void ClampPlayerSkillLevelsToCap(CharacterInstance character)
        {
            if (character == null || character.SkillIds == null)
            {
                return;
            }

            character.EnsureSkillLevels(0);
            for (var i = 0; i < character.SkillIds.Length; i++)
            {
                var skillId = character.SkillIds[i];
                var cap = GetSkillLevelCap(character.Level, i);
                if (character.GetSkillLevel(skillId) > cap)
                {
                    character.SetSkillLevel(skillId, cap);
                }
            }
        }

        public static void RefreshInscriptionSlotStates(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null)
                {
                    continue;
                }

                slot.SlotType = GetInscriptionSlotType(character.Profession, slot.SlotIndex);
                slot.Unlocked = character.Level >= GetInscriptionSlotUnlockLevel(slot.SlotIndex);
            }
        }

        public static void SyncPlayerGrowthToCharacterLevel(CharacterInstance character)
        {
            if (character == null || character.SkillIds == null)
            {
                return;
            }

            character.EnsureSkillLevels(0);
            for (var i = 0; i < character.SkillIds.Length; i++)
            {
                character.SetSkillLevel(character.SkillIds[i], GetSkillLevelCap(character.Level, i));
            }

            RefreshInscriptionSlotStates(character);
        }

        public static void SyncEnemySkillLevelsToCharacterLevel(CharacterInstance character)
        {
            if (character == null || character.SkillIds == null)
            {
                return;
            }

            character.EnsureSkillLevels(0);
            for (var i = 0; i < character.SkillIds.Length; i++)
            {
                character.SetSkillLevel(character.SkillIds[i], GetSkillLevelCap(character.Level, i));
            }
        }
    }
}



