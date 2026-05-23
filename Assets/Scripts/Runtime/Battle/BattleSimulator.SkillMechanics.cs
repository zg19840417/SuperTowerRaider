using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.Battle
{
    public sealed partial class BattleSimulator
    {
        private static SkillRecord BuildLeveledSkill(BattleUnit unit, SkillRecord skill)
        {
            var level = CharacterSkillService.GetEffectiveSkillLevel(unit.Character, skill.Id);
            var power = ResolveSkillPower(skill, level);
            var cooldown = ResolveSkillCooldown(skill, level);
            return CloneLeveledSkill(skill, power, skill.FlatValue, skill.Duration, cooldown, level);
        }

        private static SkillRecord CloneLeveledSkill(SkillRecord skill, float power, int flatValue, int duration, int cooldown, int level)
        {
            return new SkillRecord
            {
                Id = skill.Id,
                NameTextId = skill.NameTextId,
                DescTextId = skill.DescTextId,
                SkillTier = skill.SkillTier,
                SkillCategory = skill.SkillCategory,
                SkillType = skill.SkillType,
                TargetType = skill.TargetType,
                Power = power,
                FlatValue = flatValue,
                Cooldown = cooldown,
                Duration = duration,
                BuffStat = skill.BuffStat,
                ReleaseChance = skill.ReleaseChance,
                EffectIds = skill.EffectIds,
                IconId = skill.IconId,
                EffectId = skill.EffectId,
                Enabled = skill.Enabled,
                Tags = skill.Tags,
                ExclusiveGroup = skill.ExclusiveGroup,
                AcquireType = skill.AcquireType,
                PowerSource = RequireSkillPowerSource(skill),
                PowerLevel1 = skill.PowerLevel1,
                PowerLevel2 = skill.PowerLevel2,
                PowerLevel3 = skill.PowerLevel3,
                CooldownLevel1 = skill.CooldownLevel1,
                CooldownLevel2 = skill.CooldownLevel2,
                CooldownLevel3 = skill.CooldownLevel3,
                Mechanics = skill.Mechanics,
                MechanicParams = AppendRuntimeSkillLevel(skill.MechanicParams, level),
            };
        }

        private static string AppendRuntimeSkillLevel(string mechanicParams, int level)
        {
            var value = string.IsNullOrWhiteSpace(mechanicParams) ? string.Empty : mechanicParams.Trim();
            var suffix = "runtime_skill_level=" + Math.Max(0, level);
            return string.IsNullOrWhiteSpace(value) ? suffix : value + ";" + suffix;
        }

        private static float GetRuntimeSkillLevel(SkillRecord skill)
        {
            return GetMechanicParam(skill, "runtime_skill_level", SkillSlotIndexFromId(skill == null ? string.Empty : skill.Id) == 3 ? 2 : 3);
        }

        private static string RequireSkillPowerSource(SkillRecord skill)
        {
            if (string.IsNullOrWhiteSpace(skill.PowerSource))
            {
                throw new InvalidOperationException("Missing skill power source: " + skill.Id);
            }

            return skill.PowerSource;
        }

        private static float ResolveSkillPower(SkillRecord skill, int level)
        {
            if (level <= 1)
            {
                return skill.PowerLevel1;
            }

            if (level == 2)
            {
                return skill.PowerLevel2;
            }

            if (level == 3)
            {
                return skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2;
            }

            return skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2;
        }

        private static int ResolveSkillCooldown(SkillRecord skill, int level)
        {
            if (skill.SkillCategory != "Active")
            {
                return skill.Cooldown;
            }

            if (level <= 1)
            {
                return skill.CooldownLevel1;
            }

            if (level == 2)
            {
                return skill.CooldownLevel2;
            }

            if (level == 3)
            {
                return skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2;
            }

            return skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2;
        }

        private static int SkillSlotIndexFromId(string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return 0;
            }

            var match = System.Text.RegularExpressions.Regex.Match(skillId, @"_(\d+)$");
            return match.Success && int.TryParse(match.Groups[1].Value, out var slot) ? slot : 0;
        }

        private static float LerpSkillValue(float from, float to, float ratio)
        {
            return from + (to - from) * Math.Max(0f, Math.Min(1f, ratio));
        }

        private static bool HasMechanic(SkillRecord skill, string mechanic)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Mechanics))
            {
                return false;
            }

            foreach (var item in skill.Mechanics.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(item.Trim(), mechanic, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetMechanicHitCount(SkillRecord skill)
        {
            if (!HasMechanic(skill, "MultiHitIndependent"))
            {
                return 1;
            }

            return Math.Max(1, Round(GetMechanicParam(skill, "hits", 1f)));
        }

        private SkillRecord ResolveHitSkillRuntimeMechanics(SkillRecord skill)
        {
            return skill;
        }

        private int RollCriticalRateExtraHitCount(SkillRecord skill, CharacterStats actorStats)
        {
            if (!HasMechanic(skill, "CriticalRateExtraHit"))
            {
                return 1;
            }

            var baseHits = Math.Max(1, Round(GetMechanicParam(skill, "hits", 2f)));
            var extraHits = Math.Max(0, Round(GetMechanicParam(skill, "extra_hits", 1f)));
            var chance = Math.Max(0f, Math.Min(1f, actorStats.CritRate / 100f));
            return random.NextDouble() < chance ? baseHits + extraHits : baseHits;
        }

        private static float GetMechanicParam(SkillRecord skill, string key, float defaultValue)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.MechanicParams))
            {
                return defaultValue;
            }

            foreach (var item in skill.MechanicParams.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = item.Split(new[] { '=' }, 2);
                if (parts.Length == 2
                    && string.Equals(parts[0].Trim(), key, StringComparison.Ordinal)
                    && float.TryParse(parts[1].Trim(), out var value))
                {
                    return value;
                }
            }

            return defaultValue;
        }

        private static float GetLeveledMechanicParam(SkillRecord skill, string key, float defaultValue)
        {
            var level = Math.Max(1, Round(GetRuntimeSkillLevel(skill)));
            var result = defaultValue;
            for (var i = 1; i <= level; i++)
            {
                result = GetMechanicParam(skill, key + "_level" + i, result);
            }

            return result;
        }

        private static string GetMechanicParamText(SkillRecord skill, string key, string defaultValue = "")
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.MechanicParams))
            {
                return defaultValue;
            }

            foreach (var item in skill.MechanicParams.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = item.Split(new[] { '=' }, 2);
                if (parts.Length == 2
                    && string.Equals(parts[0].Trim(), key, StringComparison.Ordinal))
                {
                    return parts[1].Trim();
                }
            }

            return defaultValue;
        }
    }
}
