using System;
using SuperTower.Runtime;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Characters
{
    public sealed class CharacterAttributeCalculator
    {
        public const float HpToAttributePointRatioLevel1 = 2.0f;
        public const float HpToAttributePointRatioLevel99 = 6.0f;
        public const float RatingScoreScale = 0.02f;
        private const float RatingSpeedBaseline = 100f;
        private const float RatingFullSkillEv = 551f;
        private static readonly float[] LevelGrowthMultipliers = BuildLevelGrowthMultipliers();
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
                RoundStat(scaledBase.Spd * spdMultiplier),
                ResolvePercentStat(scaledBase.CritRate, RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(scaledBase.CritDamage, RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(scaledBase.Accuracy, RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(scaledBase.Resistance, RuntimeGameRules.DefaultResistancePercent));

            return ApplyInscriptionStats(instance, baseFinal) + buffBonus;
        }

        private static CharacterStats ApplyInscriptionStats(CharacterInstance instance, CharacterStats stats)
        {
            if (instance.InscriptionSlots == null)
            {
                return stats;
            }

            var hpPercent = 0f;
            var atkPercent = 0f;
            var spdFlat = 0f;
            var critRate = 0f;
            var critDamage = 0f;
            var accuracy = 0f;
            var resistance = 0f;

            foreach (var slot in instance.InscriptionSlots)
            {
                if (slot == null || string.IsNullOrWhiteSpace(slot.InscriptionBookId))
                {
                    continue;
                }

                AddInscriptionStat(slot.MainStat, slot.MainValue, ref hpPercent, ref atkPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
                AddInscriptionStat(slot.SubStat1, slot.SubValue1, ref hpPercent, ref atkPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
                AddInscriptionStat(slot.SubStat2, slot.SubValue2, ref hpPercent, ref atkPercent, ref spdFlat, ref critRate, ref critDamage, ref accuracy, ref resistance);
            }

            return new CharacterStats(
                RoundStat(stats.Hp * (1f + hpPercent)),
                RoundStat(stats.Atk * (1f + atkPercent)),
                stats.Spd + RoundStat(spdFlat),
                stats.CritRate + RoundStat(critRate * 100f),
                stats.CritDamage + RoundStat(critDamage * 100f),
                stats.Accuracy + RoundStat(accuracy * 100f),
                stats.Resistance + RoundStat(resistance * 100f));
        }

        private static void AddInscriptionStat(
            string stat,
            float value,
            ref float hpPercent,
            ref float atkPercent,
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
                    hpPercent += value;
                    break;
                case "AtkPercent":
                    atkPercent += value;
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
                    accuracy += value;
                    break;
                case "Resistance":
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

            return CalculateLevel99AttributePoints(baseStats, aptitudes);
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

            var minScore = CalculateTemplateExtremeLevel99AttributePoints(model.Profession, aptitudeRange, false);
            var maxScore = CalculateTemplateExtremeLevel99AttributePoints(model.Profession, aptitudeRange, true);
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

        public static float CalculateLevel99AttributePoints(CharacterStats baseStats, CharacterAptitudes aptitudes)
        {
            var stats = new CharacterStats(
                RoundStat(aptitudes.Hp),
                RoundStat(aptitudes.Atk),
                RoundStat(aptitudes.Spd),
                RoundStat(aptitudes.CritRate),
                RoundStat(aptitudes.CritDamage),
                RoundStat(aptitudes.Accuracy),
                RoundStat(aptitudes.Resistance));
            return CalculateRatingScore(stats, 99, null);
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
            var speedMultiplier = Math.Max(0.25f, stats.Spd / RatingSpeedBaseline);
            var basePower = hpValue * atkValue * speedMultiplier;
            var critMultiplier = 1f + Clamp01(stats.CritRate / 100f) * Math.Max(0f, stats.CritDamage / 100f - 1f);
            var effectMultiplier = 1f
                + Math.Max(0f, stats.Accuracy - RuntimeGameRules.DefaultAccuracyPercent) * 0.0015f
                + Math.Max(0f, stats.Resistance - RuntimeGameRules.DefaultResistancePercent) * 0.0015f;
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
                + (HpToAttributePointRatioLevel99 - HpToAttributePointRatioLevel1) * t;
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
                Math.Max(1, initRange.SpdMax),
                ResolvePercentStat(initRange.CritRateMax, RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(initRange.CritDamageMax, RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(initRange.AccuracyMax, RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(initRange.ResistanceMax, RuntimeGameRules.DefaultResistancePercent));
        }

        public static CharacterStats CalculateStatsAtLevel(CharacterStats baseStats, CharacterAptitudes maxStats, int level)
        {
            var t = CalculateLevelProgress(level);
            var growthT = CalculateLevelGrowthProgress(level);
            return new CharacterStats(
                RoundStat(GeometricLerp(baseStats.Hp, maxStats.Hp, growthT)),
                RoundStat(GeometricLerp(baseStats.Atk, maxStats.Atk, growthT)),
                RoundStat(baseStats.Spd),
                ResolvePercentStat(RoundStat(Lerp(baseStats.CritRate, maxStats.CritRate, t)), RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(RoundStat(Lerp(baseStats.CritDamage, maxStats.CritDamage, t)), RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(RoundStat(Lerp(baseStats.Accuracy, maxStats.Accuracy, t)), RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(RoundStat(Lerp(baseStats.Resistance, maxStats.Resistance, t)), RuntimeGameRules.DefaultResistancePercent));
        }

        public static CharacterStats CalculateStatsAtLevel(CharacterInstance instance)
        {
            if (instance == null)
            {
                return CharacterStats.Zero;
            }

            return CalculateStatsAtLevel(instance.BaseStats, instance.Aptitudes, instance.Level);
        }

        public static float CalculateTemplateExtremeLevel99AttributePoints(
            string profession,
            CharacterAptitudeRangeRecord aptitudeRange,
            bool maximum)
        {
            var maxStats = maximum
                ? new CharacterAptitudes(aptitudeRange.HpAptMax, aptitudeRange.AtkAptMax, aptitudeRange.SpdAptMax)
                : new CharacterAptitudes(aptitudeRange.HpAptMin, aptitudeRange.AtkAptMin, aptitudeRange.SpdAptMin);

            return CalculateAttributePoints(
                new CharacterStats(
                    RoundStat(maxStats.Hp),
                    RoundStat(maxStats.Atk),
                    RoundStat(maxStats.Spd)),
                99);
        }

        private static float Lerp(float from, float to, float t)
        {
            return from + (to - from) * t;
        }

        private static float GeometricLerp(float from, float to, float t)
        {
            if (from <= 0f || to <= 0f)
            {
                return Lerp(from, to, t);
            }

            return (float)(from * Math.Pow(to / from, t));
        }

        private static float CalculateLevelProgress(int level)
        {
            return Math.Max(0f, Math.Min(1f, (Math.Max(1f, level) - 1f) / 98f));
        }

        private static float CalculateLevelGrowthProgress(int level)
        {
            var clamped = Math.Max(1, Math.Min(99, level));
            var max = LevelGrowthMultipliers[98];
            if (max <= 1f)
            {
                return CalculateLevelProgress(level);
            }

            return Math.Max(0f, Math.Min(1f, (LevelGrowthMultipliers[clamped - 1] - 1f) / (max - 1f)));
        }

        private static float[] BuildLevelGrowthMultipliers()
        {
            var values = new float[99];
            var multiplier = 1f;
            values[0] = multiplier;
            for (var level = 2; level <= 99; level++)
            {
                var previousLevel = level - 1;
                var growthRate = previousLevel <= 60
                    ? 0.02f + (previousLevel - 1) * 0.0005f
                    : 0.05f;
                multiplier *= 1f + growthRate;
                values[level - 1] = multiplier;
            }

            return values;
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

            return skill.PowerLevel4 > 0f ? skill.PowerLevel4 : skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2 > 0f ? skill.PowerLevel2 : skill.Power;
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

            return skill.CooldownLevel4 > 0 ? skill.CooldownLevel4 : skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2 > 0 ? skill.CooldownLevel2 : skill.Cooldown;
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
