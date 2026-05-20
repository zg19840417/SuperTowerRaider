using System;
using System.Collections.Generic;
using SuperTower.Runtime;

namespace SuperTower.Runtime.Characters
{
    [Serializable]
    public sealed class SkillCooldownState
    {
        public string SkillId;
        public int RemainingRounds;
    }

    [Serializable]
    public sealed class SkillLevelState
    {
        public string SkillId;
        public int Level;
    }

    [Serializable]
    public sealed class InscriptionSlotState
    {
        public int SlotIndex;
        public string SlotType;
        public bool Unlocked;
        public string InscriptionInstanceId;
        public string TemplateId;
        public string FamilyId;
        public string InscriptionType;
        public string QualityId;
        public string MainStat;
        public float MainValue;
        public string MainTier;
        public string SubStat1;
        public float SubValue1;
        public string SubTier1;
        public string SubStat2;
        public float SubValue2;
        public string SubTier2;
        public string SubStat3;
        public float SubValue3;
        public string SubTier3;
        public string SubStat4;
        public float SubValue4;
        public string SubTier4;
        public string RuneRarity;
        public int UpgradeLevel;
        public int SlotNumber;
        public string BonusConditionType;
        public string BonusConditionValue;
        public string ExclusiveCharacterModelId;
        public string SpecialEffectId;
        public float SpecialEffectValue;
    }

    public enum CharacterQuality
    {
        N,
        R,
        SR,
        SSR,
        UR,
        LE,
        SP
    }

    [Serializable]
    public sealed class CharacterInstance
    {
        public string InstanceId;
        public string ModelId;
        public string Profession;
        public string Element;
        public string EnemyType;
        public int Level;
        public int Exp;
        public CharacterStats BaseStats;
        public CharacterAptitudes Aptitudes;
        public CharacterAptitudes MaxAptitudes;
        public float StatMultiplier;
        public float HpStatMultiplier;
        public float AtkStatMultiplier;
        public float DefStatMultiplier;
        public float SpdStatMultiplier;
        public string[] SkillIds;
        public List<SkillLevelState> SkillLevels = new List<SkillLevelState>();
        public List<SkillCooldownState> SkillCooldowns = new List<SkillCooldownState>();
        public List<InscriptionSlotState> InscriptionSlots = new List<InscriptionSlotState>();
        public float RatingScore;
        public CharacterQuality Quality;
        public int TeamSlot;
        public string Row;
        public int Column;

        public void EnsureSkillLevels(int defaultLevel = 1)
        {
            SkillLevels = SkillLevels ?? new List<SkillLevelState>();
            if (SkillIds == null)
            {
                return;
            }

            foreach (var skillId in SkillIds)
            {
                if (string.IsNullOrWhiteSpace(skillId))
                {
                    continue;
                }

                var existing = FindSkillLevel(skillId);
                if (existing == null)
                {
                    SkillLevels.Add(new SkillLevelState { SkillId = skillId, Level = ClampSkillLevel(defaultLevel) });
                }
                else
                {
                    existing.Level = ClampSkillLevel(existing.Level);
                }
            }
        }

        public void EnsureInscriptionSlots()
        {
            InscriptionSlots = InscriptionSlots ?? new List<InscriptionSlotState>();
            for (var i = 1; i <= 6; i++)
            {
                if (FindInscriptionSlot(i) == null)
                {
                    InscriptionSlots.Add(new InscriptionSlotState { SlotIndex = i, Unlocked = false });
                }
            }
        }

        public int GetSkillLevel(string skillId)
        {
            var state = FindSkillLevel(skillId);
            return state == null ? 0 : ClampSkillLevel(state.Level);
        }

        public void SetSkillLevelAtLeast(string skillId, int level)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return;
            }

            SkillLevels = SkillLevels ?? new List<SkillLevelState>();
            var existing = FindSkillLevel(skillId);
            var clamped = ClampSkillLevel(level);
            if (existing == null)
            {
                SkillLevels.Add(new SkillLevelState { SkillId = skillId, Level = clamped });
                return;
            }

            existing.Level = Math.Max(ClampSkillLevel(existing.Level), clamped);
        }

        public void SetSkillLevel(string skillId, int level)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return;
            }

            SkillLevels = SkillLevels ?? new List<SkillLevelState>();
            var existing = FindSkillLevel(skillId);
            var clamped = ClampSkillLevel(level);
            if (existing == null)
            {
                SkillLevels.Add(new SkillLevelState { SkillId = skillId, Level = clamped });
                return;
            }

            existing.Level = clamped;
        }


        private SkillLevelState FindSkillLevel(string skillId)
        {
            if (SkillLevels == null)
            {
                return null;
            }

            foreach (var state in SkillLevels)
            {
                if (state != null && state.SkillId == skillId)
                {
                    return state;
                }
            }

            return null;
        }

        private InscriptionSlotState FindInscriptionSlot(int slotIndex)
        {
            if (InscriptionSlots == null)
            {
                return null;
            }

            foreach (var slot in InscriptionSlots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                {
                    return slot;
                }
            }

            return null;
        }

        private static int ClampSkillLevel(int level)
        {
            if (level < 0)
            {
                return 0;
            }

            return level > RuntimeGameRules.MaxSkillLevel ? RuntimeGameRules.MaxSkillLevel : level;
        }
    }
}

