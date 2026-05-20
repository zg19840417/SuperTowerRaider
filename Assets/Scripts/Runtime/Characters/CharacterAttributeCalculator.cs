using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Characters
{
    public sealed class InscriptionResonanceBonus
    {
        public string ResonanceId;
        public int PieceCount;
        public string Effect;
        public float Value;
    }

    public sealed class CharacterAttributeCalculator
    {
        public const int MaxCharacterLevel = 99;
        private const float DecadeLevelHpAtkGrowthRate = 0.10f;
        public const float HpToAttributePointRatioLevel1 = 3.0f;
        public const float HpToAttributePointRatioMax = 6.0f;
        public const float RatingScoreScale = 0.001f;
        private const float RatingFullSkillEv = 551f;
        private readonly GameDataStore store;

        public CharacterAttributeCalculator(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public CharacterStats CalculateFinalStats(
            CharacterInstance instance,
            CharacterStats buffBonus)
        {
            return CalculateFinalStats(instance, buffBonus, null);
        }

        public CharacterStats CalculateFinalStats(
            CharacterInstance instance,
            CharacterStats buffBonus,
            PlayerRuntimeState state)
        {
            if (instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            var statMultiplier = instance.StatMultiplier <= 0f ? 1f : instance.StatMultiplier;
            var hpMultiplier = instance.HpStatMultiplier <= 0f ? 1f : instance.HpStatMultiplier;
            var atkMultiplier = instance.AtkStatMultiplier <= 0f ? 1f : instance.AtkStatMultiplier;
            var spdMultiplier = instance.SpdStatMultiplier <= 0f ? 1f : instance.SpdStatMultiplier;
            var familyMultiplier = state == null
                || !string.IsNullOrWhiteSpace(instance.EnemyType)
                || !FamilyPrestigeService.IsPrestigeQuality(instance.Quality)
                ? 1f
                : FamilyPrestigeService.GetStatMultiplier(state, FamilyPrestigeService.GetFamilyId(instance.ModelId));
            var scaledBase = CalculateStatsAtLevel(instance);
            var baseFinal = new CharacterStats(
                RoundStat(scaledBase.Hp * statMultiplier * hpMultiplier * familyMultiplier),
                RoundStat(scaledBase.Atk * statMultiplier * atkMultiplier * familyMultiplier),
                0,
                RoundStat(scaledBase.Spd * spdMultiplier),
                ResolvePercentStat(scaledBase.CritRate, RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(scaledBase.CritDamage, RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(scaledBase.Accuracy, RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(scaledBase.Resistance, RuntimeGameRules.DefaultResistancePercent));

            return ApplyProfessionStatBonus(instance, ApplyInscriptionStats(instance, baseFinal)) + buffBonus;
        }

        private static CharacterStats ApplyProfessionStatBonus(CharacterInstance instance, CharacterStats stats)
        {
            if (instance == null)
            {
                return stats;
            }

            if (RuntimeGameRules.HasAttackProfessionEffect(instance.Profession))
            {
                stats.CritRate = Math.Min(100, stats.CritRate + 15);
            }

            if (RuntimeGameRules.HasSupportProfessionEffect(instance.Profession))
            {
                stats.Accuracy = Math.Min(100, stats.Accuracy + 15);
            }

            return stats;
        }

        private CharacterStats ApplyInscriptionStats(CharacterInstance instance, CharacterStats stats)
        {
            if (instance.InscriptionSlots == null)
            {
                return stats;
            }

            var hpPercent = 0f;
            var atkPercent = 0f;
            var spdPercent = 0f;
            var spdFlat = 0f;
            var critRate = 0f;
            var critDamage = 0f;
            var accuracy = 0f;
            var resistance = 0f;

            foreach (var slot in instance.InscriptionSlots)
            {
                if (slot == null || string.IsNullOrWhiteSpace(slot.InscriptionInstanceId))
                {
                    continue;
                }

                AddInscriptionStat(slot.MainStat, slot.MainValue, ref hpPercent, ref atkPercent, ref spdPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
                AddInscriptionStat(slot.SubStat1, ResolveConditionalAffixValue(instance, slot, 1), ref hpPercent, ref atkPercent, ref spdPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
                AddInscriptionStat(slot.SubStat2, ResolveConditionalAffixValue(instance, slot, 2), ref hpPercent, ref atkPercent, ref spdPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
                AddInscriptionStat(slot.SubStat3, ResolveConditionalAffixValue(instance, slot, 3), ref hpPercent, ref atkPercent, ref spdPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
                AddInscriptionStat(slot.SubStat4, ResolveConditionalAffixValue(instance, slot, 4), ref hpPercent, ref atkPercent, ref spdPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
            }

            foreach (var resonanceBonus in GetActiveInscriptionResonanceBonuses(instance))
            {
                AddInscriptionStat(resonanceBonus.Effect, resonanceBonus.Value, ref hpPercent, ref atkPercent, ref spdPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
            }

            return new CharacterStats(
                RoundStat(stats.Hp * (1f + hpPercent)),
                RoundStat(stats.Atk * (1f + atkPercent)),
                0,
                RoundStat(stats.Spd * (1f + spdPercent) + spdFlat),
                Math.Min(100, stats.CritRate + RoundStat(critRate * 100f)),
                Math.Min(230, stats.CritDamage + RoundStat(critDamage * 100f)),
                Math.Min(100, stats.Accuracy + RoundStat(accuracy * 100f)),
                Math.Min(100, stats.Resistance + RoundStat(resistance * 100f)));
        }

        public List<InscriptionResonanceBonus> GetActiveInscriptionResonanceBonuses(CharacterInstance instance)
        {
            var result = new List<InscriptionResonanceBonus>();
            if (instance == null || instance.InscriptionSlots == null)
            {
                return result;
            }

            var countsByResonanceId = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var slot in instance.InscriptionSlots)
            {
                if (slot == null || string.IsNullOrWhiteSpace(slot.InscriptionInstanceId) || string.IsNullOrWhiteSpace(slot.TemplateId))
                {
                    continue;
                }

                if (!store.InscriptionBookById.TryGetValue(slot.TemplateId, out var book)
                    || book == null
                    || string.IsNullOrWhiteSpace(book.ResonanceId)
                    || !store.InscriptionResonanceById.TryGetValue(book.ResonanceId, out var resonance)
                    || resonance == null
                    || !resonance.Enabled)
                {
                    continue;
                }

                countsByResonanceId.TryGetValue(book.ResonanceId, out var count);
                countsByResonanceId[book.ResonanceId] = count + 1;
            }

            foreach (var pair in countsByResonanceId)
            {
                if (!store.InscriptionResonanceById.TryGetValue(pair.Key, out var resonance) || resonance == null || !resonance.Enabled)
                {
                    continue;
                }

                var requiredPieces = resonance.RequiredPieces > 0 ? resonance.RequiredPieces : 2;
                var effect = requiredPieces >= 4 ? resonance.Effect4 : resonance.Effect2;
                var value = requiredPieces >= 4 ? resonance.Value4 : resonance.Value2;
                if (pair.Value >= requiredPieces && !string.IsNullOrWhiteSpace(effect))
                {
                    result.Add(new InscriptionResonanceBonus { ResonanceId = resonance.Id, PieceCount = requiredPieces, Effect = effect, Value = value });
                }
            }

            return result;
        }

        private static void AddInscriptionStat(
            string stat,
            float value,
            ref float hpPercent,
            ref float atkPercent,
            ref float spdPercent,
            ref float spdFlat,
            ref float critRate,
            ref float critDamage,
            ref float accuracy,
            ref float resistance)
        {
            if (string.IsNullOrWhiteSpace(stat) || Math.Abs(value) <= 0.0001f)
            {
                return;
            }

            switch (stat)
            {
                case "HpPercent":
                case "TeamHpPercent":
                    hpPercent += value;
                    break;
                case "AtkPercent":
                case "TeamAtkPercent":
                    atkPercent += value;
                    break;
                case "SpdPercent":
                    spdPercent += value;
                    break;
                case "SpdFlat":
                    spdFlat += value;
                    break;
                case "CritRate":
                    critRate += value;
                    break;
                case "CritDamage":
                    critDamage += value;
                    break;
                case "Accuracy":
                case "TeamAccuracy":
                    accuracy += value;
                    break;
                case "Resistance":
                case "TeamResistance":
                    resistance += value;
                    break;
            }
        }

        public float CalculateRatingScore(
            CharacterModelRecord model,
            CharacterStats baseStats,
            CharacterAptitudes aptitudes)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (!store.CharacterAptitudeRangeById.ContainsKey(model.AptitudeRangeId))
            {
                throw new InvalidOperationException("缺少小人资质范围：" + model.AptitudeRangeId);
            }

            return CalculateLevelMaxAttributePoints(baseStats, aptitudes);
        }

        public float CalculateRatingScore(
            CharacterModelRecord model,
            CharacterStats baseStats,
            CharacterAptitudes aptitudes,
            int level)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (!store.CharacterAptitudeRangeById.ContainsKey(model.AptitudeRangeId))
            {
                throw new InvalidOperationException("Missing character aptitude range: " + model.AptitudeRangeId);
            }

            var stats = CalculateStatsAtLevel(baseStats, aptitudes, level);
            return CalculateRatingScore(stats, level, null);
        }

        public void RefreshRating(CharacterInstance instance)
        {
            if (!store.CharacterModelById.TryGetValue(instance.ModelId, out var model))
            {
                throw new InvalidOperationException("缺少小人模板：" + instance.ModelId);
            }

            var stats = CalculateFinalStats(instance, CharacterStats.Zero);
            instance.RatingScore = CalculateInstanceRatingScore(stats, instance.Level, instance);
            instance.Quality = GetQuality(instance.ModelId, instance.RatingScore);
        }

        public CharacterQuality GetQuality(string modelId, float ratingScore)
        {
            if (!store.CharacterModelById.TryGetValue(modelId, out var model)
                || !store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var aptitudeRange))
            {
                return CharacterQuality.N;
            }

            if (Enum.TryParse(model.QualityId, out CharacterQuality fixedQuality))
            {
                return fixedQuality;
            }

            var minScore = CalculateTemplateExtremeLevelMaxAttributePoints(model.Profession, aptitudeRange, false);
            var maxScore = CalculateTemplateExtremeLevelMaxAttributePoints(model.Profession, aptitudeRange, true);
            if (maxScore <= minScore)
            {
                return CharacterQuality.N;
            }

            var normalized = Clamp01((ratingScore - minScore) / (maxScore - minScore));
            if (normalized >= 0.95f)
            {
                return CharacterQuality.LE;
            }

            if (normalized >= 0.8f)
            {
                return CharacterQuality.UR;
            }

            if (normalized >= 0.6f)
            {
                return CharacterQuality.SSR;
            }

            if (normalized >= 0.4f)
            {
                return CharacterQuality.SR;
            }

            return normalized >= 0.2f ? CharacterQuality.R : CharacterQuality.N;
        }

        public static float CalculateLevelMaxAttributePoints(CharacterStats baseStats, CharacterAptitudes aptitudes)
        {
            var stats = new CharacterStats(
                RoundStat(aptitudes.Hp),
                RoundStat(aptitudes.Atk),
                0,
                RoundStat(aptitudes.Spd),
                RoundStat(aptitudes.CritRate),
                RoundStat(aptitudes.CritDamage),
                RoundStat(aptitudes.Accuracy),
                RoundStat(aptitudes.Resistance));
            return CalculateRatingScore(stats, MaxCharacterLevel, null);
        }

        public static float CalculateAttributePoints(CharacterStats stats, int level)
        {
            return CalculateRatingScore(stats, level, 0f);
        }

        public static float CalculateRatingScore(CharacterStats stats, int level, CharacterInstance instance)
        {
            return CalculateRatingScore(stats, level, instance == null ? 0f : CalculateSkillRatingMultiplier(instance.SkillIds, instance.GetSkillLevel));
        }

        private float CalculateInstanceRatingScore(CharacterStats stats, int level, CharacterInstance instance)
        {
            return CalculateRatingScore(stats, level, instance == null ? 1f : CalculateSkillRatingMultiplier(instance));
        }

        private static float CalculateRatingScore(CharacterStats stats, int level, float skillMultiplier)
        {
            var hpValue = Math.Max(1f, stats.Hp) / Math.Max(0.01f, CalculateHpToAtkRatio(level));
            var atkValue = Math.Max(1f, stats.Atk);
            var speedValue = Math.Max(1f, stats.Spd);
            var basePower = hpValue * atkValue * speedValue;
            var critMultiplier = 1f + Clamp01(stats.CritRate / 100f) * Math.Max(0f, stats.CritDamage / 100f);
            var effectMultiplier = 1f
                + Math.Max(0f, stats.Accuracy) / 100f
                + Math.Max(0f, stats.Resistance) / 100f;
            var attributeScore = basePower
                * critMultiplier
                * effectMultiplier
                * RatingScoreScale;
            var skillScoreMultiplier = 1f + Math.Max(0f, skillMultiplier);
            return attributeScore * skillScoreMultiplier;
        }

        public static float CalculateHpToAtkRatio(int level)
        {
            var t = CalculateLevelProgress(level);
            return HpToAttributePointRatioLevel1
                + (HpToAttributePointRatioMax - HpToAttributePointRatioLevel1) * t;
        }

        public static CharacterStats CalculateBaseStatsFromInitRange(CharacterInitRangeRecord initRange)
        {
            if (initRange == null)
            {
                throw new ArgumentNullException(nameof(initRange));
            }

            return new CharacterStats(
                Math.Max(1, initRange.HpMax),
                Math.Max(1, initRange.AtkMax),
                0,
                Math.Max(1, initRange.SpdMax),
                ResolvePercentStat(initRange.CritRateMax, RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(initRange.CritDamageMax, RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(initRange.AccuracyMax, RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(initRange.ResistanceMax, RuntimeGameRules.DefaultResistancePercent));
        }

        public static CharacterStats CalculateStatsAtLevel(CharacterStats baseStats, CharacterAptitudes maxStats, int level)
        {
            var clampedLevel = Math.Max(1, Math.Min(MaxCharacterLevel, level));
            return new CharacterStats(
                RoundStat(CalculateGrowthStat(baseStats.Hp, maxStats.Hp, clampedLevel)),
                RoundStat(CalculateGrowthStat(baseStats.Atk, maxStats.Atk, clampedLevel)),
                0,
                RoundStat(baseStats.Spd),
                ResolvePercentStat(baseStats.CritRate, RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(baseStats.CritDamage, RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(baseStats.Accuracy, RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(baseStats.Resistance, RuntimeGameRules.DefaultResistancePercent));
        }

        public static CharacterStats CalculateStatsAtLevel(CharacterInstance instance)
        {
            if (instance == null)
            {
                return CharacterStats.Zero;
            }

            return CalculateStatsAtLevel(instance.BaseStats, instance.Aptitudes, instance.Level);
        }

        public static float CalculateTemplateExtremeLevelMaxAttributePoints(
            string profession,
            CharacterAptitudeRangeRecord aptitudeRange,
            bool maximum)
        {
            var maxStats = maximum
                ? new CharacterAptitudes(aptitudeRange.HpAptMax, aptitudeRange.AtkAptMax, 0f, aptitudeRange.SpdAptMax, 0f, 0f, 0f, 0f)
                : new CharacterAptitudes(aptitudeRange.HpAptMin, aptitudeRange.AtkAptMin, 0f, aptitudeRange.SpdAptMin, 0f, 0f, 0f, 0f);

            return CalculateAttributePoints(
                new CharacterStats(
                    RoundStat(maxStats.Hp),
                    RoundStat(maxStats.Atk),
                    0,
                    RoundStat(maxStats.Spd),
                    0,
                    0,
                    0,
                    0),
                MaxCharacterLevel);
        }

        private static float Lerp(float from, float to, float t)
        {
            return from + (to - from) * t;
        }

        private static float CalculateLevelProgress(int level)
        {
            return Math.Max(0f, Math.Min(1f, (Math.Max(1f, level) - 1f) / (MaxCharacterLevel - 1f)));
        }

        private static float ResolveConditionalAffixValue(CharacterInstance instance, InscriptionSlotState slot, int affixIndex)
        {
            if (slot == null)
            {
                return 0f;
            }

            var value = affixIndex == 1 ? slot.SubValue1 : affixIndex == 2 ? slot.SubValue2 : affixIndex == 3 ? slot.SubValue3 : slot.SubValue4;
            if (!IsConditionalAffix(slot, affixIndex) || !IsAffixConditionMatched(instance, slot))
            {
                return value;
            }

            return value * 2f;
        }

        private static bool IsConditionalAffix(InscriptionSlotState slot, int affixIndex)
        {
            if (slot == null)
            {
                return false;
            }

            return false;
        }

        private static bool IsAffixConditionMatched(CharacterInstance instance, InscriptionSlotState slot)
        {
            if (instance == null || slot == null || string.IsNullOrWhiteSpace(slot.BonusConditionType))
            {
                return false;
            }

            switch (slot.BonusConditionType)
            {
                case "Profession":
                    return string.Equals(slot.BonusConditionValue, instance.Profession, StringComparison.Ordinal);
                case "Element":
                    return string.Equals(slot.BonusConditionValue, instance.Element, StringComparison.Ordinal);
                case "Family":
                    return string.Equals(slot.BonusConditionValue, FamilyPrestigeService.GetFamilyId(instance.ModelId), StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        private static float CalculateGrowthStat(float baseValue, float maxValue, int level)
        {
            var safeBase = Math.Max(1f, baseValue);
            var safeMax = Math.Max(safeBase, maxValue);
            if (level <= 1 || Math.Abs(safeMax - safeBase) < 0.001f)
            {
                return safeBase;
            }

            var fullDecadeBoostCount = CountDecadeBoosts(MaxCharacterLevel);
            var decadeBoostCount = CountDecadeBoosts(level);
            var regularTarget = safeMax / safeBase / Math.Pow(1f + DecadeLevelHpAtkGrowthRate, fullDecadeBoostCount);
            var regularMultiplier = Math.Pow(Math.Max(1.0, regularTarget), 1f / (MaxCharacterLevel - 1f));
            var growth = Math.Pow(regularMultiplier, level - 1f) * Math.Pow(1f + DecadeLevelHpAtkGrowthRate, decadeBoostCount);
            return (float)(safeBase * growth);
        }

        private static int CountDecadeBoosts(int level)
        {
            var clampedLevel = Math.Max(1, Math.Min(MaxCharacterLevel, level));
            var count = 0;
            for (var currentLevel = 2; currentLevel <= clampedLevel; currentLevel++)
            {
                if (currentLevel % 10 == 0)
                {
                    count++;
                }
            }

            return count;
        }

        private float CalculateSkillRatingMultiplier(CharacterInstance instance)
        {
            if (instance == null || instance.SkillIds == null || instance.SkillIds.Length == 0)
            {
                return 1f;
            }

            return CalculateSkillRatingMultiplier(instance.SkillIds, instance.GetSkillLevel);
        }

        private static float CalculateSkillRatingMultiplier(string[] skillIds, Func<string, int> getSkillLevel)
        {
            if (skillIds == null || skillIds.Length == 0 || getSkillLevel == null)
            {
                return 1f;
            }

            var totalEv = 0f;
            for (var i = 0; i < skillIds.Length; i++)
            {
                var skillId = skillIds[i];
                var level = getSkillLevel(skillId);
                if (level <= 0 || string.IsNullOrWhiteSpace(skillId))
                {
                    continue;
                }

                totalEv += CalculateSkillRatingContribution(level, i);
            }

            return totalEv <= 0f ? 0f : Math.Max(0f, totalEv / RatingFullSkillEv);
        }

        private static float CalculateSkillRatingContribution(int level, int slotIndex)
        {
            var slot = slotIndex + 1;
            if (slot <= 1)
            {
                if (level <= 1)
                {
                    return 100f;
                }

                if (level == 2)
                {
                    return 112f;
                }

                return level == 3 ? 124f : 136f;
            }

            if (slot == 2)
            {
                if (level <= 1)
                {
                    return 125f;
                }

                return level == 2 ? 155f : 185f;
            }

            if (level <= 1)
            {
                return 150f;
            }

            return level == 2 ? 190f : 230f;
        }

        private static float ResolveSkillPower(SkillRecord skill, int level)
        {
            if (skill == null)
            {
                return 0f;
            }

            if (level <= 1)
            {
                return skill.PowerLevel1 > 0f ? skill.PowerLevel1 : skill.Power;
            }

            if (level == 2)
            {
                return skill.PowerLevel2 > 0f ? skill.PowerLevel2 : skill.Power;
            }

            if (level == 3)
            {
                return skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2 > 0f ? skill.PowerLevel2 : skill.Power;
            }

            return skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2 > 0f ? skill.PowerLevel2 : skill.Power;
        }

        private static int ResolveSkillCooldown(SkillRecord skill, int level)
        {
            if (skill == null)
            {
                return 0;
            }

            if (level <= 1)
            {
                return skill.CooldownLevel1 > 0 ? skill.CooldownLevel1 : skill.Cooldown;
            }

            if (level == 2)
            {
                return skill.CooldownLevel2 > 0 ? skill.CooldownLevel2 : skill.Cooldown;
            }

            if (level == 3)
            {
                return skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2 > 0 ? skill.CooldownLevel2 : skill.Cooldown;
            }

            return skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2 > 0 ? skill.CooldownLevel2 : skill.Cooldown;
        }

        private static float ResolveTargetRatingMultiplier(string targetType)
        {
            if (string.IsNullOrWhiteSpace(targetType))
            {
                return 1f;
            }

            switch (targetType)
            {
                case "AllEnemy":
                case "AllAlly":
                    return 3f;
                case "SameRowEnemy":
                case "FrontRowEnemy":
                case "LowestHpAlly3":
                case "RandomEnemy":
                    return 2f;
                case "LowestHpAlly2":
                case "LowestGaugeAlly2":
                case "HighestGaugeEnemy2":
                    return 1.5f;
                default:
                    return 1f;
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }

        private static int RoundStat(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        private static int ResolvePercentStat(int value, int defaultValue)
        {
            return value > 0 ? value : defaultValue;
        }
    }
}
