using System.Collections.Generic;

namespace SuperTower.Runtime.Battle
{
    public sealed partial class BattleSimulator
    {
        private static BattleActionLog CreateLog(
            int round,
            BattleUnit actor,
            string skillId,
            string actionType,
            BattleUnit target,
            int value)
        {
            return CreateLog(round, actor, skillId, actionType, new List<BattleUnit> { target }, value, new List<BattleTargetChangeLog>());
        }

        private static BattleActionLog CreateLog(
            int round,
            BattleUnit actor,
            string skillId,
            string actionType,
            List<BattleUnit> targets,
            int value,
            List<BattleTargetChangeLog> changes)
        {
            return CreateLog(round, actor, skillId, actionType, targets, value, changes, null);
        }

        private static BattleActionLog CreateLog(
            int round,
            BattleUnit actor,
            string skillId,
            string actionType,
            List<BattleUnit> targets,
            int value,
            List<BattleTargetChangeLog> changes,
            List<BattleUnit> assistActors)
        {
            var log = new BattleActionLog
            {
                Round = round,
                ActorId = GetUnitId(actor),
                SkillId = skillId,
                ActionType = actionType,
                Value = value,
            };

            foreach (var target in targets)
            {
                log.TargetIds.Add(GetUnitId(target));
            }

            if (assistActors != null)
            {
                foreach (var assistActor in assistActors)
                {
                    var assistActorId = GetUnitId(assistActor);
                    if (!string.IsNullOrWhiteSpace(assistActorId) && assistActorId != log.ActorId && !log.AssistActorIds.Contains(assistActorId))
                    {
                        log.AssistActorIds.Add(assistActorId);
                    }
                }
            }

            if (changes != null)
            {
                log.TargetChanges.AddRange(changes);
            }

            return log;
        }

        private static void CaptureInitialUnits(BattleResult result, List<BattleUnit> units)
        {
            foreach (var unit in units)
            {
                result.InitialUnits.Add(new BattleUnitStateLog
                {
                    UnitId = GetUnitId(unit),
                    Side = unit.Side,
                    EnemyType = unit.Character.EnemyType,
                    Row = unit.Character.Row,
                    Column = unit.Character.Column,
                    MaxHp = unit.BaseFinalStats.Hp,
                    CurrentHp = unit.CurrentHp,
                    Atk = unit.BaseFinalStats.Atk,
                    Def = unit.BaseFinalStats.Def,
                    Spd = unit.BaseFinalStats.Spd,
                    ActionGaugeRatio = Clamp01(unit.ActionGauge / ActionGaugeThreshold),
                    Buffs = CaptureBuffStates(unit),
                });
            }
        }

        private static void CaptureFinalUnits(BattleResult result, List<BattleUnit> units)
        {
            foreach (var unit in units)
            {
                result.FinalUnits.Add(new BattleUnitStateLog
                {
                    UnitId = GetUnitId(unit),
                    Side = unit.Side,
                    EnemyType = unit.Character.EnemyType,
                    Row = unit.Character.Row,
                    Column = unit.Character.Column,
                    MaxHp = unit.BaseFinalStats.Hp,
                    CurrentHp = unit.CurrentHp,
                    Atk = unit.BaseFinalStats.Atk,
                    Def = unit.BaseFinalStats.Def,
                    Spd = unit.BaseFinalStats.Spd,
                    ActionGaugeRatio = Clamp01(unit.ActionGauge / ActionGaugeThreshold),
                    Buffs = CaptureBuffStates(unit),
                });

                if (unit.Side == BattleSide.Player)
                {
                    CaptureFinalCooldowns(result, unit);
                }
            }
        }

        private static List<BattleBuffState> CaptureBuffStates(BattleUnit unit)
        {
            var result = new List<BattleBuffState>();
            if (unit == null || unit.Buffs == null)
            {
                return result;
            }

            foreach (var buff in unit.Buffs)
            {
                if (buff == null || buff.RemainingRounds <= 0)
                {
                    continue;
                }

                result.Add(new BattleBuffState
                {
                    SourceSkillId = buff.SourceSkillId,
                    EffectId = buff.EffectId,
                    EffectKind = buff.EffectKind,
                    EffectType = buff.EffectType,
                    Stat = buff.Stat,
                    Value = buff.Value,
                    RemainingRounds = buff.RemainingRounds,
                    StackCount = buff.StackCount,
                });
            }

            return result;
        }

        private static void CaptureFinalCooldowns(BattleResult result, BattleUnit unit)
        {
            foreach (var pair in unit.Cooldowns)
            {
                if (pair.Value <= 0)
                {
                    continue;
                }

                result.FinalSkillCooldowns.Add(new BattleSkillCooldownLog
                {
                    UnitId = GetUnitId(unit),
                    SkillId = pair.Key,
                    RemainingRounds = pair.Value,
                });
            }
        }
    }
}
