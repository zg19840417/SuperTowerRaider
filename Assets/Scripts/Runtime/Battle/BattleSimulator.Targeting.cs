using System;
using System.Collections.Generic;
using SuperTower.Runtime;

namespace SuperTower.Runtime.Battle
{
    public sealed partial class BattleSimulator
    {
        private List<BattleUnit> SelectTargets(BattleUnit actor, List<BattleUnit> units, string targetType)
        {
            if (targetType == "AllEnemy" || targetType == "AllAlly")
            {
                return AliveUnits(units);
            }

            if (targetType == "Self")
            {
                return new List<BattleUnit> { actor };
            }

            if (targetType == "SameRowEnemy")
            {
                var first = PickDefaultEnemyTarget(actor, units);
                return AliveUnits(units).FindAll(unit => unit.Character.Row == first.Character.Row);
            }

            if (targetType == "FrontRowEnemy")
            {
                return PickFrontRow(units);
            }

            if (targetType == "FrontRowAlly")
            {
                return PickFrontRow(units);
            }

            if (targetType == "LowestHpAlly2")
            {
                return PickLowestHpUnits(units, 2);
            }

            if (targetType == "LowestHpAlly3")
            {
                return PickLowestHpUnits(units, 3);
            }

            if (targetType == "LowestGaugeAlly")
            {
                return PickLowestGaugeUnits(units, 1);
            }

            if (targetType == "LowestGaugeAlly2")
            {
                return PickLowestGaugeUnits(units, 2);
            }

            if (targetType == "HighestGaugeEnemy")
            {
                return PickHighestGaugeUnits(units, 1);
            }

            if (targetType == "HighestGaugeEnemy2")
            {
                return PickHighestGaugeUnits(units, 2);
            }

            if (targetType == "AttackMaxEnemy")
            {
                return new List<BattleUnit> { PickMaxStatUnit(units, "Atk") };
            }

            if (targetType == "SpeedMaxEnemy")
            {
                return new List<BattleUnit> { PickMaxStatUnit(units, "Spd") };
            }

            if (targetType == "AttackMaxAlly")
            {
                return new List<BattleUnit> { PickMaxStatUnit(units, "Atk") };
            }

            if (targetType == "SpeedMaxAlly")
            {
                return new List<BattleUnit> { PickMaxStatUnit(units, "Spd") };
            }

            if (targetType == "RandomEnemy")
            {
                return new List<BattleUnit> { PickSingleTarget(units) };
            }

            if (targetType == "SingleAlly")
            {
                return new List<BattleUnit> { PickLowestHpRatio(units) };
            }

            return new List<BattleUnit> { PickDefaultEnemyTarget(actor, units) };
        }

        private static List<BattleUnit> AliveUnits(List<BattleUnit> units)
        {
            return units.FindAll(unit => unit.IsAlive);
        }

        private static bool HasAlive(List<BattleUnit> units)
        {
            return units.Exists(unit => unit.IsAlive);
        }

        private BattleUnit PickSingleTarget(List<BattleUnit> units)
        {
            var alive = AliveUnits(units);
            return alive[random.Next(alive.Count)];
        }

        private BattleUnit PickDefaultEnemyTarget(BattleUnit actor, List<BattleUnit> units)
        {
            var guardTargets = AliveUnits(units).FindAll(unit => HasBuff(unit, "Guard"));
            var candidates = guardTargets.Count > 0 ? guardTargets : PickReachableFrontTargets(units);
            if (candidates.Count == 0)
            {
                candidates = AliveUnits(units);
            }

            if (guardTargets.Count == 0)
            {
                var taunted = candidates.FindAll(HasTauntStatus);
                if (taunted.Count > 0)
                {
                    candidates = taunted;
                }
                else
                {
                    var tanks = random.NextDouble() < DefaultTargetTankPriorityChance ? candidates.FindAll(IsTankTarget) : new List<BattleUnit>();
                    if (tanks.Count > 0)
                    {
                        candidates = tanks;
                    }
                }
            }

            var actorElement = ResolveElement(actor);
            var advantaged = candidates.FindAll(unit => IsElementAdvantage(actorElement, ResolveElement(unit)));
            if (advantaged.Count > 0)
            {
                candidates = advantaged;
            }

            var lowestHp = FindLowestAbsoluteHp(candidates);
            if (lowestHp.Count > 0)
            {
                candidates = lowestHp;
            }

            var neutral = candidates.FindAll(unit => IsElementNeutral(actorElement, ResolveElement(unit)));
            if (neutral.Count > 0)
            {
                candidates = neutral;
            }

            return candidates[random.Next(candidates.Count)];
        }

        private static List<BattleUnit> PickReachableFrontTargets(List<BattleUnit> units)
        {
            var alive = AliveUnits(units);
            var result = new List<BattleUnit>();
            foreach (var unit in alive)
            {
                if (unit.Character.Row == RuntimeGameRules.RowFront)
                {
                    result.Add(unit);
                    continue;
                }

                if (unit.Character.Row == RuntimeGameRules.RowBack && !HasAliveFrontInColumn(alive, unit.Character.Column))
                {
                    result.Add(unit);
                }
            }

            return result;
        }

        private static bool HasAliveFrontInColumn(List<BattleUnit> units, int column)
        {
            foreach (var unit in units)
            {
                if (unit.IsAlive && unit.Character.Row == RuntimeGameRules.RowFront && unit.Character.Column == column)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsTankTarget(BattleUnit unit)
        {
            if (RuntimeGameRules.HasDefenseProfessionEffect(ResolveProfession(unit)))
            {
                return true;
            }

            return store.CharacterModelById.TryGetValue(unit.Character.ModelId, out var model) && model.RoleType == "Tank";
        }

        private static bool HasTauntStatus(BattleUnit unit)
        {
            return HasControlDebuff(unit, "SkillBlock");
        }

        private static List<BattleUnit> FindLowestAbsoluteHp(List<BattleUnit> units)
        {
            var result = new List<BattleUnit>();
            var lowest = int.MaxValue;
            foreach (var unit in units)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                if (unit.CurrentHp < lowest)
                {
                    result.Clear();
                    lowest = unit.CurrentHp;
                }

                if (unit.CurrentHp == lowest)
                {
                    result.Add(unit);
                }
            }

            return result;
        }

        private static bool IsElementNeutral(string attackerElement, string targetElement)
        {
            return !IsElementAdvantage(attackerElement, targetElement)
                && !IsElementAdvantage(targetElement, attackerElement);
        }

        private static BattleUnit FindAliveUnit(List<BattleUnit> units, string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                return null;
            }

            foreach (var unit in units)
            {
                if (unit.IsAlive && GetUnitId(unit) == unitId)
                {
                    return unit;
                }
            }

            return null;
        }

        private static BattleUnit PickLowestHpRatio(List<BattleUnit> units)
        {
            BattleUnit best = null;
            var bestRatio = float.MaxValue;
            foreach (var unit in units)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                var ratio = unit.CurrentHp / (float)Math.Max(1, unit.BaseFinalStats.Hp);
                if (ratio < bestRatio)
                {
                    best = unit;
                    bestRatio = ratio;
                }
            }

            return best;
        }

        private List<BattleUnit> PickLowestHpUnits(List<BattleUnit> units, int count)
        {
            var alive = AliveUnits(units);
            alive.Sort((left, right) => left.CurrentHp.CompareTo(right.CurrentHp));
            if (alive.Count > count)
            {
                alive.RemoveRange(count, alive.Count - count);
            }

            return alive;
        }

        private static List<BattleUnit> PickLowestGaugeUnits(List<BattleUnit> units, int count)
        {
            var alive = AliveUnits(units);
            alive.Sort((left, right) => left.ActionGauge.CompareTo(right.ActionGauge));
            if (alive.Count > count)
            {
                alive.RemoveRange(count, alive.Count - count);
            }

            return alive;
        }

        private static List<BattleUnit> PickHighestGaugeUnits(List<BattleUnit> units, int count)
        {
            var alive = AliveUnits(units);
            alive.Sort((left, right) => right.ActionGauge.CompareTo(left.ActionGauge));
            if (alive.Count > count)
            {
                alive.RemoveRange(count, alive.Count - count);
            }

            return alive;
        }

        private BattleUnit PickMaxStatUnit(List<BattleUnit> units, string stat)
        {
            BattleUnit best = null;
            var bestValue = int.MinValue;
            foreach (var unit in AliveUnits(units))
            {
                var stats = GetCurrentStats(unit);
                var value = stat == "Spd" ? stats.Spd : stats.Atk;
                if (value > bestValue)
                {
                    best = unit;
                    bestValue = value;
                }
            }

            return best ?? PickSingleTarget(units);
        }

        private static List<BattleUnit> PickFrontRow(List<BattleUnit> units)
        {
            foreach (var row in new[] { RuntimeGameRules.RowFront, RuntimeGameRules.RowBack })
            {
                var rowUnits = AliveUnits(units).FindAll(unit => unit.Character.Row == row);
                if (rowUnits.Count > 0)
                {
                    return rowUnits;
                }
            }

            return AliveUnits(units);
        }
    }
}
