using System;
using SuperTower.Runtime;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.Battle
{
    public sealed partial class BattleSimulator
    {
        private float GetElementDamageMultiplier(BattleUnit attacker, BattleUnit target)
        {
            var attackerElement = ResolveElement(attacker);
            var targetElement = ResolveElement(target);
            var attackerMastery = FindPassiveSkill(attacker, "PassiveElementMastery");
            var targetMastery = FindPassiveSkill(target, "PassiveElementMastery");
            var targetFlying = FindPassiveSkill(target, "PassiveFlying");
            if (IsElementAdvantage(attackerElement, targetElement))
            {
                var extra = attackerMastery == null || targetFlying != null ? 0f : attackerMastery.Power;
                var gearBonus = Math.Max(0f, attacker == null ? 0f : attacker.BaseFinalStats.ElementAdvantage / 100f);
                return 1f + ElementAdvantageBaseRatio * (1f + gearBonus) + extra;
            }

            if (IsElementAdvantage(targetElement, attackerElement))
            {
                var gearBonus = Math.Max(0f, target == null ? 0f : target.BaseFinalStats.ElementAdvantage / 100f);
                var masteryReduction = targetMastery == null ? 0f : Math.Max(0f, targetMastery.Power);
                return Math.Max(0.05f, 1f - ElementAdvantageBaseRatio * (1f + gearBonus) - masteryReduction);
            }

            return 1f;
        }

        private static bool IsElementAdvantage(string attackerElement, string targetElement)
        {
            attackerElement = NormalizeElement(attackerElement);
            targetElement = NormalizeElement(targetElement);
            if (attackerElement == RuntimeGameRules.ElementWater && targetElement == RuntimeGameRules.ElementFire)
            {
                return true;
            }

            if (attackerElement == RuntimeGameRules.ElementFire && targetElement == RuntimeGameRules.ElementWind)
            {
                return true;
            }

            if (attackerElement == RuntimeGameRules.ElementWind && targetElement == RuntimeGameRules.ElementWater)
            {
                return true;
            }

            if (attackerElement == RuntimeGameRules.ElementLight && targetElement == RuntimeGameRules.ElementDark)
            {
                return true;
            }

            if (attackerElement == RuntimeGameRules.ElementDark && targetElement == RuntimeGameRules.ElementLight)
            {
                return true;
            }

            return false;
        }

        private string ResolveElement(BattleUnit unit)
        {
            if (!string.IsNullOrWhiteSpace(unit.Character.Element))
            {
                return NormalizeElement(unit.Character.Element);
            }

            if (!store.CharacterModelById.TryGetValue(unit.Character.ModelId, out var model))
            {
                throw new InvalidOperationException("Missing character model: " + unit.Character.ModelId);
            }

            if (string.IsNullOrWhiteSpace(model.Element))
            {
                throw new InvalidOperationException("Missing character element: " + unit.Character.ModelId);
            }

            return NormalizeElement(model.Element);
        }

        private static string NormalizeElement(string element)
        {
            foreach (var known in RuntimeGameRules.Elements)
            {
                if (element == known)
                {
                    return element;
                }
            }

            throw new InvalidOperationException("Invalid element: " + element);
        }

        private string ResolveProfession(BattleUnit unit)
        {
            if (!string.IsNullOrWhiteSpace(unit.Character.Profession))
            {
                return unit.Character.Profession;
            }

            if (!store.CharacterModelById.TryGetValue(unit.Character.ModelId, out var model))
            {
                throw new InvalidOperationException("Missing character model: " + unit.Character.ModelId);
            }

            if (string.IsNullOrWhiteSpace(model.Profession))
            {
                throw new InvalidOperationException("Missing character profession: " + unit.Character.ModelId);
            }

            return model.Profession;
        }

        private static float CalculateBaseDirectDamage(CharacterStats actorStats, CharacterStats targetStats, float power, int flatValue, SkillRecord skill)
        {
            var attackPoints = ResolveAttackPoints(actorStats, targetStats, skill);
            return Math.Max(1f, attackPoints * Math.Max(0f, power) + flatValue);
        }

        private static float ResolveAttackPoints(CharacterStats actorStats, CharacterStats targetStats, SkillRecord skill)
        {
            if (skill != null)
            {
                switch (skill.PowerSource)
                {
                    case "SelfHp":
                    case "Hp":
                        return Math.Max(1f, actorStats.Hp / 30f);
                    case "TargetHp":
                        return Math.Max(1f, targetStats.Hp / 30f);
                }
            }

            return Math.Max(1f, actorStats.Atk);
        }

        private SkillRecord RollCriticalSkill(BattleUnit actor, BattleUnit target, CharacterStats actorStats, CharacterStats targetStats)
        {
            foreach (var skill in GetSkills(actor))
            {
                if (skill.SkillCategory != "Passive" || skill.SkillType != "PassiveCrit")
                {
                    continue;
                }

                var chance = Math.Max(0f, skill.Power);
                if (skill.SkillTier == "Advanced")
                {
                    chance += GetPercentGapBonus(actorStats.Spd, targetStats.Spd, 0.10f);
                }

                if (random.NextDouble() < chance)
                {
                    return skill;
                }
            }

            return null;
        }

        private bool RollCritical(BattleUnit actor, CharacterStats actorStats)
        {
            var critRate = Math.Max(0, actorStats.CritRate + Round(GetPassivePowerSum(actor, "PassiveCritRate") * 100f));
            var ardella = FindPassiveSkill(actor, "PassiveSwArdella");
            if (ardella != null)
            {
                critRate += Round(Math.Max(0f, ardella.Power) * 100f);
            }
            critRate -= Round(GetOpponentTeamPassivePower(actor, "PassiveSwLightUnicornDazzle") * 100f);
            critRate = Math.Max(0, critRate);
            return random.NextDouble() < critRate / 100f;
        }

        private static float GetCriticalDamageMultiplier(CharacterStats actorStats)
        {
            return RuntimeGameRules.DefaultCritDamagePercent / 100f;
        }

        private float GetCriticalDamageMultiplier(BattleUnit actor, CharacterStats actorStats)
        {
            var mastery = Math.Max(0f, Math.Min(RuntimeGameRules.MaxMasteryPercent, actorStats.CritDamage));
            var multiplier = RuntimeGameRules.DefaultCritDamagePercent / 100f;
            if (actor != null && RuntimeGameRules.HasAttackProfessionEffect(ResolveProfession(actor)))
            {
                multiplier += mastery * RuntimeGameRules.AttackMasteryCritDamagePerPercent;
            }

            return Math.Max(1f, multiplier);
        }

        private float GetCriticalDamageBonusMultiplier(BattleUnit actor)
        {
            var bonus = Math.Max(0f, GetPassivePowerSum(actor, "PassiveCritDamageBonus"));
            var ardella = FindPassiveSkill(actor, "PassiveSwArdella");
            if (ardella != null)
            {
                var stats = GetCurrentStats(actor);
                var missingRatio = 1f - Math.Max(0f, Math.Min(1f, (float)actor.CurrentHp / Math.Max(1, stats.Hp)));
                bonus += missingRatio;
            }
            return 1f + bonus;
        }
    }
}
