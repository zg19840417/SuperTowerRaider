using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.Battle
{
    public sealed class BattleSimulator
    {
        private const double DefaultTargetTankPriorityChance = 0.65;
        private const double ProfessionSpecialTriggerChance = 0.15;
        private const float ActionGaugeThreshold = 1000f;
        private const float BasicAttackPower = 1f / 3f;
        private const float ComboHitPowerMultiplier = 0.7f;
        private const float ElementAdvantageBaseRatio = 0.20f;
        private readonly GameDataStore store;
        private readonly CharacterAttributeCalculator attributeCalculator;
        private Random random;
        private BattleOptions currentOptions;
        private List<BattleUnit> currentPlayerUnits;
        private List<BattleUnit> currentEnemyUnits;
        private bool resolvingCounterAttack;

        public BattleSimulator(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            attributeCalculator = new CharacterAttributeCalculator(store);
        }

        public BattleResult Simulate(
            IReadOnlyList<CharacterInstance> players,
            IReadOnlyList<CharacterInstance> enemies,
            BattleOptions options)
        {
            if (players == null)
            {
                throw new ArgumentNullException(nameof(players));
            }

            if (enemies == null)
            {
                throw new ArgumentNullException(nameof(enemies));
            }

            options = options ?? new BattleOptions();
            currentOptions = options;
            random = options.RandomSeed == 0 ? new Random() : new Random(options.RandomSeed);
            resolvingCounterAttack = false;

            var playerUnits = CreateUnits(
                players,
                BattleSide.Player,
                options.InitialPlayerHpByCharacterId,
                options.InitialPlayerBuffsByCharacterId);
            var enemyUnits = CreateUnits(enemies, BattleSide.Enemy, null);
            ApplyTeamInscriptionResonanceBonuses(playerUnits);
            ApplyTeamInscriptionResonanceBonuses(enemyUnits);
            ApplyBattleStartPassiveSkills(playerUnits);
            ApplyBattleStartPassiveSkills(enemyUnits);
            ApplyBattleStartInscriptionResonance(playerUnits);
            ApplyBattleStartInscriptionResonance(enemyUnits);
            currentPlayerUnits = playerUnits;
            currentEnemyUnits = enemyUnits;
            var result = new BattleResult();
            CaptureInitialUnits(result, playerUnits);
            CaptureInitialUnits(result, enemyUnits);

            var roundLimit = Math.Max(1, options.RoundLimit);
            var allUnits = new List<BattleUnit>();
            allUnits.AddRange(playerUnits);
            allUnits.AddRange(enemyUnits);
            var actedThisRound = new HashSet<string>(StringComparer.Ordinal);
            var completedRounds = 0;
            var actionCount = 0;
            var maxActions = roundLimit * Math.Max(1, allUnits.Count) * 50;

            while (completedRounds < roundLimit && actionCount < maxActions)
            {
                if (!HasAlive(enemyUnits))
                {
                    result.Status = BattleResultStatus.PlayerWin;
                    CaptureFinalUnits(result, playerUnits);
                    CaptureFinalUnits(result, enemyUnits);
                    return result;
                }

                if (!HasAlive(playerUnits))
                {
                    result.Status = BattleResultStatus.EnemyWin;
                    CaptureFinalUnits(result, playerUnits);
                    CaptureFinalUnits(result, enemyUnits);
                    return result;
                }

                var round = completedRounds + 1;
                result.Rounds = round;
                var actor = PickNextTimelineActor(allUnits);
                if (actor == null)
                {
                    break;
                }

                actionCount++;
                actor.ActionGauge = Math.Max(0f, actor.ActionGauge - ActionGaugeThreshold);
                TickGhostRevivesForAction(round, allUnits, result.Logs);
                var upkeepLogs = ApplyActionStartEffects(round, actor);
                if (upkeepLogs.Count > 0)
                {
                    result.Logs.AddRange(upkeepLogs);
                }

                if (actor.IsAlive)
                {
                    TryTriggerBossPhaseEffects(round, actor, result.Logs);

                    var allies = actor.Side == BattleSide.Player ? playerUnits : enemyUnits;
                    var opponents = actor.Side == BattleSide.Player ? enemyUnits : playerUnits;
                    TryAddDarkMagePainLog(round, actor, opponents, result.Logs);
                    TryAddActionStartPassiveHealLog(round, actor, allies, result.Logs);
                    TryAddLightMermaidMistsHealLog(round, actor, allies, result.Logs);
                    if (HasAlive(opponents))
                    {
                        var chaseTriggeredThisAction = false;
                        var hwaChaseTriggeredThisAction = false;
                        AppendActionLogs(result.Logs, Act(round, actor, allies, opponents, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction), allUnits);
                    }
                }

                TryTriggerInscriptionViolent(actor);

                actedThisRound.Add(GetUnitId(actor));

                if (IsTimelineRoundComplete(allUnits, actedThisRound))
                {
                    completedRounds++;
                    result.Rounds = completedRounds;
                    TickRound(completedRounds, allUnits, result.Logs);
                    actedThisRound.Clear();
                }
            }

            result.Status = BattleResultStatus.RoundLimitReached;
            CaptureFinalUnits(result, playerUnits);
            CaptureFinalUnits(result, enemyUnits);
            return result;
        }

        private void AppendActionLogs(List<BattleActionLog> destination, List<BattleActionLog> logs, List<BattleUnit> units)
        {
            if (logs == null || logs.Count == 0)
            {
                return;
            }

            foreach (var log in logs)
            {
                CaptureActionGaugeStates(log, units);
                destination.Add(log);
            }
        }

        private void CaptureActionGaugeStates(BattleActionLog log, List<BattleUnit> units)
        {
            if (log == null || units == null)
            {
                return;
            }

            log.GaugeStates.Clear();
            foreach (var unit in units)
            {
                log.GaugeStates.Add(new BattleActionGaugeLog
                {
                    UnitId = GetUnitId(unit),
                    Ratio = Clamp01(unit.ActionGauge / ActionGaugeThreshold),
                });
            }
        }

        private List<BattleUnit> CreateUnits(
            IReadOnlyList<CharacterInstance> characters,
            BattleSide side,
            Dictionary<string, int> initialHpByCharacterId,
            Dictionary<string, List<BattleBuffState>> initialBuffsByCharacterId = null)
        {
            var result = new List<BattleUnit>(characters.Count);
            foreach (var character in characters)
            {
                var baseLevelStats = CharacterAttributeCalculator.CalculateStatsAtLevel(character);
                var stats = attributeCalculator.CalculateFinalStats(character, CharacterStats.Zero);
                var currentHp = stats.Hp;
                if (side == BattleSide.Player
                    && initialHpByCharacterId != null
                    && initialHpByCharacterId.TryGetValue(character.InstanceId, out var savedHp))
                {
                    currentHp = Math.Max(0, Math.Min(stats.Hp, savedHp));
                }

                var unit = new BattleUnit
                {
                    UnitId = CreateBattleUnitId(side, character.InstanceId),
                    Character = character,
                    Side = side,
                    BaseFinalStats = stats,
                    BaseLevelStats = baseLevelStats,
                    CurrentHp = currentHp,
                };
                AddInscriptionResonanceBonuses(unit, character);
                if (side == BattleSide.Player
                    && initialBuffsByCharacterId != null
                    && initialBuffsByCharacterId.TryGetValue(character.InstanceId, out var savedBuffs))
                {
                    LoadInitialBuffs(unit, savedBuffs);
                }

                result.Add(unit);
                LoadCharacterCooldowns(unit);
            }

            return result;
        }

        private void AddInscriptionResonanceBonuses(BattleUnit unit, CharacterInstance character)
        {
            if (unit == null || character == null)
            {
                return;
            }

            foreach (var bonus in attributeCalculator.GetActiveInscriptionResonanceBonuses(character))
            {
                if (bonus == null || string.IsNullOrWhiteSpace(bonus.Effect))
                {
                    continue;
                }

                unit.InscriptionResonanceBonuses.TryGetValue(bonus.Effect, out var value);
                unit.InscriptionResonanceBonuses[bonus.Effect] = value + bonus.Value;
            }
        }

        private static void ApplyTeamInscriptionResonanceBonuses(List<BattleUnit> units)
        {
            if (units == null)
            {
                return;
            }

            var teamBonuses = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var unit in units)
            {
                if (unit == null || unit.InscriptionResonanceBonuses == null)
                {
                    continue;
                }

                AddTeamBonus(unit, teamBonuses, "TeamAtkPercent", "AtkPercent");
                AddTeamBonus(unit, teamBonuses, "TeamHpPercent", "HpPercent");
                AddTeamBonus(unit, teamBonuses, "TeamAccuracy", "Accuracy");
                AddTeamBonus(unit, teamBonuses, "TeamResistance", "Resistance");
            }

            foreach (var unit in units)
            {
                if (unit == null || unit.InscriptionResonanceBonuses == null)
                {
                    continue;
                }

                foreach (var bonus in teamBonuses)
                {
                    unit.InscriptionResonanceBonuses.TryGetValue(bonus.Key, out var value);
                    unit.InscriptionResonanceBonuses[bonus.Key] = value + bonus.Value;
                }
            }
        }

        private static void AddTeamBonus(BattleUnit unit, Dictionary<string, float> teamBonuses, string teamEffect, string personalEffect)
        {
            if (unit.InscriptionResonanceBonuses.TryGetValue(teamEffect, out var value) && Math.Abs(value) > 0.0001f)
            {
                teamBonuses.TryGetValue(personalEffect, out var current);
                teamBonuses[personalEffect] = current + value;
            }
        }

        private static void LoadInitialBuffs(BattleUnit unit, List<BattleBuffState> savedBuffs)
        {
            if (unit == null || savedBuffs == null)
            {
                return;
            }

            foreach (var buff in savedBuffs)
            {
                if (buff == null || buff.RemainingRounds <= 0)
                {
                    continue;
                }

                unit.Buffs.Add(new BattleBuff
                {
                    SourceSkillId = buff.SourceSkillId,
                    EffectId = buff.EffectId,
                    EffectKind = buff.EffectKind,
                    EffectType = buff.EffectType,
                    Stat = buff.Stat,
                    Value = buff.Value,
                    RemainingRounds = buff.RemainingRounds,
                    StackCount = Math.Max(1, buff.StackCount),
                });
            }
        }

        private void ApplyBattleStartPassiveSkills(List<BattleUnit> units)
        {
            if (units == null)
            {
                return;
            }

            foreach (var unit in units)
            {
                if (unit == null || !unit.IsAlive)
                {
                    continue;
                }

                foreach (var skill in GetSkills(unit))
                {
                    if (skill.SkillCategory != "Passive")
                    {
                        continue;
                    }

                    if (skill.SkillType == "PassiveOpeningShield")
                    {
                        RemoveBattleStartPassive(unit, skill.Id);
                        var shield = Math.Max(1, Round(GetCurrentStats(unit).Hp * Math.Max(0f, skill.Power)));
                        unit.Buffs.Add(new BattleBuff
                        {
                            SourceSkillId = skill.Id,
                            EffectId = "effect_inscription_book_shield",
                            EffectKind = "Buff",
                            EffectType = "ShieldHp",
                            Value = shield,
                            RemainingRounds = Math.Max(1, currentOptions.RoundLimit),
                            StackCount = 1,
                        });
                    }
                    else if (skill.SkillType == "PassiveOpeningBuff")
                    {
                        var effectId = skill.EffectId;
                        if (!store.SkillEffectById.TryGetValue(effectId, out var effect))
                        {
                            continue;
                        }

                        RemoveBattleStartPassive(unit, skill.Id);
                        unit.Buffs.Add(new BattleBuff
                        {
                            SourceSkillId = skill.Id,
                            EffectId = effect.Id,
                            EffectKind = effect.EffectKind,
                            EffectType = effect.EffectType,
                            Value = effect.Value,
                            RemainingRounds = Math.Max(1, skill.Duration),
                            StackCount = 1,
                        });
                    }
                }
            }
        }

        private static void RemoveBattleStartPassive(BattleUnit unit, string skillId)
        {
            if (unit == null || string.IsNullOrWhiteSpace(skillId) || unit.Buffs == null)
            {
                return;
            }

            unit.Buffs.RemoveAll(buff => buff != null && buff.SourceSkillId == skillId);
        }

        private static void LoadCharacterCooldowns(BattleUnit unit)
        {
            if (unit == null || unit.Character == null || unit.Character.SkillCooldowns == null)
            {
                return;
            }

            foreach (var cooldown in unit.Character.SkillCooldowns)
            {
                if (cooldown == null || string.IsNullOrWhiteSpace(cooldown.SkillId) || cooldown.RemainingRounds <= 0)
                {
                    continue;
                }

                unit.Cooldowns[cooldown.SkillId] = cooldown.RemainingRounds;
            }
        }

        private static string CreateBattleUnitId(BattleSide side, string characterInstanceId)
        {
            return (side == BattleSide.Player ? "player:" : "enemy:") + characterInstanceId;
        }

        private static string GetUnitId(BattleUnit unit)
        {
            if (unit == null)
            {
                return string.Empty;
            }

            return string.IsNullOrWhiteSpace(unit.UnitId) ? unit.Character.InstanceId : unit.UnitId;
        }

        private List<BattleActionLog> Act(
            int round,
            BattleUnit actor,
            List<BattleUnit> allies,
            List<BattleUnit> opponents,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            var logs = new List<BattleActionLog>();
            if (HasControlDebuff(actor, "Stun"))
            {
                logs.Add(CreateLog(round, actor, "control_stun", "Control", new List<BattleUnit> { actor }, 0, new List<BattleTargetChangeLog>()));
                return logs;
            }

            if (RollBossControlMarkSkip(actor, out var controlMark))
            {
                logs.Add(CreateLog(
                    round,
                    actor,
                    "boss_control_mark_skip",
                    "Control",
                    new List<BattleUnit> { actor },
                    0,
                    new List<BattleTargetChangeLog>
                    {
                        new BattleTargetChangeLog
                        {
                            TargetId = GetUnitId(actor),
                            BeforeHp = actor.CurrentHp,
                            AfterHp = actor.CurrentHp,
                            MaxHp = GetCurrentStats(actor).Hp,
                            Value = 0,
                            DisplayEffectId = controlMark.EffectId,
                            DisplayKind = controlMark.EffectKind,
                            DisplayEvent = "Add",
                            DisplayDuration = Math.Max(1, controlMark.RemainingRounds),
                            DisplayText = "镇魂",
                        },
                    }));
                return logs;
            }

            TickTagSuppressions(actor);
            actor.InscriptionDebuffResistDamageTriggeredThisAction = false;
            var skill = PickActiveSkill(actor, allies, opponents);
            if (skill == null)
            {
                logs.Add(BasicAttack(round, actor, opponents, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction));
                AddAfterActionPassiveLogs(round, actor, allies, logs);
                TryAddHwaChaseLog(round, actor, opponents, logs, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
                TryAddChaseLog(round, actor, opponents, logs, ref chaseTriggeredThisAction);
                return logs;
            }

            if (skill.SkillType == "Damage")
            {
                ApplyTagSuppressions(actor, skill, allies, opponents);
                logs.Add(DamageSkill(round, actor, allies, opponents, skill, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction));
                AddAfterActionPassiveLogs(round, actor, allies, logs);
                TryAddHwaChaseLog(round, actor, opponents, logs, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
                TryAddChaseLog(round, actor, opponents, logs, ref chaseTriggeredThisAction);
                return logs;
            }

            if (skill.SkillType == "Heal")
            {
                ApplyTagSuppressions(actor, skill, allies, opponents);
                logs.Add(HealSkill(round, actor, allies, skill));
                AddAfterActionPassiveLogs(round, actor, allies, logs);
                return logs;
            }

            if (skill.SkillType == "Buff")
            {
                ApplyTagSuppressions(actor, skill, allies, opponents);
                logs.Add(BuffSkill(round, actor, allies, skill));
                AddAfterActionPassiveLogs(round, actor, allies, logs);
                return logs;
            }

            if (skill.SkillType == "Debuff")
            {
                ApplyTagSuppressions(actor, skill, allies, opponents);
                logs.Add(EffectSkill(round, actor, opponents, skill, "Debuff"));
                AddAfterActionPassiveLogs(round, actor, allies, logs);
                return logs;
            }

            if (skill.SkillType == "Effect")
            {
                ApplyTagSuppressions(actor, skill, allies, opponents);
                var units = skill.TargetType.EndsWith("Ally", StringComparison.Ordinal) ? allies : opponents;
                logs.Add(EffectSkill(round, actor, units, skill, "Effect"));
                AddAfterActionPassiveLogs(round, actor, allies, logs);
                return logs;
            }

            logs.Add(BasicAttack(round, actor, opponents, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction));
            AddAfterActionPassiveLogs(round, actor, allies, logs);
            TryAddHwaChaseLog(round, actor, opponents, logs, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            TryAddChaseLog(round, actor, opponents, logs, ref chaseTriggeredThisAction);
            return logs;
        }

        private BattleActionLog BasicAttack(
            int round,
            BattleUnit actor,
            List<BattleUnit> opponents,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction,
            string skillId = "basic_attack",
            string actionType = "BasicAttack",
            string displaySkillId = "")
        {
            var target = PickDefaultEnemyTarget(actor, opponents);
            var changes = new List<BattleTargetChangeLog>();
            var comboSkill = FindPassiveSkill(actor, "PassiveCombo");
            var hitCount = RollComboHitCount(comboSkill);
            var power = hitCount > 1 ? BasicAttackPower * ComboHitPowerMultiplier : BasicAttackPower;
            var damage = 0;
            for (var i = 0; i < hitCount && target.IsAlive; i++)
            {
                damage += ApplyDamage(
                    actor,
                    target,
                    power,
                    0,
                    hitCount > 1 ? comboSkill.Id : displaySkillId,
                    null,
                    changes,
                    ref chaseTriggeredThisAction,
                    ref hwaChaseTriggeredThisAction);
            }
            ApplyAssistAttacks(actor, opponents, new List<BattleUnit> { target }, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            return CreateLog(round, actor, skillId, actionType, new List<BattleUnit> { target }, damage, changes);
        }

        private BattleActionLog DamageSkill(
            int round,
            BattleUnit actor,
            List<BattleUnit> allies,
            List<BattleUnit> opponents,
            SkillRecord skill,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            var targets = SelectTargets(actor, opponents, skill.TargetType);
            var totalDamage = 0;
            var changes = new List<BattleTargetChangeLog>();
            var comboSkill = FindPassiveSkill(actor, "PassiveCombo");
            var mechanicHitCount = GetMechanicHitCount(skill);
            var comboHitCount = RollComboHitCount(comboSkill);
            var criticalExtraHitCount = RollCriticalRateExtraHitCount(skill, GetCurrentStats(actor));
            mechanicHitCount = Math.Max(mechanicHitCount, criticalExtraHitCount);
            var hitCount = Math.Max(mechanicHitCount, comboHitCount);
            var independentHits = mechanicHitCount > 1;
            var hitPower = independentHits ? skill.Power / hitCount : hitCount > 1 ? skill.Power * ComboHitPowerMultiplier : skill.Power;
            foreach (var target in targets)
            {
                for (var i = 0; i < hitCount && target.IsAlive; i++)
                {
                    var hitSkill = ResolveHitSkillRuntimeMechanics(skill);
                    totalDamage += ApplyDamage(
                        actor,
                        target,
                        hitPower,
                        skill.FlatValue,
                        comboHitCount > 1 && !independentHits ? comboSkill.Id : skill.Id,
                        hitSkill,
                        changes,
                        ref chaseTriggeredThisAction,
                        ref hwaChaseTriggeredThisAction);
                    if (independentHits)
                    {
                        ApplySkillEffects(actor, new List<BattleUnit> { target }, skill, changes);
                    }
                }
            }

            ApplyMechanicLowestHpAllyHeal(actor, allies, skill, totalDamage, changes);
            ApplyAssistAttacks(actor, opponents, targets, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);

            if (!independentHits)
            {
                ApplySkillEffects(actor, targets, skill, changes);
            }
            var assistActors = ApplySummonersWarTeamUp(actor, allies, opponents, targets, skill, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            SetCooldown(actor, skill);
            return CreateLog(round, actor, skill.Id, "Damage", targets, totalDamage, changes, assistActors);
        }

        private BattleActionLog HealSkill(
            int round,
            BattleUnit actor,
            List<BattleUnit> allies,
            SkillRecord skill)
        {
            var targets = SelectTargets(actor, allies, skill.TargetType);
            var totalHeal = 0;
            var changes = new List<BattleTargetChangeLog>();
            foreach (var target in targets)
            {
                var healPower = skill.Power * GetHealBoostMultiplier(actor, target);
                if (HasControlDebuff(target, "HealBlock"))
                {
                    healPower *= 0.5f;
                }

                var maxHp = GetCurrentStats(target).Hp;
                var healBase = skill.PowerSource == "TargetHp" ? maxHp : GetCurrentStats(actor).Atk;
                var healValue = Math.Max(1, Round(healBase * healPower + skill.FlatValue));
                if (RollInscriptionHealingCritical(actor))
                {
                    var critBonus = GetInscriptionHealingCriticalBonus(actor);
                    healValue = Math.Max(1, Round(healValue * (1f + critBonus)));
                }

                var before = target.CurrentHp;
                target.CurrentHp = Math.Min(maxHp, target.CurrentHp + healValue);
                var actualHeal = target.CurrentHp - before;
                totalHeal += actualHeal;
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = before,
                    AfterHp = target.CurrentHp,
                    MaxHp = maxHp,
                    Value = actualHeal,
                    DisplaySkillId = skill.Id,
                });
            }

            ApplySkillEffects(actor, targets, skill, changes);
            SetCooldown(actor, skill);
            return CreateLog(round, actor, skill.Id, "Heal", targets, totalHeal, changes);
        }

        private BattleActionLog BuffSkill(
            int round,
            BattleUnit actor,
            List<BattleUnit> allies,
            SkillRecord skill)
        {
            var targets = SelectTargets(actor, allies, skill.TargetType);
            var totalValue = 0;
            var changes = new List<BattleTargetChangeLog>();
            ApplySkillEffects(actor, targets, skill, changes);

            SetCooldown(actor, skill);
            return CreateLog(round, actor, skill.Id, "Buff", targets, totalValue, changes);
        }

        private BattleActionLog EffectSkill(
            int round,
            BattleUnit actor,
            List<BattleUnit> units,
            SkillRecord skill,
            string actionType)
        {
            var targets = SelectTargets(actor, units, skill.TargetType);
            var changes = new List<BattleTargetChangeLog>();
            ApplySkillEffects(actor, targets, skill, changes);
            SetCooldown(actor, skill);
            return CreateLog(round, actor, skill.Id, actionType, targets, 0, changes);
        }

        private int ApplyDamage(
            BattleUnit actor,
            BattleUnit target,
            float power,
            int flatValue,
            string displaySkillId,
            SkillRecord skill,
            List<BattleTargetChangeLog> changes,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            var actorStats = GetCurrentStats(actor);
            if (HasMechanic(skill, "SkillCritRateBonus"))
            {
                actorStats.CritRate += Round(GetMechanicParam(skill, "crit_rate_bonus", 0.30f) * 100f);
            }

            var targetStats = GetCurrentStats(target);
            TryDispelTargetBuff(actor, target, changes);
            var vitalStrike = RollVitalStrike(actor);
            if (HasBuff(target, "Invincible") && !vitalStrike)
            {
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = target.CurrentHp,
                    AfterHp = target.CurrentHp,
                    MaxHp = targetStats.Hp,
                    Value = 0,
                    DisplaySkillId = displaySkillId,
                    DisplayEffectId = FindActiveEffectId(target, "Invincible"),
                    DisplayKind = "Buff",
                    DisplayText = "无敌",
                });
                return 0;
            }

            if (RollEvade(actor, target, actorStats, targetStats))
            {
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = target.CurrentHp,
                    AfterHp = target.CurrentHp,
                    MaxHp = targetStats.Hp,
                    Value = 0,
                    DisplaySkillId = FindPassiveSkill(target, "PassiveFlying")?.Id,
                    DisplayText = "闪避",
                });
                return 0;
            }

            var rawDamage = CalculateBaseDirectDamage(actorStats, targetStats, power, flatValue, skill);
            rawDamage += GetMechanicBonusDamage(actor, target, actorStats, targetStats, skill);
            rawDamage *= GetElementDamageMultiplier(actor, target);
            rawDamage *= GetSkillDamageMultiplier(actor, target);
            rawDamage *= 1f + Math.Max(0f, GetInscriptionResonanceBonus(actor, "FinalDamageDealtPercent"));
            if (targetStats.Hp > 0 && target.CurrentHp / (float)targetStats.Hp > 0.7f)
            {
                rawDamage *= 1f + Math.Max(0f, GetInscriptionResonanceBonus(actor, "HighHpDamageDealtPercent"));
            }

            var elementHealSkill = RollElementMasteryHeal(actor, target);
            var displayText = string.Empty;
            var critical = false;
            var canCrit = !HasDebuff(actor, "NoCrit");
            if (canCrit && (HasMechanic(skill, "GuaranteedCrit") || HasNaomiGuaranteedCrit(actor, target)))
            {
                rawDamage *= GetCriticalDamageMultiplier(actor, actorStats) * GetCriticalDamageBonusMultiplier(actor);
                displayText = "暴击";
                critical = true;
            }
            else if (canCrit && RollCritical(actor, actorStats))
            {
                rawDamage *= GetCriticalDamageMultiplier(actor, actorStats) * GetCriticalDamageBonusMultiplier(actor);
                displayText = "暴击";
                critical = true;
            }
            else if (canCrit)
            {
                var critSkill = RollCriticalSkill(actor, target, actorStats, targetStats);
                if (critSkill != null)
                {
                    rawDamage *= GetCriticalDamageMultiplier(actor, actorStats) * GetCriticalDamageBonusMultiplier(actor);
                    displaySkillId = critSkill.Id;
                    critical = true;
                }
            }

            rawDamage *= GetSummonersWarDamageTakenMultiplier(actor, target);
            if (!vitalStrike)
            {
                rawDamage *= GetPassiveDamageMultiplier(actor, target, actorStats, targetStats);
            }

            if (!vitalStrike && !HasMechanic(skill, "IgnoreDamageReduction") && FindPassiveSkill(actor, "PassiveLivingArmorLava") == null)
            {
                var blockTriggered = false;
                rawDamage *= GetBlockDamageMultiplier(actor, target, out blockTriggered);
                if (blockTriggered)
                {
                    AddProfessionTriggerChange(changes, target, displaySkillId, "TXT_BATTLE_FLOATING_BLOCK");
                }

                rawDamage *= GetFinalDamageTakenMultiplier(target);
                rawDamage *= 1f + GetInscriptionResonanceBonus(target, "FinalDamageTakenPercent");
            }
            rawDamage *= GetLevelSuppressionDamageMultiplier(actor, target);
            rawDamage *= RollFinalDamageVariance();

            var damage = Math.Max(1, Round(rawDamage));
            if (elementHealSkill != null)
            {
                var maxHp = targetStats.Hp;
                var beforeHeal = target.CurrentHp;
                target.CurrentHp = Math.Min(maxHp, target.CurrentHp + Math.Max(1, Round(damage * 0.5f)));
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = beforeHeal,
                    AfterHp = target.CurrentHp,
                    MaxHp = maxHp,
                    Value = target.CurrentHp - beforeHeal,
                    DisplaySkillId = elementHealSkill.Id,
                });
                return 0;
            }

            var before = target.CurrentHp;
            var shieldDamage = vitalStrike ? 0 : ApplyShieldDamage(target, damage);
            var hpDamage = vitalStrike ? damage : Math.Max(0, damage - shieldDamage);
            var fatalDamage = !vitalStrike && hpDamage > 0 && target.CurrentHp - hpDamage <= 0;
            var endured = fatalDamage && (HasBuff(target, "Endure") || TryTriggerInscriptionFatalEndure(target));
            target.CurrentHp = endured ? 1 : Math.Max(0, target.CurrentHp - hpDamage);
            var actualDamage = before - target.CurrentHp;
            var scheduledGhostRevive = TryScheduleGhostRevive(actor, target, targetStats);
            var isCounterDamage = resolvingCounterAttack;
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = before,
                AfterHp = target.CurrentHp,
                MaxHp = targetStats.Hp,
                Value = actualDamage,
                DisplaySkillId = displaySkillId,
                DisplayKind = vitalStrike ? "Buff" : null,
                DisplayText = vitalStrike ? "要害" : !string.IsNullOrWhiteSpace(displayText) ? displayText : isCounterDamage ? "反击" : string.Empty,
            });
            if (scheduledGhostRevive)
            {
                changes.Add(CreateGhostReviveChange(target, "GhostStart", target.GhostReviveRounds));
            }
            if (endured)
            {
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = target.CurrentHp,
                    AfterHp = target.CurrentHp,
                    MaxHp = targetStats.Hp,
                    Value = 0,
                    DisplaySkillId = displaySkillId,
                    DisplayEffectId = FindActiveEffectId(target, "Endure"),
                    DisplayKind = "Buff",
                    DisplayText = "忍耐",
                });
            }

            TryTriggerMomentum(target, actualDamage, changes);
            TryTriggerInscriptionNemesis(target, actualDamage, shieldDamage, targetStats, changes);
            ApplyReflect(actor, target, actualDamage, changes);
            ApplySkillDamageSelfHeal(actor, displaySkillId, actualDamage, changes);
            ApplyMechanicLifesteal(actor, skill, actualDamage, changes);
            ApplyLifesteal(actor, target, actualDamage, changes);
            ApplyInscriptionLifesteal(actor, actualDamage, changes);
            ApplyMechanicCriticalConditionalEffects(actor, target, skill, critical, changes);
            TryApplyInscriptionDespair(actor, target, skill, actualDamage, changes);
            TryApplyInscriptionCriticalChase(actor, target, critical, displaySkillId, changes);
            ApplySummonersWarAfterHitPassives(actor, target, actualDamage, critical, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction, false);
            TryApplyCounterAttack(actor, target, actualDamage, critical, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            ApplyMechanicKillExtraTurn(actor, target, skill, actualDamage, changes);
            return actualDamage;
        }

        private void TryApplyInscriptionCriticalChase(BattleUnit actor, BattleUnit target, bool critical, string sourceSkillId, List<BattleTargetChangeLog> changes)
        {
            if (!critical || actor == null || target == null || !actor.IsAlive || !target.IsAlive || resolvingCounterAttack)
            {
                return;
            }

            var chance = Math.Max(0f, Math.Min(1f, GetInscriptionResonanceBonus(actor, "CriticalChaseChance")));
            if (chance <= 0f || random.NextDouble() >= chance)
            {
                return;
            }

            ApplyInscriptionDirectAttackDamage(actor, target, 0.4f, sourceSkillId, changes);
        }

        private void TryApplyInscriptionDespair(BattleUnit actor, BattleUnit target, SkillRecord skill, int damage, List<BattleTargetChangeLog> changes)
        {
            if (damage <= 0 || actor == null || target == null || !actor.IsAlive || !target.IsAlive || skill == null || resolvingCounterAttack)
            {
                return;
            }

            if (!store.SkillEffectById.TryGetValue("effect_stun_1", out var stunEffect) || BlocksHarmfulEffect(target, stunEffect))
            {
                return;
            }

            var chance = Math.Max(0f, Math.Min(1f, GetInscriptionResonanceBonus(actor, "StunChanceOnHit")));
            if (chance <= 0f || random.NextDouble() >= chance)
            {
                return;
            }

            TryApplySkillEffectById(actor, target, skill.Id, "effect_stun_1", changes, true);
        }

        private void TryTriggerInscriptionNemesis(BattleUnit target, int actualDamage, int shieldDamage, CharacterStats targetStats, List<BattleTargetChangeLog> changes)
        {
            if (target == null || targetStats.Hp <= 0)
            {
                return;
            }

            var gaugePerSevenPercent = Math.Max(0f, GetInscriptionResonanceBonus(target, "DamageTakenGauge"));
            if (gaugePerSevenPercent <= 0f)
            {
                return;
            }

            var totalDamageTaken = Math.Max(0, actualDamage) + Math.Max(0, shieldDamage);
            var lostHpRatio = Math.Max(0f, Math.Min(1f, totalDamageTaken / Math.Max(1f, targetStats.Hp)));
            var gaugeRatio = gaugePerSevenPercent * (lostHpRatio / 0.07f);
            if (gaugeRatio <= 0f)
            {
                return;
            }

            ApplyActionGaugePercent(target, gaugeRatio, changes, "inscription_nemesis", "effect_gauge_up_20", "TXT_EFFECT_GAUGE_UP_20_NAME", "Buff");
        }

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

        private SkillRecord PickActiveSkill(BattleUnit actor, List<BattleUnit> allies, List<BattleUnit> opponents)
        {
            if (HasControlDebuff(actor, "SkillBlock"))
            {
                return null;
            }

            var candidates = new List<SkillRecord>();
            foreach (var skill in GetSkills(actor))
            {
                if (skill.SkillCategory != "Active")
                {
                    continue;
                }

                if (actor.Cooldowns.TryGetValue(skill.Id, out var remaining) && remaining > 0)
                {
                    continue;
                }

                candidates.Add(skill);
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            for (var i = candidates.Count - 1; i >= 0; i--)
            {
                if (ShouldPrioritizeActiveSkill(candidates[i], allies, opponents))
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }

        private bool ShouldPrioritizeActiveSkill(SkillRecord skill, List<BattleUnit> allies, List<BattleUnit> opponents)
        {
            if (skill == null)
            {
                return false;
            }

            if (skill.SkillType == "Heal")
            {
                return HasWoundedAlly(allies, skill.TargetType);
            }

            if (skill.SkillType == "Buff")
            {
                return HasUsefulBuffTarget(skill, allies);
            }

            if (skill.SkillType == "Debuff" || skill.SkillType == "Effect")
            {
                return HasUsefulDebuffTarget(skill, opponents);
            }

            if (skill.SkillType == "Damage")
            {
                if (HasSkillEffectKind(skill, "Debuff") || HasSkillEffectType(skill, "DispelBuff") || HasSkillEffectType(skill, "ActionGaugePercent"))
                {
                    return HasUsefulDebuffTarget(skill, opponents);
                }

                return true;
            }

            return true;
        }

        private bool HasWoundedAlly(List<BattleUnit> allies, string targetType)
        {
            foreach (var ally in AliveUnits(allies))
            {
                var maxHp = Math.Max(1, GetCurrentStats(ally).Hp);
                var threshold = targetType == "AllAlly" ? 0.95f : 0.80f;
                if (ally.CurrentHp < maxHp * threshold)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasUsefulBuffTarget(SkillRecord skill, List<BattleUnit> allies)
        {
            foreach (var rawEffectId in store.SplitIds(skill.EffectIds))
            {
                var parsed = ParseSkillEffectToken(rawEffectId);
                if (!store.SkillEffectById.TryGetValue(parsed.EffectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (effect.EffectKind != "Buff" && effect.EffectType != "ActionGaugePercent" && effect.EffectType != "ReduceCooldown")
                {
                    continue;
                }

                if (effect.EffectType == "ActionGaugePercent" || effect.EffectType == "ReduceCooldown")
                {
                    return true;
                }

                foreach (var ally in AliveUnits(allies))
                {
                    if (!HasActiveEffect(ally, effect.Id))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool HasUsefulDebuffTarget(SkillRecord skill, List<BattleUnit> opponents)
        {
            foreach (var rawEffectId in store.SplitIds(skill.EffectIds))
            {
                var parsed = ParseSkillEffectToken(rawEffectId);
                if (parsed.ApplyToActor)
                {
                    continue;
                }

                if (!store.SkillEffectById.TryGetValue(parsed.EffectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (effect.EffectType == "DispelBuff")
                {
                    return AnyAliveUnitHas(opponents, HasDispellableBuff);
                }

                if (effect.EffectType == "ActionGaugePercent" && effect.Value < 0f)
                {
                    return AnyAliveUnitHas(opponents, unit => unit.ActionGauge > 0f);
                }

                if (effect.EffectKind == "Debuff")
                {
                    foreach (var opponent in AliveUnits(opponents))
                    {
                        if (!HasActiveEffect(opponent, effect.Id))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private bool HasSkillEffectKind(SkillRecord skill, string effectKind)
        {
            foreach (var rawEffectId in store.SplitIds(skill.EffectIds))
            {
                var parsed = ParseSkillEffectToken(rawEffectId);
                if (!parsed.ApplyToActor
                    && store.SkillEffectById.TryGetValue(parsed.EffectId, out var effect)
                    && effect.Enabled
                    && effect.EffectKind == effectKind)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasSkillEffectType(SkillRecord skill, string effectType)
        {
            foreach (var rawEffectId in store.SplitIds(skill.EffectIds))
            {
                var parsed = ParseSkillEffectToken(rawEffectId);
                if (!parsed.ApplyToActor
                    && store.SkillEffectById.TryGetValue(parsed.EffectId, out var effect)
                    && effect.Enabled
                    && effect.EffectType == effectType)
                {
                    return true;
                }
            }

            return false;
        }

        private bool AnyAliveUnitHas(List<BattleUnit> units, Func<BattleUnit, bool> predicate)
        {
            foreach (var unit in AliveUnits(units))
            {
                if (predicate(unit))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasActiveEffect(BattleUnit unit, string effectId)
        {
            if (unit == null || unit.Buffs == null || string.IsNullOrWhiteSpace(effectId))
            {
                return false;
            }

            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectId == effectId)
                {
                    return true;
                }
            }

            return false;
        }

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

        private CharacterStats GetCurrentStats(BattleUnit unit)
        {
            var bonus = CharacterStats.Zero;
            foreach (var skill in GetSkills(unit))
            {
                if (skill.SkillCategory != "Passive" || skill.SkillType != "PassiveStat")
                {
                    continue;
                }

                if (skill.BuffStat == "Hp")
                {
                    bonus.Hp += Round(unit.BaseFinalStats.Hp * skill.Power + skill.FlatValue);
                }
                else if (skill.BuffStat == "Atk")
                {
                    bonus.Atk += Round(unit.BaseFinalStats.Atk * skill.Power + skill.FlatValue);
                }
                else if (skill.BuffStat == "Spd")
                {
                    bonus.Spd += Round(unit.BaseFinalStats.Spd * skill.Power + skill.FlatValue);
                }
                else if (skill.SkillType == "PassiveLivingArmorLava")
                {
                    var ratio = GetLeveledMechanicParam(skill, "max_hp_to_hp", GetMechanicParam(skill, "max_hp_to_hp", 0.10f));
                    if (ratio > 0f)
                    {
                        bonus.Hp += Round(unit.BaseFinalStats.Hp * ratio);
                    }
                }
            }

            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds <= 0)
                {
                    continue;
                }

                if (buff.EffectType == "AtkPercent")
                {
                    bonus.Atk += Round(unit.BaseFinalStats.Atk * buff.Value);
                }
                else if (buff.EffectType == "SpdPercent")
                {
                    bonus.Spd += Round(unit.BaseFinalStats.Spd * buff.Value);
                }
                else if (buff.EffectType == "CritRate")
                {
                    bonus.CritRate += Round(buff.Value * 100f);
                }
                else if (buff.Stat == "Hp")
                {
                    bonus.Hp += Round(buff.Value);
                }
                else if (buff.Stat == "Atk")
                {
                    bonus.Atk += Round(buff.Value);
                }
                else if (buff.Stat == "Spd")
                {
                    bonus.Spd += Round(buff.Value);
                }
            }

            return unit.BaseFinalStats + bonus;
        }

        private void ApplyBattleStartInscriptionResonance(List<BattleUnit> units)
        {
            if (units == null)
            {
                return;
            }

            foreach (var unit in units)
            {
                if (unit == null || !unit.IsAlive)
                {
                    continue;
                }

                var gauge = Math.Max(0f, GetInscriptionResonanceBonus(unit, "OpeningActionGauge"));
                if (gauge > 0f)
                {
                    unit.ActionGauge = Math.Min(ActionGaugeThreshold, unit.ActionGauge + ActionGaugeThreshold * gauge);
                }

                var shieldRatio = Math.Max(0f, GetInscriptionResonanceBonus(unit, "BattleStartShieldHp"));
                if (shieldRatio > 0f)
                {
                    ApplyOpeningInscriptionBuff(unit, "effect_inscription_shield", "ShieldHp", shieldRatio, 3);
                }

                if (GetInscriptionResonanceBonus(unit, "BattleStartImmunity") > 0f)
                {
                    ApplyOpeningInscriptionBuff(unit, "effect_inscription_immunity", "Immunity", 1f, 1);
                }
            }
        }

        private static void ApplyOpeningInscriptionBuff(BattleUnit unit, string effectId, string effectType, float value, int duration)
        {
            if (unit == null)
            {
                return;
            }

            unit.Buffs.Add(new BattleBuff
            {
                SourceSkillId = "inscription_resonance",
                EffectId = effectId,
                EffectKind = "Buff",
                EffectType = effectType,
                Value = value,
                RemainingRounds = Math.Max(1, duration),
                StackCount = 1,
            });
        }

        private static float GetInscriptionResonanceBonus(BattleUnit unit, string effect)
        {
            if (unit == null || unit.InscriptionResonanceBonuses == null || string.IsNullOrWhiteSpace(effect))
            {
                return 0f;
            }

            return unit.InscriptionResonanceBonuses.TryGetValue(effect, out var value) ? value : 0f;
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

        private float GetOpponentTeamPassivePower(BattleUnit actor, string skillType)
        {
            foreach (var unit in GetOpponentsForUnit(actor))
            {
                if (unit == null || !unit.IsAlive)
                {
                    continue;
                }

                var passive = FindPassiveSkill(unit, skillType);
                if (passive != null)
                {
                    return Math.Max(0f, passive.Power);
                }
            }

            return 0f;
        }

        private float GetPassivePowerSum(BattleUnit unit, string skillType)
        {
            var total = 0f;
            foreach (var skill in GetSkills(unit))
            {
                if (skill.SkillCategory == "Passive" && skill.SkillType == skillType)
                {
                    total += Math.Max(0f, skill.Power);
                }
            }

            return total;
        }

        private void TryAddChaseLog(
            int round,
            BattleUnit actor,
            List<BattleUnit> opponents,
            List<BattleActionLog> logs,
            ref bool chaseTriggeredThisAction)
        {
            if (chaseTriggeredThisAction || !actor.IsAlive || !HasAlive(opponents))
            {
                return;
            }

            var chaseSkill = FindPassiveSkill(actor, "PassiveChase");
            var hasSupportChase = RuntimeGameRules.HasSupportProfessionEffect(ResolveProfession(actor));
            if (chaseSkill == null && !hasSupportChase)
            {
                return;
            }

            var lastTargetId = logs.Count == 0 || logs[logs.Count - 1].TargetIds.Count == 0
                ? string.Empty
                : logs[logs.Count - 1].TargetIds[0];
            var target = FindAliveUnit(opponents, lastTargetId) ?? PickDefaultEnemyTarget(actor, opponents);
            var actorStats = GetCurrentStats(actor);
            var targetStats = GetCurrentStats(target);
            var chance = hasSupportChase ? GetSupportMasteryChaseChance(actorStats) : 0f;
            if (chaseSkill != null)
            {
                chance += Math.Max(0f, chaseSkill.Power);
            }

            if (chaseSkill != null && chaseSkill.SkillTier == "Advanced")
            {
                chance += GetPercentGapBonus(actorStats.Spd, targetStats.Spd, 0.10f);
            }

            if (random.NextDouble() >= chance)
            {
                return;
            }

            chaseTriggeredThisAction = true;
            var hwaChaseTriggeredThisAction = false;
            var sourceSkillId = chaseSkill == null ? "profession_support_chase" : chaseSkill.Id;
            logs.Add(BasicAttack(round, actor, opponents, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction, sourceSkillId, "Passive", sourceSkillId));
        }

        private static float GetSupportMasteryChaseChance(CharacterStats actorStats)
        {
            var mastery = Math.Max(0f, Math.Min(RuntimeGameRules.MaxMasteryPercent, actorStats.CritDamage));
            return RuntimeGameRules.SupportBaseChaseChance + mastery * RuntimeGameRules.SupportMasteryChaseChancePerPercent;
        }

        private void TryAddHwaChaseLog(
            int round,
            BattleUnit actor,
            List<BattleUnit> opponents,
            List<BattleActionLog> logs,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            if (!hwaChaseTriggeredThisAction || !actor.IsAlive || !HasAlive(opponents))
            {
                return;
            }

            var hwa = FindPassiveSkill(actor, "PassiveSwHwa");
            if (hwa == null)
            {
                return;
            }

            hwaChaseTriggeredThisAction = false;
            logs.Add(BasicAttack(round, actor, opponents, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction, hwa.Id, "Passive", hwa.Id));
        }

        private void ApplyAssistAttacks(
            BattleUnit actor,
            List<BattleUnit> opponents,
            List<BattleUnit> preferredTargets,
            List<BattleTargetChangeLog> changes,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            var assist = FindPassiveSkill(actor, "PassiveAssistAttack");
            if (assist == null || !actor.IsAlive || !HasAlive(opponents))
            {
                return;
            }

            var assistCount = random.Next(1, 3);
            for (var i = 0; i < assistCount && HasAlive(opponents); i++)
            {
                var target = preferredTargets != null && preferredTargets.Count > 0 && preferredTargets[0].IsAlive
                    ? preferredTargets[0]
                    : PickDefaultEnemyTarget(actor, opponents);
                ApplyDamage(actor, target, Math.Max(0.01f, assist.Power), 0, assist.Id, null, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            }
        }

        private List<BattleUnit> ApplySummonersWarTeamUp(
            BattleUnit actor,
            List<BattleUnit> allies,
            List<BattleUnit> opponents,
            List<BattleUnit> preferredTargets,
            SkillRecord skill,
            List<BattleTargetChangeLog> changes,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            if (skill == null || !actor.IsAlive || !HasAlive(opponents))
            {
                return new List<BattleUnit>();
            }

            var assistCount = 0;
            if (skill.Id == "skill_sw_raoq_2")
            {
                assistCount = 2;
            }
            else if (skill.Id == "skill_sw_kro_2"
                || skill.Id.StartsWith("skill_sw_sabrina_", StringComparison.Ordinal)
                || skill.Id.StartsWith("skill_sw_talia_", StringComparison.Ordinal)
                || skill.Id.StartsWith("skill_sw_shaina_", StringComparison.Ordinal))
            {
                assistCount = 1;
            }
            else if (RollSkillEffect(skill, "effect_team_up_1"))
            {
                assistCount = 1;
            }

            if (assistCount <= 0)
            {
                return new List<BattleUnit>();
            }

            var target = preferredTargets != null && preferredTargets.Count > 0 && preferredTargets[0].IsAlive
                ? preferredTargets[0]
                : PickDefaultEnemyTarget(actor, opponents);
            var assistActors = PickTeamUpAssistActors(actor, allies, assistCount);
            foreach (var assistActor in assistActors)
            {
                if (!target.IsAlive)
                {
                    break;
                }

                ApplyDamage(assistActor, target, 1f, 0, skill.Id, null, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            }

            return assistActors;
        }

        private bool RollSkillEffect(SkillRecord skill, string effectId)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var raw in skill.EffectIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parsed = ParseSkillEffectToken(raw.Trim());
                if (parsed.EffectId == effectId)
                {
                    return RollSummonersWarSkillEffect(skill.Id, effectId, parsed.ChanceOverride);
                }
            }

            return false;
        }

        private static bool HasSkillEffect(SkillRecord skill, string effectId)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var raw in skill.EffectIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parsed = ParseSkillEffectToken(raw.Trim());
                if (parsed.EffectId == effectId)
                {
                    return true;
                }
            }

            return false;
        }

        private List<BattleUnit> PickTeamUpAssistActors(BattleUnit actor, List<BattleUnit> allies, int assistCount)
        {
            var candidates = new List<BattleUnit>();
            if (allies != null)
            {
                foreach (var ally in allies)
                {
                    if (ally != null && ally != actor && ally.IsAlive)
                    {
                        candidates.Add(ally);
                    }
                }
            }

            var result = new List<BattleUnit>();
            while (result.Count < assistCount && candidates.Count > 0)
            {
                var index = random.Next(candidates.Count);
                result.Add(candidates[index]);
                candidates.RemoveAt(index);
            }

            return result;
        }

        private void ApplySummonersWarAfterHitPassives(
            BattleUnit actor,
            BattleUnit target,
            int actualDamage,
            bool critical,
            List<BattleTargetChangeLog> changes,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction,
            bool suppressWindVagabondPassive = false)
        {
            if (actualDamage <= 0 || actor == null || target == null)
            {
                return;
            }

            var loren = FindPassiveSkill(actor, "PassiveSwLoren");
            if (loren != null)
            {
                ApplyActionGaugePercent(target, -Math.Max(0f, loren.FlatValue) / 100f, changes, loren.Id, "effect_gauge_down_20", "TXT_EFFECT_GAUGE_DOWN_20_NAME", "Debuff");
                if (random.NextDouble() < Math.Max(0f, loren.Power))
                {
                    TryApplySkillEffectById(actor, target, loren.Id, "effect_def_down_35", changes);
                }
            }

            var hwa = FindPassiveSkill(actor, "PassiveSwHwa");
            if (hwa != null)
            {
                ApplyActionGaugePercent(target, -Math.Max(0f, hwa.FlatValue) / 100f, changes, hwa.Id, "effect_gauge_down_25", "TXT_EFFECT_GAUGE_DOWN_25_NAME", "Debuff");
                if (!chaseTriggeredThisAction && (ResolveElement(target) == RuntimeGameRules.ElementWind || random.NextDouble() < Math.Max(0f, hwa.Power)))
                {
                    chaseTriggeredThisAction = true;
                    hwaChaseTriggeredThisAction = true;
                }
            }

            var shaina = FindPassiveSkill(actor, "PassiveSwShaina");
            if (shaina != null)
            {
                if (random.NextDouble() < Math.Max(0f, shaina.Power))
                {
                    TryApplySkillEffectById(actor, target, shaina.Id, "effect_def_down_35", changes);
                }
            }

            var verdehile = FindPassiveSkill(actor, "PassiveSwVerdehile");
            if (verdehile != null && critical)
            {
                ApplyTeamActionGaugePercent(actor, Math.Max(0f, verdehile.Power), changes, verdehile.Id, "effect_gauge_up_20", "TXT_EFFECT_GAUGE_UP_20_NAME", "Buff");
            }

            var raoq = FindPassiveSkill(actor, "PassiveSwRaoq");
            if (raoq != null && target.CurrentHp <= 0)
            {
                var keys = new List<string>(actor.Cooldowns.Keys);
                foreach (var key in keys)
                {
                    actor.Cooldowns[key] = Math.Max(0, actor.Cooldowns[key] - Math.Max(1, raoq.FlatValue));
                }

                ApplyActionGaugePercent(actor, 1f, changes, raoq.Id, "effect_gauge_up_100", "TXT_EFFECT_GAUGE_UP_100_NAME", "Buff");
            }

            if (actualDamage <= 0)
            {
                return;
            }

            if (!suppressWindVagabondPassive)
            {
                ApplyWindVagabondAfterHitPassive(actor, target, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
            }
        }

        private void ApplyWindVagabondAfterHitPassive(
            BattleUnit actor,
            BattleUnit target,
            List<BattleTargetChangeLog> changes,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            if (actor == null || target == null || !actor.IsAlive || !target.IsAlive)
            {
                return;
            }

            var wave = FindPassiveSkill(actor, "PassiveSwWindVagabondWave");
            if (wave != null && HasDebuff(target, "FinalDamageTakenPercent"))
            {
                var waveLevel = GetRuntimeSkillLevel(wave);
                var hitCount = waveLevel >= GetMechanicParam(wave, "assist_hits_unlock_level", 1f)
                    ? Math.Max(1, (int)GetMechanicParam(wave, "assist_hits", 2f))
                    : 1;
                var power = Math.Max(0.01f, GetMechanicParam(wave, "assist_power", 0.82f));
                for (var i = 0; i < hitCount && target.IsAlive; i++)
                {
                    ApplyDamage(actor, target, power, 0, wave.Id, wave, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
                    if (target.IsAlive
                        && waveLevel >= GetMechanicParam(wave, "atk_down_unlock_level", 1f)
                        && random.NextDouble() < GetMechanicParam(wave, "atk_down_chance", Math.Max(0f, wave.Power)))
                    {
                        TryApplySkillEffectById(actor, target, wave.Id, "effect_atk_down_30", changes);
                    }
                }
            }

            var gale = FindPassiveSkill(actor, "PassiveSwWindVagabondGale");
            if (gale != null && !HasDebuff(target, "FinalDamageTakenPercent"))
            {
                var galeLevel = GetRuntimeSkillLevel(gale);
                var power = Math.Max(0.01f, GetMechanicParam(gale, "assist_power", 0.88f));
                ApplyDamage(actor, target, power, 0, gale.Id, gale, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
                if (target.IsAlive)
                {
                    if (galeLevel >= GetMechanicParam(gale, "gauge_zero_unlock_level", 1f))
                    {
                        ApplyActionGaugePercent(target, -1f, changes, gale.Id, "effect_gauge_down_100", "TXT_EFFECT_GAUGE_DOWN_100_NAME", "Debuff");
                    }

                    if (galeLevel >= GetMechanicParam(gale, "taunt_unlock_level", 1f))
                    {
                        TryApplySkillEffectById(actor, actor, gale.Id, "effect_guard_15", changes, true);
                    }
                }
            }
        }

        private void AddAfterActionPassiveLogs(int round, BattleUnit actor, List<BattleUnit> allies, List<BattleActionLog> logs)
        {
            if (actor == null || !actor.IsAlive || allies == null || logs == null)
            {
                return;
            }

            var vero = FindPassiveSkill(actor, "PassiveSwVero");
            if (vero == null)
            {
                return;
            }

            var changes = new List<BattleTargetChangeLog>();
            foreach (var ally in allies)
            {
                if (ally == null || !ally.IsAlive || !RemoveOneDebuff(ally, out var removedBuff))
                {
                    continue;
                }

                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(ally),
                    BeforeHp = ally.CurrentHp,
                    AfterHp = ally.CurrentHp,
                    MaxHp = GetCurrentStats(ally).Hp,
                    Value = 0,
                    DisplaySkillId = vero.Id,
                    DisplayEffectId = removedBuff.EffectId,
                    DisplayKind = removedBuff.EffectKind,
                    DisplayEvent = "Remove",
                    DisplayText = "净化",
                });

                var maxHp = GetCurrentStats(ally).Hp;
                var before = ally.CurrentHp;
                ally.CurrentHp = Math.Min(maxHp, ally.CurrentHp + Math.Max(1, Round(maxHp * Math.Max(0f, vero.Power))));
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(ally),
                    BeforeHp = before,
                    AfterHp = ally.CurrentHp,
                    MaxHp = maxHp,
                    Value = ally.CurrentHp - before,
                    DisplaySkillId = vero.Id,
                });

                ApplyActionGaugePercent(ally, Math.Max(0f, vero.FlatValue) / 100f, changes, vero.Id, "effect_gauge_up_15", "TXT_EFFECT_GAUGE_UP_15_NAME", "Buff");
            }

            if (changes.Count > 0)
            {
                logs.Add(CreateLog(round, actor, vero.Id, "Passive", AliveUnits(allies), 0, changes));
            }
        }

        private bool TryApplySkillEffectById(
            BattleUnit actor,
            BattleUnit target,
            string sourceSkillId,
            string effectId,
            List<BattleTargetChangeLog> changes,
            bool ignoreResistance = false)
        {
            if (!store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
            {
                return false;
            }

            if (!ignoreResistance && !RollSkillEffect(actor, target, sourceSkillId, effectId, null, effect.EffectKind == "Debuff", changes))
            {
                return false;
            }

            if (!ApplyEffect(actor, target, sourceSkillId, effect))
            {
                return false;
            }

            AddEffectChange(changes, target, effect);
            return true;
        }

        private SkillRecord FindPassiveSkill(BattleUnit unit, string skillType)
        {
            foreach (var skill in GetSkills(unit))
            {
                if (skill.SkillCategory == "Passive" && skill.SkillType == skillType)
                {
                    return skill;
                }
            }

            return null;
        }

        private SkillRecord FindPassiveMechanicSkill(BattleUnit unit, string mechanic)
        {
            foreach (var skill in GetSkills(unit))
            {
                if (skill.SkillCategory == "Passive" && HasMechanic(skill, mechanic))
                {
                    return skill;
                }
            }

            return null;
        }

        private static BattleBuff FindActiveBuff(BattleUnit unit, string effectType)
        {
            if (unit == null || string.IsNullOrWhiteSpace(effectType))
            {
                return null;
            }

            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0
                    && buff.EffectKind == "Buff"
                    && string.Equals(buff.EffectType, effectType, StringComparison.Ordinal))
                {
                    return buff;
                }
            }

            return null;
        }

        private IEnumerable<SkillRecord> GetSkills(BattleUnit unit)
        {
            if (unit.Character.SkillIds == null)
            {
                unit.Character.SkillIds = Array.Empty<string>();
            }

            var skills = new List<SkillRecord>();
            foreach (var skillId in unit.Character.SkillIds)
            {
                if (CharacterSkillService.GetEffectiveSkillLevel(unit.Character, skillId) <= 0)
                {
                    continue;
                }

                if (store.SkillById.TryGetValue(skillId, out var skill) && skill.Enabled)
                {
                    skills.Add(BuildLeveledSkill(unit, skill));
                }
            }

            var exclusiveReturned = false;
            foreach (var skill in skills)
            {
                if (skill.AcquireType == "Exclusive")
                {
                    if (exclusiveReturned)
                    {
                        continue;
                    }

                    exclusiveReturned = true;
                }

                if (IsSuppressedByAdvancedSkill(skill, skills))
                {
                    continue;
                }

                yield return skill;
            }
        }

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

        private float RollFinalDamageVariance()
        {
            return 0.8f + (float)random.NextDouble() * 0.4f;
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

        private static bool IsSuppressedByAdvancedSkill(SkillRecord skill, List<SkillRecord> skills)
        {
            if (skill.SkillTier != "Basic" || string.IsNullOrWhiteSpace(skill.ExclusiveGroup))
            {
                return false;
            }

            foreach (var other in skills)
            {
                if (other != skill
                    && other.Enabled
                    && other.SkillTier == "Advanced"
                    && other.ExclusiveGroup == skill.ExclusiveGroup)
                {
                    return true;
                }
            }

            return false;
        }

        private int RollComboHitCount(SkillRecord comboSkill)
        {
            if (comboSkill == null)
            {
                return 1;
            }

            var roll = random.NextDouble();
            if (comboSkill.SkillTier == "Advanced")
            {
                var tripleChance = Math.Max(0f, comboSkill.FlatValue) / 100f;
                var doubleChance = Math.Max(0f, comboSkill.Power);
                if (roll < tripleChance)
                {
                    return 3;
                }

                return roll < tripleChance + doubleChance ? 2 : 1;
            }

            return roll < Math.Max(0f, comboSkill.Power) ? 2 : 1;
        }

        private bool RollEvade(BattleUnit actor, BattleUnit target, CharacterStats actorStats, CharacterStats targetStats)
        {
            var flying = FindPassiveSkill(target, "PassiveFlying") ?? FindPassiveSkill(target, "PassiveEvade");
            if (flying == null)
            {
                return false;
            }

            var exorcism = FindPassiveSkill(actor, "PassiveExorcism");
            if (exorcism != null && (exorcism.SkillTier == "Advanced" || flying.SkillTier == "Basic"))
            {
                return false;
            }

            var chance = Math.Max(0f, flying.Power);
            if (flying.SkillTier == "Advanced")
            {
                chance += GetPercentGapBonus(targetStats.Spd, actorStats.Spd, 0.10f);
            }

            return random.NextDouble() < chance;
        }

        private float GetPassiveDamageMultiplier(
            BattleUnit actor,
            BattleUnit target,
            CharacterStats actorStats,
            CharacterStats targetStats)
        {
            var multiplier = 1f;
            var strong = FindPassiveSkill(actor, "PassiveStrong");
            if (strong != null)
            {
                var bonus = Math.Max(0f, strong.Power);
                if (FindPassiveSkill(target, "PassiveSneak") != null)
                {
                    bonus *= 2f;
                }

                if (strong.SkillTier == "Advanced")
                {
                    bonus += GetPercentGapBonus(actorStats.Atk, targetStats.Atk, 0.10f);
                }

                multiplier += bonus;
            }

            var exorcism = FindPassiveSkill(actor, "PassiveExorcism");
            if (exorcism != null && FindPassiveSkill(target, "PassiveGhost") != null)
            {
                multiplier += Math.Max(0f, exorcism.Power);
            }

            var sneak = FindPassiveSkill(actor, "PassiveSneak");
            if (sneak != null && sneak.SkillTier == "Advanced")
            {
                multiplier += Math.Max(0f, sneak.Power);
            }

            var naomi = FindPassiveSkill(actor, "PassiveSwNaomi");
            if (naomi != null && CountDebuffs(target) > 0)
            {
                multiplier += Math.Min(1.0f, CountDebuffs(target) * Math.Max(0f, naomi.Power));
            }

            var sabrina = FindPassiveSkill(actor, "PassiveSwSabrina");
            if (sabrina != null && !HasAnyBuff(target))
            {
                multiplier += Math.Max(0f, sabrina.Power);
            }

            return multiplier;
        }

        private bool HasNaomiGuaranteedCrit(BattleUnit actor, BattleUnit target)
        {
            return FindPassiveSkill(actor, "PassiveSwNaomi") != null && CountDebuffs(target) > 0;
        }

        private List<BattleUnit> GetAlliesForUnit(BattleUnit unit)
        {
            if (unit == null)
            {
                return new List<BattleUnit>();
            }

            if (unit.Side == BattleSide.Player)
            {
                return currentPlayerUnits ?? new List<BattleUnit>();
            }

            return currentEnemyUnits ?? new List<BattleUnit>();
        }

        private List<BattleUnit> GetOpponentsForUnit(BattleUnit unit)
        {
            if (unit == null)
            {
                return new List<BattleUnit>();
            }

            if (unit.Side == BattleSide.Player)
            {
                return currentEnemyUnits ?? new List<BattleUnit>();
            }

            return currentPlayerUnits ?? new List<BattleUnit>();
        }

        private float GetSummonersWarDamageTakenMultiplier(BattleUnit actor, BattleUnit target)
        {
            var multiplier = 1f;
            var selfDarion = FindPassiveSkill(target, "PassiveSwDarion");
            if (selfDarion != null)
            {
                multiplier *= 1f + Math.Max(0f, selfDarion.FlatValue) / 100f;
            }

            foreach (var ally in GetAlliesForUnit(target))
            {
                if (ally == null || ally == target || !ally.IsAlive)
                {
                    continue;
                }

                var darion = FindPassiveSkill(ally, "PassiveSwDarion");
                if (darion != null)
                {
                    multiplier *= 1f - Math.Max(0f, darion.Power);
                    break;
                }
            }

            foreach (var ally in GetAlliesForUnit(target))
            {
                if (ally == null || !ally.IsAlive)
                {
                    continue;
                }

                var mermaid = FindPassiveSkill(ally, "PassiveSwLightMermaidMists");
                if (mermaid != null)
                {
                    multiplier *= 1f - Math.Max(0f, mermaid.Power);
                    break;
                }
            }

            var sabrina = FindPassiveSkill(target, "PassiveSwSabrina");
            if (sabrina != null && HasAnyBuff(actor))
            {
                multiplier *= 1f - Math.Max(0f, sabrina.Power);
            }

            return Math.Max(0.1f, multiplier);
        }

        private float GetSkillDamageMultiplier(BattleUnit actor, BattleUnit target)
        {
            var multiplier = 1f;
            var summonSlayer = FindPassiveSkill(actor, "PassiveSummonSlayer");
            if (summonSlayer != null && target.Character.EnemyType == "小怪")
            {
                multiplier += Math.Max(0f, summonSlayer.Power);
            }

            var shieldBreaker = FindPassiveSkill(actor, "PassiveShieldBreaker");
            if (shieldBreaker != null && HasShieldLikeBuff(target))
            {
                multiplier += Math.Max(0f, shieldBreaker.Power);
            }

            return multiplier;
        }

        private bool HasShieldLikeBuff(BattleUnit target)
        {
            foreach (var buff in target.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Buff" && buff.EffectType == "ShieldHp" && buff.Value > 0f)
                {
                    return true;
                }

                if (buff.RemainingRounds > 0 && buff.EffectKind == "Buff" && buff.EffectType == "FinalDamageTakenPercent" && buff.Value < 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private static int ApplyShieldDamage(BattleUnit target, int damage)
        {
            if (target == null || target.Buffs == null || damage <= 0)
            {
                return 0;
            }

            var remaining = damage;
            for (var i = 0; i < target.Buffs.Count && remaining > 0; i++)
            {
                var buff = target.Buffs[i];
                if (buff == null || buff.RemainingRounds <= 0 || buff.EffectType != "ShieldHp" || buff.Value <= 0f)
                {
                    continue;
                }

                var absorbed = Math.Min(remaining, Round(buff.Value));
                buff.Value = Math.Max(0f, buff.Value - absorbed);
                remaining -= absorbed;
                if (buff.Value <= 0f)
                {
                    buff.RemainingRounds = 0;
                }
            }

            return damage - remaining;
        }

        private void TryDispelTargetBuff(
            BattleUnit actor,
            BattleUnit target,
            List<BattleTargetChangeLog> changes)
        {
            var dispel = FindPassiveSkill(actor, "PassiveBuffDispel");
            if (dispel == null)
            {
                return;
            }

            for (var i = 0; i < target.Buffs.Count; i++)
            {
                if (target.Buffs[i].EffectKind != "Buff")
                {
                    continue;
                }

                if (!IsDispellableEffect(target.Buffs[i].EffectId))
                {
                    continue;
                }

                target.Buffs.RemoveAt(i);
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = target.CurrentHp,
                    AfterHp = target.CurrentHp,
                    MaxHp = GetCurrentStats(target).Hp,
                    Value = 0,
                    DisplaySkillId = dispel.Id,
                    DisplayText = "驱散",
                });
                return;
            }
        }

        private float GetBlockDamageMultiplier(BattleUnit actor, BattleUnit target, out bool triggered)
        {
            triggered = false;
            var block = FindPassiveSkill(target, "PassiveBlock");
            var hasProfessionBlock = RuntimeGameRules.HasDefenseProfessionEffect(ResolveProfession(target));
            if ((!hasProfessionBlock && block == null) || HasSneak(actor))
            {
                return 1f;
            }

            var chance = hasProfessionBlock ? GetDefenseMasteryBlockChance(GetCurrentStats(target)) : 0f;
            if (block != null)
            {
                chance += Math.Max(0f, block.Power);
            }

            var shouldBlock = FindPassiveSkill(actor, "PassiveStrong") != null || random.NextDouble() < chance;
            if (!shouldBlock)
            {
                return 1f;
            }

            triggered = true;
            var reduction = RuntimeGameRules.DefenseBlockDamageReduction;
            if (block != null && block.FlatValue > 0)
            {
                reduction = Math.Max(reduction, Math.Max(0f, block.FlatValue) / 100f);
            }

            return 1f - reduction;
        }

        private static float GetDefenseMasteryBlockChance(CharacterStats targetStats)
        {
            var mastery = Math.Max(0f, Math.Min(RuntimeGameRules.MaxMasteryPercent, targetStats.CritDamage));
            return RuntimeGameRules.DefenseBaseBlockChance + mastery * RuntimeGameRules.DefenseMasteryBlockChancePerPercent;
        }

        private void ApplyReflect(BattleUnit actor, BattleUnit target, int damage, List<BattleTargetChangeLog> changes)
        {
            if (damage <= 0 || !actor.IsAlive || HasSneak(actor))
            {
                return;
            }

            var reflect = FindPassiveSkill(target, "PassiveReflect");
            if (reflect == null)
            {
                return;
            }

            var ratio = Math.Max(0f, reflect.Power);
            if (reflect.SkillTier == "Advanced")
            {
                ratio += GetPercentGapBonus(GetCurrentStats(target).Hp, GetCurrentStats(actor).Hp, 0.10f);
            }

            var reflected = Math.Max(1, Round(damage * ratio));
            var before = actor.CurrentHp;
            actor.CurrentHp = Math.Max(0, actor.CurrentHp - reflected);
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(actor),
                BeforeHp = before,
                AfterHp = actor.CurrentHp,
                MaxHp = GetCurrentStats(actor).Hp,
                Value = before - actor.CurrentHp,
                DisplaySkillId = reflect.Id,
            });
        }

        private void TryApplyCounterAttack(
            BattleUnit attacker,
            BattleUnit defender,
            int damage,
            bool incomingCritical,
            List<BattleTargetChangeLog> changes,
            ref bool chaseTriggeredThisAction,
            ref bool hwaChaseTriggeredThisAction)
        {
            if (damage <= 0 || resolvingCounterAttack || attacker == null || defender == null || !attacker.IsAlive || !defender.IsAlive || HasSneak(attacker))
            {
                return;
            }

            var counter = FindPassiveMechanicSkill(defender, "CounterAttack");
            var stateCounter = FindActiveBuff(defender, "CounterState");
            if (counter == null)
            {
                if (stateCounter == null)
                {
                    return;
                }
            }

            if (counter != null)
            {
                var unlockLevel = GetMechanicParam(counter, "counter_unlock_level", 1f);
                if (GetRuntimeSkillLevel(counter) < unlockLevel)
                {
                    return;
                }

                if (GetMechanicParam(counter, "counter_requires_critical_hit", 0f) > 0f && !incomingCritical)
                {
                    return;
                }
            }

            var chance = stateCounter != null && counter == null
                ? Math.Max(0f, stateCounter.Value)
                : Math.Max(0f, Math.Min(1f, GetLeveledMechanicParam(counter, "counter_chance", GetMechanicParam(counter, "counter_chance", 0.15f))));
            chance = Math.Max(0f, Math.Min(1f, chance + GetInscriptionResonanceBonus(defender, "CounterChance")));
            if (random.NextDouble() >= chance)
            {
                return;
            }

            var power = counter == null
                ? BasicAttackPower
                : Math.Max(0.01f, GetLeveledMechanicParam(counter, "counter_power", GetMechanicParam(counter, "counter_power", BasicAttackPower)));
            var displaySkillId = counter == null ? stateCounter.SourceSkillId : counter.Id;
            resolvingCounterAttack = true;
            try
            {
                var actualDamage = ApplyDamage(defender, attacker, power, 0, displaySkillId, counter, changes, ref chaseTriggeredThisAction, ref hwaChaseTriggeredThisAction);
                TryApplyInscriptionCounterAtkDown(defender, attacker, displaySkillId, actualDamage, changes);
            }
            finally
            {
                resolvingCounterAttack = false;
            }
        }

        private void TryApplyInscriptionCounterAtkDown(BattleUnit defender, BattleUnit attacker, string sourceSkillId, int actualDamage, List<BattleTargetChangeLog> changes)
        {
            if (actualDamage <= 0 || defender == null || attacker == null || !defender.IsAlive || !attacker.IsAlive)
            {
                return;
            }

            var chance = Math.Max(0f, Math.Min(1f, GetInscriptionResonanceBonus(defender, "CounterAtkDownChance")));
            if (chance <= 0f || random.NextDouble() >= chance)
            {
                return;
            }

            TryApplySkillEffectById(defender, attacker, sourceSkillId, "effect_atk_down_30", changes);
        }

        private void ApplyInscriptionLifesteal(BattleUnit actor, int damage, List<BattleTargetChangeLog> changes)
        {
            if (damage <= 0 || actor == null || !actor.IsAlive)
            {
                return;
            }

            var ratio = Math.Max(0f, GetInscriptionResonanceBonus(actor, "LifestealPercent"));
            if (ratio <= 0f)
            {
                return;
            }

            var maxHp = GetCurrentStats(actor).Hp;
            var before = actor.CurrentHp;
            actor.CurrentHp = Math.Min(maxHp, actor.CurrentHp + Math.Max(1, Round(damage * ratio)));
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(actor),
                BeforeHp = before,
                AfterHp = actor.CurrentHp,
                MaxHp = maxHp,
                Value = actor.CurrentHp - before,
                DisplayText = "吸血",
            });
        }

        private void ApplyLifesteal(BattleUnit actor, BattleUnit target, int damage, List<BattleTargetChangeLog> changes)
        {
            if (damage <= 0 || !actor.IsAlive || FindPassiveSkill(target, "PassiveGhost") != null || FindPassiveSkill(target, "PassiveReflect") != null)
            {
                return;
            }

            var lifesteal = FindPassiveSkill(actor, "PassiveLifesteal");
            if (lifesteal == null)
            {
                return;
            }

            var ratio = Math.Max(0f, lifesteal.Power);
            if (lifesteal.SkillTier == "Advanced")
            {
                ratio += GetPercentGapBonus(GetCurrentStats(actor).Atk, GetCurrentStats(target).Atk, 0.10f);
            }

            var heal = Math.Max(1, Round(damage * ratio));
            var maxHp = GetCurrentStats(actor).Hp;
            var before = actor.CurrentHp;
            actor.CurrentHp = Math.Min(maxHp, actor.CurrentHp + heal);
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(actor),
                BeforeHp = before,
                AfterHp = actor.CurrentHp,
                MaxHp = maxHp,
                Value = actor.CurrentHp - before,
                DisplaySkillId = lifesteal.Id,
            });
        }

        private void ApplySkillDamageSelfHeal(BattleUnit actor, string skillId, int damage, List<BattleTargetChangeLog> changes)
        {
            if (damage <= 0 || actor == null || !actor.IsAlive)
            {
                return;
            }

            var ratio = skillId == "skill_sw_monster_spore_shoot" ? 0.30f : 0f;
            if (ratio <= 0f)
            {
                return;
            }

            var maxHp = GetCurrentStats(actor).Hp;
            var before = actor.CurrentHp;
            actor.CurrentHp = Math.Min(maxHp, actor.CurrentHp + Math.Max(1, Round(damage * ratio)));
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(actor),
                BeforeHp = before,
                AfterHp = actor.CurrentHp,
                MaxHp = maxHp,
                Value = actor.CurrentHp - before,
                DisplaySkillId = skillId,
            });
        }

        private float GetMechanicBonusDamage(
            BattleUnit actor,
            BattleUnit target,
            CharacterStats actorStats,
            CharacterStats targetStats,
            SkillRecord skill)
        {
            if (skill == null)
            {
                return 0f;
            }

            var bonus = 0f;
            if (HasMechanic(skill, "TargetMaxHpDamage"))
            {
                bonus += targetStats.Hp * GetMechanicParam(skill, "target_max_hp", skill.TargetType == "AllEnemy" ? 0.02f : 0.04f);
            }

            if (HasMechanic(skill, "SelfMaxHpDamage"))
            {
                var unlockLevel = GetMechanicParam(skill, "self_max_hp_unlock_level", 1f);
                if (GetRuntimeSkillLevel(skill) >= unlockLevel)
                {
                    bonus += actorStats.Hp * GetLeveledMechanicParam(skill, "self_max_hp", GetMechanicParam(skill, "self_max_hp", 0.03f));
                }
            }

            if (HasMechanic(skill, "MissingHpDamage"))
            {
                var missingRatio = 1f - Math.Max(0f, Math.Min(1f, (float)actor.CurrentHp / Math.Max(1, actorStats.Hp)));
                bonus += actorStats.Atk * skill.Power * missingRatio * GetMechanicParam(skill, "missing_hp", 0.75f);
            }

            if (HasMechanic(skill, "DebuffBonusDamage"))
            {
                var debuffCount = CountActiveDebuffs(target);
                bonus += actorStats.Atk * skill.Power * debuffCount * GetMechanicParam(skill, "debuff_bonus", 0.20f);
            }

            if (HasMechanic(skill, "TargetMissingHpDamage"))
            {
                var missingRatio = 1f - Math.Max(0f, Math.Min(1f, (float)target.CurrentHp / Math.Max(1, targetStats.Hp)));
                bonus += actorStats.Atk * skill.Power * missingRatio * GetMechanicParam(skill, "target_missing_hp", 0.50f);
            }

            if (HasMechanic(skill, "TargetHalfHpBonusDamage") && target.CurrentHp * 2 <= targetStats.Hp)
            {
                bonus += actorStats.Atk * skill.Power * GetMechanicParam(skill, "target_half_hp_bonus", 0.50f);
            }

            if (HasMechanic(skill, "TargetStunBonusDamage") && HasDebuff(target, "Stun"))
            {
                bonus += actorStats.Atk * skill.Power * GetMechanicParam(skill, "target_stun_bonus", 0.50f);
            }

            if (HasMechanic(skill, "ControlImmuneBonusDamage") && IsControlImmuneEnemy(target))
            {
                bonus += actorStats.Atk * skill.Power * GetMechanicParam(skill, "control_immune_bonus", 0.50f);
            }

            if (HasMechanic(skill, "SpeedScalingDamage"))
            {
                var speedOverBaseline = Math.Max(0, actorStats.Spd - 100);
                bonus += actorStats.Atk * skill.Power * speedOverBaseline * GetMechanicParam(skill, "speed_damage", 0.003f);
            }

            return bonus;
        }

        private void ApplyMechanicLifesteal(BattleUnit actor, SkillRecord skill, int damage, List<BattleTargetChangeLog> changes)
        {
            if (!HasMechanic(skill, "LifestealDamage") || damage <= 0 || actor == null || !actor.IsAlive)
            {
                return;
            }

            var unlockLevel = GetMechanicParam(skill, "lifesteal_unlock_level", 1f);
            if (GetRuntimeSkillLevel(skill) < unlockLevel)
            {
                return;
            }

            var ratio = GetLeveledMechanicParam(skill, "lifesteal", GetMechanicParam(skill, "lifesteal", 0.30f));
            if (ratio <= 0f)
            {
                return;
            }

            var maxHp = GetCurrentStats(actor).Hp;
            var before = actor.CurrentHp;
            actor.CurrentHp = Math.Min(maxHp, actor.CurrentHp + Math.Max(1, Round(damage * ratio)));
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(actor),
                BeforeHp = before,
                AfterHp = actor.CurrentHp,
                MaxHp = maxHp,
                Value = actor.CurrentHp - before,
                DisplaySkillId = skill.Id,
            });
        }

        private void ApplyMechanicKillExtraTurn(BattleUnit actor, BattleUnit target, SkillRecord skill, int damage, List<BattleTargetChangeLog> changes)
        {
            if (!HasMechanic(skill, "KillExtraTurn") || damage <= 0 || actor == null || target == null || !actor.IsAlive || target.IsAlive)
            {
                return;
            }

            ApplyActionGaugePercent(actor, 1f, changes, skill.Id, "effect_gauge_up_100", "TXT_EFFECT_GAUGE_UP_100_NAME", "Buff");
        }

        private void ApplyMechanicCriticalConditionalEffects(BattleUnit actor, BattleUnit target, SkillRecord skill, bool critical, List<BattleTargetChangeLog> changes)
        {
            if (!critical || actor == null || target == null || !target.IsAlive || !HasMechanic(skill, "CritConditionalEffect"))
            {
                return;
            }

            var effectId = GetMechanicParamText(skill, "crit_conditional_effect", string.Empty);
            if (string.IsNullOrWhiteSpace(effectId))
            {
                return;
            }

            TryApplySkillEffectById(actor, target, skill.Id, effectId, changes);
        }

        private void ApplyMechanicLowestHpAllyHeal(BattleUnit actor, List<BattleUnit> allies, SkillRecord skill, int damage, List<BattleTargetChangeLog> changes)
        {
            if (!HasMechanic(skill, "HealLowestHpAllyAfterDamage") || damage <= 0 || actor == null || !actor.IsAlive)
            {
                return;
            }

            var ratio = GetLeveledMechanicParam(skill, "ally_heal", GetMechanicParam(skill, "ally_heal", 0.14f));
            if (ratio <= 0f)
            {
                return;
            }

            var targets = PickLowestHpUnits(allies, 1);
            if (targets.Count == 0 || targets[0] == null || !targets[0].IsAlive)
            {
                return;
            }

            var target = targets[0];
            var healPower = ratio * GetHealBoostMultiplier(actor, target);
            if (HasControlDebuff(target, "HealBlock"))
            {
                healPower *= 0.5f;
            }

            var maxHp = GetCurrentStats(target).Hp;
            var before = target.CurrentHp;
            target.CurrentHp = Math.Min(maxHp, target.CurrentHp + Math.Max(1, Round(maxHp * healPower)));
            var actualHeal = target.CurrentHp - before;
            if (actualHeal <= 0)
            {
                return;
            }

            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = before,
                AfterHp = target.CurrentHp,
                MaxHp = maxHp,
                Value = actualHeal,
                DisplaySkillId = skill.Id,
            });
        }

        private int CountActiveDebuffs(BattleUnit target)
        {
            var count = 0;
            foreach (var buff in target.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Debuff")
                {
                    count++;
                }
            }

            return count;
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

        private bool PassesSkillEffectCondition(SkillRecord skill, string effectId, BattleUnit actor, BattleUnit target)
        {
            var unlockLevel = GetMechanicParam(skill, "effect_unlock_" + effectId, 1f);
            if (GetRuntimeSkillLevel(skill) < unlockLevel)
            {
                return false;
            }

            var condition = GetMechanicParamText(skill, "effect_condition_" + effectId);
            if (string.IsNullOrWhiteSpace(condition))
            {
                return true;
            }

            if (string.Equals(condition, "ElementAdvantage", StringComparison.Ordinal))
            {
                return IsElementAdvantage(ResolveElement(actor), ResolveElement(target));
            }

            if (string.Equals(condition, "ElementDisadvantage", StringComparison.Ordinal))
            {
                return IsElementAdvantage(ResolveElement(target), ResolveElement(actor));
            }

            if (string.Equals(condition, "ElementNeutral", StringComparison.Ordinal))
            {
                return IsElementNeutral(ResolveElement(actor), ResolveElement(target));
            }

            if (string.Equals(condition, "TargetHasBuff", StringComparison.Ordinal))
            {
                return HasAnyBuff(target);
            }

            if (string.Equals(condition, "TargetNoBuff", StringComparison.Ordinal))
            {
                return !HasAnyBuff(target);
            }

            if (string.Equals(condition, "TargetHasDebuff", StringComparison.Ordinal)
                || string.Equals(condition, "TargetHasHarmfulEffect", StringComparison.Ordinal))
            {
                return CountDebuffs(target) > 0;
            }

            if (string.Equals(condition, "TargetNoDebuff", StringComparison.Ordinal)
                || string.Equals(condition, "TargetNoHarmfulEffect", StringComparison.Ordinal))
            {
                return CountDebuffs(target) <= 0;
            }

            if (string.Equals(condition, "TargetHasSpeedDown", StringComparison.Ordinal))
            {
                return HasDebuff(target, "SpdPercent");
            }

            if (string.Equals(condition, "TargetNoStun", StringComparison.Ordinal))
            {
                return !HasDebuff(target, "Stun");
            }

            if (string.Equals(condition, "TargetHasStun", StringComparison.Ordinal))
            {
                return HasDebuff(target, "Stun");
            }

            if (string.Equals(condition, "TargetHalfHpOrBelow", StringComparison.Ordinal))
            {
                return target.CurrentHp * 2 <= GetCurrentStats(target).Hp;
            }

            if (string.Equals(condition, "TargetFullHp", StringComparison.Ordinal))
            {
                return target.CurrentHp >= GetCurrentStats(target).Hp;
            }

            return true;
        }

        private float? GetLeveledSkillEffectChanceOverride(SkillRecord skill, string effectId, float? defaultValue)
        {
            var schedule = GetMechanicParamText(skill, "effect_chance_level_" + effectId);
            if (string.IsNullOrWhiteSpace(schedule))
            {
                return defaultValue;
            }

            var level = Math.Max(1, Round(GetRuntimeSkillLevel(skill)));
            float? result = defaultValue;
            foreach (var rawItem in schedule.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = rawItem.Split(new[] { ':' }, 2);
                if (parts.Length != 2
                    || !int.TryParse(parts[0].Trim(), out var requiredLevel)
                    || !float.TryParse(parts[1].Trim(), out var chance))
                {
                    continue;
                }

                if (level >= requiredLevel)
                {
                    result = Math.Max(0f, Math.Min(100f, chance)) / 100f;
                }
            }

            return result;
        }

        private void TryTriggerMomentum(BattleUnit target, int damage, List<BattleTargetChangeLog> changes)
        {
            if (damage <= 0 || target == null || !target.IsAlive)
            {
                return;
            }

            var momentum = FindPassiveSkill(target, "PassiveMomentum");
            if (momentum == null)
            {
                return;
            }

            ApplyActionGaugePercent(target, Math.Max(0f, momentum.Power), changes, momentum.Id, null, momentum.NameTextId, "Buff");
        }

        private SkillRecord RollElementMasteryHeal(BattleUnit actor, BattleUnit target)
        {
            if (!IsElementAdvantage(ResolveElement(target), ResolveElement(actor)))
            {
                return null;
            }

            var mastery = FindPassiveSkill(target, "PassiveElementMastery");
            if (mastery == null || mastery.SkillTier != "Advanced")
            {
                return null;
            }

            return random.NextDouble() < 0.30 ? mastery : null;
        }

        private bool TryScheduleGhostRevive(BattleUnit actor, BattleUnit target, CharacterStats targetStats)
        {
            if (target.CurrentHp > 0 || target.GhostReviveBlocked)
            {
                return false;
            }

            var ghost = FindPassiveSkill(target, "PassiveGhost");
            if (ghost == null)
            {
                return false;
            }

            if (FindPassiveSkill(actor, "PassiveExorcism") != null)
            {
                target.GhostReviveBlocked = true;
                return false;
            }

            if (target.GhostReviveRounds > 0)
            {
                return false;
            }

            target.GhostReviveRounds = Math.Max(1, ghost.FlatValue);
            target.GhostReviveHpRatio = Math.Max(0.01f, ghost.Power);
            return true;
        }

        private float GetHealBoostMultiplier(BattleUnit actor, BattleUnit target)
        {
            var boost = FindPassiveSkill(actor, "PassiveHealBoost");
            if (boost == null)
            {
                return 1f;
            }

            var bonus = Math.Max(0f, boost.Power);
            if (boost.SkillTier == "Advanced")
            {
                bonus += GetPercentGapBonus(GetCurrentStats(actor).Spd, GetCurrentStats(target).Spd, 0.10f);
            }

            return 1f + bonus;
        }

        private bool RollInscriptionHealingCritical(BattleUnit actor)
        {
            var scale = Math.Max(0f, GetInscriptionResonanceBonus(actor, "HealingCritRateScale"));
            if (scale <= 0f)
            {
                return false;
            }

            var critRate = Math.Max(0f, GetCurrentStats(actor).CritRate / 100f * scale);
            return random.NextDouble() < Math.Min(1f, critRate);
        }

        private float GetInscriptionHealingCriticalBonus(BattleUnit actor)
        {
            var scale = Math.Max(0f, GetInscriptionResonanceBonus(actor, "HealingCritDamageScale"));
            if (scale <= 0f)
            {
                return 0.5f;
            }

            return Math.Max(0.01f, GetCriticalDamageMultiplier(actor, GetCurrentStats(actor)) * scale);
        }

        private bool HasSneak(BattleUnit actor)
        {
            return FindPassiveSkill(actor, "PassiveSneak") != null;
        }

        private static float GetPercentGapBonus(int selfValue, int otherValue, float cap)
        {
            if (otherValue <= 0 || selfValue <= otherValue)
            {
                return 0f;
            }

            var gapRatio = selfValue / (float)otherValue - 1f;
            return Math.Min(cap, (float)Math.Floor(gapRatio / 0.02f) * 0.01f);
        }

        private void ApplySkillEffects(
            BattleUnit actor,
            List<BattleUnit> targets,
            SkillRecord skill,
            List<BattleTargetChangeLog> changes = null)
        {
            foreach (var rawEffectId in store.SplitIds(skill.EffectIds))
            {
                var parsedEffect = ParseSkillEffectToken(rawEffectId);
                var applyToActor = parsedEffect.ApplyToActor;
                var effectId = parsedEffect.EffectId;
                if (!store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (applyToActor)
                {
                    var conditionTargets = targets != null && targets.Count > 0
                        ? targets
                        : new List<BattleUnit> { actor };
                    var passesCondition = false;
                    foreach (var target in conditionTargets)
                    {
                        if (PassesSkillEffectCondition(skill, effectId, actor, target))
                        {
                            passesCondition = true;
                            break;
                        }
                    }

                    if (!passesCondition)
                    {
                        continue;
                    }

                    if (BlocksHarmfulEffect(actor, effect))
                    {
                        continue;
                    }

                    var chanceOverride = GetLeveledSkillEffectChanceOverride(skill, effectId, parsedEffect.ChanceOverride);
                    if (HasMechanic(skill, "IgnoreResistance")
                        ? !RollSummonersWarSkillEffect(skill.Id, effectId, chanceOverride)
                        : !RollSkillEffect(actor, actor, skill.Id, effectId, chanceOverride, effect.EffectKind == "Debuff", changes))
                    {
                        continue;
                    }

                    if (effect.EffectType == "Cleanse")
                    {
                        ApplyCleanseEffect(actor, changes);
                        continue;
                    }

                    if (effect.EffectType == "DispelBuff")
                    {
                        ApplyDispelBuffEffect(actor, changes);
                        continue;
                    }

                    if (effect.EffectType == "ActionGaugePercent")
                    {
                        ApplyActionGaugeEffect(actor, effect, changes);
                        continue;
                    }

                    if (effect.EffectType == "ReduceCooldown")
                    {
                        ApplyReduceCooldownEffect(actor, effect, changes);
                        continue;
                    }

                    if (effect.EffectType == "TeamUp")
                    {
                        continue;
                    }

                    if (ApplyEffect(actor, actor, skill.Id, effect))
                    {
                        AddEffectChange(changes, actor, effect);
                    }

                    continue;
                }

                foreach (var target in targets)
                {
                    if (!PassesSkillEffectCondition(skill, effectId, actor, target))
                    {
                        continue;
                    }

                    if (BlocksHarmfulEffect(target, effect))
                    {
                        continue;
                    }

                    var chanceOverride = GetLeveledSkillEffectChanceOverride(skill, effectId, parsedEffect.ChanceOverride);
                    if (HasMechanic(skill, "IgnoreResistance")
                        ? !RollSummonersWarSkillEffect(skill.Id, effectId, chanceOverride)
                        : !RollSkillEffect(actor, target, skill.Id, effectId, chanceOverride, effect.EffectKind == "Debuff", changes))
                    {
                        continue;
                    }

                    if (effect.EffectType == "Cleanse")
                    {
                        ApplyCleanseEffect(target, changes);
                        continue;
                    }

                    if (effect.EffectType == "DispelBuff")
                    {
                        ApplyDispelBuffEffect(target, changes);
                        continue;
                    }

                    if (effect.EffectType == "ActionGaugePercent")
                    {
                        ApplyActionGaugeEffect(target, effect, changes);
                        continue;
                    }

                    if (effect.EffectType == "ReduceCooldown")
                    {
                        ApplyReduceCooldownEffect(target, effect, changes);
                        continue;
                    }

                    if (effect.EffectType == "TeamUp")
                    {
                        continue;
                    }

                    if (ApplyEffect(actor, target, skill.Id, effect))
                    {
                        AddEffectChange(changes, target, effect);
                    }
                }
            }
        }

        private struct ParsedSkillEffectToken
        {
            public ParsedSkillEffectToken(bool applyToActor, string effectId, float? chanceOverride)
            {
                ApplyToActor = applyToActor;
                EffectId = effectId;
                ChanceOverride = chanceOverride;
            }

            public bool ApplyToActor { get; }
            public string EffectId { get; }
            public float? ChanceOverride { get; }
        }

        private static ParsedSkillEffectToken ParseSkillEffectToken(string rawEffectId)
        {
            var value = rawEffectId ?? string.Empty;
            var applyToActor = value.StartsWith("self:", StringComparison.Ordinal);
            if (applyToActor)
            {
                value = value.Substring("self:".Length);
            }

            float? chanceOverride = null;
            var chanceSplit = value.IndexOf('@');
            if (chanceSplit >= 0)
            {
                var chanceText = value.Substring(chanceSplit + 1);
                value = value.Substring(0, chanceSplit);
                if (float.TryParse(chanceText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var chance))
                {
                    chanceOverride = Math.Max(0f, Math.Min(1f, chance / 100f));
                }
            }

            return new ParsedSkillEffectToken(applyToActor, value, chanceOverride);
        }

        private void AddEffectChange(List<BattleTargetChangeLog> changes, BattleUnit target, SkillEffectRecord effect)
        {
            if (changes == null || target == null || effect == null)
            {
                return;
            }

            if (effect.EffectKind != "Buff" && effect.EffectKind != "Debuff")
            {
                return;
            }

            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = target.CurrentHp,
                AfterHp = target.CurrentHp,
                MaxHp = GetCurrentStats(target).Hp,
                Value = 0,
                DisplayEffectId = effect.Id,
                DisplayTextId = effect.NameTextId,
                DisplayKind = effect.EffectKind,
                DisplayEvent = "Add",
                DisplayDuration = Math.Max(1, effect.Duration),
                DisplayStacks = IsPoisonEffect(effect.EffectType) ? GetPoisonStackCount(target) : 0,
            });
        }

        private static int GetPoisonStackCount(BattleUnit unit)
        {
            if (unit == null)
            {
                return 0;
            }

            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && IsPoisonEffect(buff.EffectType))
                {
                    return Math.Max(1, buff.StackCount);
                }
            }

            return 0;
        }

        private bool RollSummonersWarSkillEffect(string skillId, string effectId, float? chanceOverride = null)
        {
            var chance = chanceOverride ?? GetSummonersWarSkillEffectChance(skillId, effectId);
            return chance >= 1f || random.NextDouble() < chance;
        }

        private bool RollSkillEffect(BattleUnit actor, BattleUnit target, string skillId, string effectId, float? chanceOverride, bool harmful, List<BattleTargetChangeLog> changes)
        {
            var chance = chanceOverride ?? GetSummonersWarSkillEffectChance(skillId, effectId);
            if (!harmful)
            {
                return chance >= 1f || random.NextDouble() < chance;
            }

            var accuracy = Math.Max(0, GetCurrentStats(actor).Accuracy);
            var resistance = Math.Max(0, GetCurrentStats(target).Resistance);
            if (chance < 1f && random.NextDouble() >= chance)
            {
                return false;
            }

            if (RollPrecision(actor, target, skillId, effectId, harmful))
            {
                AddProfessionTriggerChange(changes, target, skillId, "精准");
                return true;
            }

            var resistChance = Math.Max(0.15f, (resistance - accuracy) / 100f);
            if (random.NextDouble() < Math.Min(1f, resistChance))
            {
                ApplyEffectOverflowGauge(target, resistance - accuracy, changes, "抵抗");
                TryApplyInscriptionResistDamage(actor, target, skillId, changes);
                return false;
            }

            ApplyEffectOverflowGauge(actor, accuracy - resistance, changes, "命中");
            return true;
        }

        private void TryApplyInscriptionResistDamage(BattleUnit actor, BattleUnit target, string sourceSkillId, List<BattleTargetChangeLog> changes)
        {
            if (actor == null || target == null || !actor.IsAlive || !target.IsAlive || actor.InscriptionDebuffResistDamageTriggeredThisAction)
            {
                return;
            }

            var power = Math.Max(0f, GetInscriptionResonanceBonus(actor, "DebuffResistDamagePower"));
            if (power <= 0f)
            {
                return;
            }

            actor.InscriptionDebuffResistDamageTriggeredThisAction = true;
            ApplyInscriptionDirectAttackDamage(actor, target, power, sourceSkillId, changes);
        }

        private bool TryTriggerInscriptionFatalEndure(BattleUnit target)
        {
            if (target == null || target.InscriptionEndureOnFatalUsed || GetInscriptionResonanceBonus(target, "FatalEndureOnce") <= 0f)
            {
                return false;
            }

            target.InscriptionEndureOnFatalUsed = true;
            ApplyOpeningInscriptionBuff(target, "effect_endure_1", "Endure", 1f, 1);
            return true;
        }

        private int ApplyInscriptionDirectAttackDamage(BattleUnit actor, BattleUnit target, float power, string sourceSkillId, List<BattleTargetChangeLog> changes)
        {
            if (actor == null || target == null || !actor.IsAlive || !target.IsAlive || power <= 0f)
            {
                return 0;
            }

            var actorStats = GetCurrentStats(actor);
            var targetStats = GetCurrentStats(target);
            var rawDamage = Math.Max(1f, actorStats.Atk * power);
            rawDamage *= GetElementDamageMultiplier(actor, target);
            rawDamage *= GetFinalDamageTakenMultiplier(target);
            rawDamage *= 1f + GetInscriptionResonanceBonus(target, "FinalDamageTakenPercent");
            rawDamage *= RollFinalDamageVariance();
            var damage = Math.Max(1, Round(rawDamage));
            var before = target.CurrentHp;
            var shieldDamage = ApplyShieldDamage(target, damage);
            var hpDamage = Math.Max(0, damage - shieldDamage);
            var endured = hpDamage > 0 && target.CurrentHp - hpDamage <= 0 && (HasBuff(target, "Endure") || TryTriggerInscriptionFatalEndure(target));
            target.CurrentHp = endured ? 1 : Math.Max(0, target.CurrentHp - hpDamage);
            var actualDamage = before - target.CurrentHp;
            changes?.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = before,
                AfterHp = target.CurrentHp,
                MaxHp = targetStats.Hp,
                Value = actualDamage,
                DisplaySkillId = sourceSkillId,
            });
            return actualDamage;
        }

        private bool RollPrecision(BattleUnit actor, BattleUnit target, string skillId, string effectId, bool harmful)
        {
            if (actor == null || target == null || !harmful || string.IsNullOrWhiteSpace(effectId))
            {
                return false;
            }

            return RuntimeGameRules.HasSupportProfessionEffect(ResolveProfession(actor))
                && random.NextDouble() < ProfessionSpecialTriggerChance;
        }

        private bool RollVitalStrike(BattleUnit actor)
        {
            return actor != null
                && RuntimeGameRules.HasAttackProfessionEffect(ResolveProfession(actor))
                && random.NextDouble() < ProfessionSpecialTriggerChance;
        }

        private void AddProfessionTriggerChange(List<BattleTargetChangeLog> changes, BattleUnit target, string sourceSkillId, string text)
        {
            if (changes == null || target == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            var isTextId = text.StartsWith("TXT_", StringComparison.Ordinal);
            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = target.CurrentHp,
                AfterHp = target.CurrentHp,
                MaxHp = GetCurrentStats(target).Hp,
                Value = 0,
                DisplaySkillId = sourceSkillId,
                DisplayKind = "Buff",
                DisplayTextId = isTextId ? text : null,
                DisplayText = isTextId ? null : text,
            });
        }

        private void ApplyEffectOverflowGauge(BattleUnit unit, int overflowPercent, List<BattleTargetChangeLog> changes, string label)
        {
            if (unit == null || overflowPercent <= 0)
            {
                return;
            }

            var value = overflowPercent * 0.005f;
            ApplyActionGaugePercent(unit, value, changes, null, null, null, "Buff");
        }

        private static float GetSummonersWarSkillEffectChance(string skillId, string effectId)
        {
            if (skillId == "skill_sw_veromos_1" && effectId == "effect_poison_10") return 0.50f;
            if (skillId == "skill_sw_veromos_2" && effectId == "effect_stun_1") return 0.40f;
            if (skillId == "skill_sw_fran_1") return 0.20f;
            if (skillId == "skill_sw_loren_1" && effectId == "effect_spd_down_30") return 0.30f;
            if (skillId == "skill_sw_loren_2" && effectId == "effect_heal_block_1") return 0.60f;
            if (skillId == "skill_sw_belladeon_1" && effectId == "effect_gauge_down_15") return 0.50f;
            if (skillId == "skill_sw_bernard_1" && effectId == "effect_gauge_down_15") return 0.80f;
            if (skillId == "skill_sw_shannon_1" && effectId == "effect_atk_down_30") return 0.75f;
            if (skillId == "skill_sw_shannon_2" && (effectId == "effect_gauge_down_20" || effectId == "effect_gauge_up_20")) return 0.80f;
            if (skillId == "skill_sw_darion_2") return 0.70f;
            if (skillId == "skill_sw_kro_1") return 0.80f;
            if (skillId == "skill_sw_naomi_1" && effectId == "effect_stun_1") return 0.50f;
            if (skillId == "skill_sw_naomi_2" && effectId == "effect_vulnerable_20") return 0.50f;
            if (skillId == "skill_sw_sigmarus_1" && effectId == "effect_stun_1") return 0.18f;
            if (skillId == "skill_sw_raoq_1" && effectId == "effect_def_down_35") return 0.70f;
            if (skillId == "skill_sw_colleen_1" && effectId == "effect_atk_down_30") return 0.70f;
            if (skillId == "skill_sw_colleen_2" && effectId == "effect_vulnerable_20") return 0.30f;
            if (skillId == "skill_sw_mav_1" && effectId == "effect_stun_1") return 0.20f;
            if (skillId == "skill_sw_tyron_1" && effectId == "effect_gauge_down_30") return 0.75f;
            if (skillId == "skill_sw_tyron_2" && effectId == "effect_atk_down_30") return 0.40f;
            if (skillId == "skill_sw_jeanne_1" && effectId == "effect_stun_1") return 0.15f;
            if (skillId == "skill_sw_hwa_1" && effectId == "effect_spd_down_30") return 0.50f;
            if (skillId == "skill_sw_sabrina_1" && effectId == "effect_def_down_35") return 0.50f;
            if (skillId == "skill_sw_sabrina_2" && (effectId == "effect_def_down_35" || effectId == "effect_atk_down_30")) return 0.50f;
            if (skillId == "skill_sw_shaina_2" && effectId == "effect_stun_1") return 0.30f;
            if (skillId == "skill_sw_lushen_1" && effectId == "effect_heal_block_1") return 0.75f;
            if (skillId == "skill_sw_konamiya_1" && effectId == "effect_stun_1") return 0.24f;
            if (skillId == "skill_sw_monster_jump_attack" && effectId == "effect_gauge_down_15") return 0.50f;
            if (skillId == "skill_sw_monster_jump_slam" && effectId == "effect_spd_down_30") return 0.30f;
            if (skillId == "skill_sw_monster_bite" && effectId == "effect_def_down_35") return 0.50f;
            if (skillId == "skill_sw_monster_gust_of_sand" && effectId == "effect_stun_1") return 0.30f;
            if (skillId == "skill_sw_monster_claw_attack" && effectId == "effect_poison_10") return 0.50f;
            if (skillId == "skill_sw_monster_ultrasonic_wave" && effectId == "effect_gauge_down_30") return 0.75f;
            if (skillId == "skill_sw_monster_splinter_attack" && effectId == "effect_stun_1") return 0.15f;
            if (skillId == "skill_sw_monster_sacred_water" && effectId == "effect_atk_down_30") return 0.20f;
            if (skillId == "skill_sw_monster_crushing_rocks" && effectId == "effect_def_down_35") return 0.30f;
            if (skillId == "skill_sw_monster_bully" && effectId == "effect_atk_down_30") return 0.50f;
            if (skillId == "skill_sw_monster_slashing_air" && effectId == "effect_atk_down_30") return 0.50f;
            if (skillId == "skill_sw_monster_spinning_slash" && effectId == "effect_heal_block_1") return 0.50f;
            return 1f;
        }

        private void ApplyActionGaugeEffect(BattleUnit target, SkillEffectRecord effect, List<BattleTargetChangeLog> changes)
        {
            ApplyActionGaugePercent(target, effect.Value, changes, null, effect.Id, effect.NameTextId, effect.EffectKind);
        }

        private void ApplyTeamActionGaugePercent(
            BattleUnit source,
            float value,
            List<BattleTargetChangeLog> changes,
            string displaySkillId,
            string displayEffectId,
            string displayTextId,
            string displayKind)
        {
            foreach (var ally in GetAlliesForUnit(source))
            {
                ApplyActionGaugePercent(ally, value, changes, displaySkillId, displayEffectId, displayTextId, displayKind);
            }
        }

        private void ApplyActionGaugePercent(
            BattleUnit target,
            float value,
            List<BattleTargetChangeLog> changes,
            string displaySkillId,
            string displayEffectId,
            string displayTextId,
            string displayKind)
        {
            if (target == null || !target.IsAlive)
            {
                return;
            }

            if (value < 0f && displayKind == "Debuff" && IsControlImmuneEnemy(target))
            {
                return;
            }

            target.ActionGauge = Math.Max(0f, Math.Min(ActionGaugeThreshold, target.ActionGauge + ActionGaugeThreshold * value));
            changes?.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = target.CurrentHp,
                AfterHp = target.CurrentHp,
                MaxHp = GetCurrentStats(target).Hp,
                Value = Round(value * 100f),
                DisplaySkillId = displaySkillId,
                DisplayEffectId = displayEffectId,
                DisplayTextId = displayTextId,
                DisplayKind = displayKind,
                DisplayEvent = "Gauge",
            });
        }

        private void ApplyReduceCooldownEffect(BattleUnit target, SkillEffectRecord effect, List<BattleTargetChangeLog> changes)
        {
            if (target == null || target.Cooldowns == null)
            {
                return;
            }

            var amount = Math.Max(1, Round(Math.Abs(effect.Value)));
            var keys = new List<string>(target.Cooldowns.Keys);
            var reduced = 0;
            foreach (var key in keys)
            {
                var before = target.Cooldowns[key];
                target.Cooldowns[key] = Math.Max(0, before - amount);
                if (target.Cooldowns[key] != before)
                {
                    reduced++;
                }
            }

            if (reduced <= 0)
            {
                return;
            }

            changes?.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = target.CurrentHp,
                AfterHp = target.CurrentHp,
                MaxHp = GetCurrentStats(target).Hp,
                Value = -amount,
                DisplayEffectId = effect.Id,
                DisplayTextId = effect.NameTextId,
                DisplayKind = effect.EffectKind,
                DisplayEvent = "Cooldown",
            });
        }

        private void TryTriggerBossPhaseEffects(int round, BattleUnit unit, List<BattleActionLog> logs)
        {
            if (unit.Side != BattleSide.Enemy
                || unit.BossPhaseTriggered
                || unit.Character.EnemyType != "首领"
                || logs == null)
            {
                return;
            }

            var maxHp = Math.Max(1, GetCurrentStats(unit).Hp);
            if (unit.CurrentHp * 2 > maxHp)
            {
                return;
            }

            unit.BossPhaseTriggered = true;
            var changes = new List<BattleTargetChangeLog>();
            TryApplyBossPhaseEffect(unit, "effect_boss_buff_lock", changes);
            if (changes.Count > 0)
            {
                logs.Add(CreateLog(round, unit, "boss_phase_shift", "State", new List<BattleUnit> { unit }, 0, changes));
            }
        }

        private void TryApplyBossPhaseEffect(BattleUnit unit, string effectId, List<BattleTargetChangeLog> changes)
        {
            if (!store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
            {
                return;
            }

            if (ApplyEffect(unit, unit, "boss_phase_shift", effect))
            {
                AddEffectChange(changes, unit, effect);
            }
        }

        private bool HasSkill(BattleUnit unit, string skillId)
        {
            foreach (var skill in GetSkills(unit))
            {
                if (skill.Id == skillId)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyCleanseEffect(BattleUnit target, List<BattleTargetChangeLog> changes)
        {
            if (!RemoveOneDebuff(target, out var removedBuff))
            {
                return;
            }

            changes?.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = target.CurrentHp,
                AfterHp = target.CurrentHp,
                MaxHp = GetCurrentStats(target).Hp,
                Value = 0,
                DisplaySkillId = removedBuff.SourceSkillId,
                DisplayEffectId = removedBuff.EffectId,
                DisplayKind = removedBuff.EffectKind,
                DisplayEvent = "Remove",
                DisplayText = "净化",
            });
        }

        private void ApplyDispelBuffEffect(BattleUnit target, List<BattleTargetChangeLog> changes)
        {
            if (!RemoveOneBuff(target, out var removedBuff))
            {
                return;
            }

            changes?.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(target),
                BeforeHp = target.CurrentHp,
                AfterHp = target.CurrentHp,
                MaxHp = GetCurrentStats(target).Hp,
                Value = 0,
                DisplaySkillId = removedBuff.SourceSkillId,
                DisplayEffectId = removedBuff.EffectId,
                DisplayKind = removedBuff.EffectKind,
                DisplayEvent = "Remove",
                DisplayText = "驱散",
            });
        }

        private bool ApplyEffect(BattleUnit actor, BattleUnit target, string sourceSkillId, SkillEffectRecord effect)
        {
            if (effect.EffectType == "Cleanse")
            {
                return false;
            }

            if (effect.EffectType == "DispelBuff")
            {
                return false;
            }

            if (effect.EffectType == "ActionGaugePercent")
            {
                return false;
            }

            if (effect.EffectKind == "Debuff" && (HasBuff(target, "Immunity") || HasBuff(target, "Invincible")))
            {
                return false;
            }

            if (effect.EffectKind == "Buff" && HasControlDebuff(target, "BuffBlock"))
            {
                return false;
            }

            if (effect.EffectKind == "Debuff" && IsControlImmuneEnemy(target) && (IsControlEffect(effect.EffectType) || IsPoisonEffect(effect.EffectType)))
            {
                return false;
            }

            var duration = ResolveEffectDuration(sourceSkillId, effect);
            if (IsPoisonEffect(effect.EffectType))
            {
                return ApplyPoisonEffect(target, sourceSkillId, effect);
            }

            if (effect.EffectType == "ShieldHp")
            {
                return ApplyShieldHpEffect(target, sourceSkillId, effect, duration);
            }

            for (var i = 0; i < target.Buffs.Count; i++)
            {
                if (!IsSameEffect(target.Buffs[i], effect))
                {
                    continue;
                }

                if (duration > target.Buffs[i].RemainingRounds)
                {
                    target.Buffs[i].RemainingRounds = duration;
                    target.Buffs[i].SourceSkillId = sourceSkillId;
                    target.Buffs[i].EffectId = effect.Id;
                }

                return true;
            }

            target.Buffs.Add(new BattleBuff
            {
                SourceSkillId = sourceSkillId,
                EffectId = effect.Id,
                EffectKind = effect.EffectKind,
                EffectType = effect.EffectType,
                Value = effect.Value,
                RemainingRounds = duration,
                StackCount = 1,
            });

            return true;
        }

        private static bool BlocksHarmfulEffect(BattleUnit target, SkillEffectRecord effect)
        {
            if (target == null || effect == null || effect.EffectKind != "Debuff")
            {
                return false;
            }

            if (HasBuff(target, "Immunity") || HasBuff(target, "Invincible"))
            {
                return true;
            }

            return IsControlImmuneEnemy(target)
                && (IsControlEffect(effect.EffectType)
                    || IsPoisonEffect(effect.EffectType)
                    || effect.EffectType == "ActionGaugePercent");
        }

        private static bool IsSameEffect(BattleBuff buff, SkillEffectRecord effect)
        {
            if (buff == null || effect == null || buff.RemainingRounds <= 0)
            {
                return false;
            }

            if (effect.EffectType == "ShieldHp")
            {
                return buff.EffectKind == effect.EffectKind && buff.EffectType == effect.EffectType;
            }

            return buff.EffectKind == effect.EffectKind
                && buff.EffectType == effect.EffectType
                && Math.Abs(buff.Value - effect.Value) < 0.0001f;
        }

        private static bool ApplyShieldHpEffect(BattleUnit target, string sourceSkillId, SkillEffectRecord effect, int duration)
        {
            var shieldValue = Math.Max(1, Round(target.BaseFinalStats.Hp * Math.Max(0f, effect.Value)));
            for (var i = 0; i < target.Buffs.Count; i++)
            {
                var buff = target.Buffs[i];
                if (buff == null || buff.RemainingRounds <= 0 || buff.EffectKind != effect.EffectKind || buff.EffectType != "ShieldHp")
                {
                    continue;
                }

                if (shieldValue > Round(buff.Value))
                {
                    buff.SourceSkillId = sourceSkillId;
                    buff.EffectId = effect.Id;
                    buff.Value = shieldValue;
                    buff.RemainingRounds = duration;
                }
                else if (duration > buff.RemainingRounds)
                {
                    buff.RemainingRounds = duration;
                }

                return true;
            }

            target.Buffs.Add(new BattleBuff
            {
                SourceSkillId = sourceSkillId,
                EffectId = effect.Id,
                EffectKind = effect.EffectKind,
                EffectType = effect.EffectType,
                Value = shieldValue,
                RemainingRounds = duration,
                StackCount = 1,
            });

            return true;
        }

        private static bool IsPoisonEffect(string effectType)
        {
            return effectType == "PoisonPercent" || effectType == "BleedPercent";
        }

        private int ResolveEffectDuration(string sourceSkillId, SkillEffectRecord effect)
        {
            if (!string.IsNullOrWhiteSpace(sourceSkillId)
                && store.SkillById.TryGetValue(sourceSkillId, out var skill)
                && skill.Duration > 0)
            {
                return skill.Duration;
            }

            return Math.Max(1, effect == null ? 1 : effect.Duration);
        }

        private static bool IsControlImmuneEnemy(BattleUnit target)
        {
            if (target == null || target.Character == null)
            {
                return false;
            }

            return target.Character.EnemyType == "首领" || target.Character.EnemyType == "精英";
        }

        private static bool ApplyPoisonEffect(BattleUnit target, string sourceSkillId, SkillEffectRecord effect)
        {
            for (var i = 0; i < target.Buffs.Count; i++)
            {
                if (!IsPoisonEffect(target.Buffs[i].EffectType))
                {
                    continue;
                }

                target.Buffs[i].SourceSkillId = sourceSkillId;
                target.Buffs[i].EffectId = effect.Id;
                target.Buffs[i].EffectKind = effect.EffectKind;
                target.Buffs[i].EffectType = effect.EffectType;
                target.Buffs[i].Value = effect.Value;
                target.Buffs[i].RemainingRounds = Math.Max(1, target.Buffs[i].RemainingRounds);
                target.Buffs[i].StackCount = Math.Min(9, Math.Max(1, target.Buffs[i].StackCount) + 1);
                return true;
            }

            target.Buffs.Add(new BattleBuff
            {
                SourceSkillId = sourceSkillId,
                EffectId = effect.Id,
                EffectKind = effect.EffectKind,
                EffectType = effect.EffectType,
                Value = effect.Value,
                RemainingRounds = 1,
                StackCount = 1,
            });

            return true;
        }

        private bool RemoveOneDebuff(BattleUnit target, out BattleBuff removedBuff)
        {
            for (var i = 0; i < target.Buffs.Count; i++)
            {
                if (target.Buffs[i].EffectKind == "Debuff"
                    && !IsControlEffect(target.Buffs[i].EffectType)
                    && IsDispellableEffect(target.Buffs[i].EffectId))
                {
                    removedBuff = target.Buffs[i];
                    target.Buffs.RemoveAt(i);
                    return true;
                }
            }

            removedBuff = null;
            return false;
        }

        private bool RemoveOneBuff(BattleUnit target, out BattleBuff removedBuff)
        {
            for (var i = 0; i < target.Buffs.Count; i++)
            {
                if (target.Buffs[i].EffectKind == "Buff" && IsDispellableEffect(target.Buffs[i].EffectId))
                {
                    removedBuff = target.Buffs[i];
                    target.Buffs.RemoveAt(i);
                    return true;
                }
            }

            removedBuff = null;
            return false;
        }

        private float GetFinalDamageTakenMultiplier(BattleUnit target)
        {
            var multiplier = 1f;
            foreach (var buff in target.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectType == "FinalDamageTakenPercent")
                {
                    multiplier *= 1f + buff.Value;
                }
                else if (buff.RemainingRounds > 0 && buff.EffectType == "Guard")
                {
                    multiplier *= 1f - Math.Max(0f, buff.Value);
                }
                else if (buff.RemainingRounds > 0 && buff.EffectType == "BossLayerGuard")
                {
                    multiplier *= 0.85f;
                }
            }

            return Math.Max(0.1f, multiplier);
        }

        private float GetLevelSuppressionDamageMultiplier(BattleUnit actor, BattleUnit target)
        {
            return 1f;
        }

        private float GetActiveChanceBonus(BattleUnit actor)
        {
            var bonus = 0f;
            foreach (var buff in actor.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectType == "BossBuffLock")
                {
                    bonus += 0.15f;
                }
            }

            return Math.Max(-0.9f, bonus);
        }

        private int GetTagChanceBonus(BattleUnit actor, SkillRecord skill, List<BattleUnit> allies, List<BattleUnit> opponents)
        {
            return 0;
        }

        private void ApplyTagSuppressions(BattleUnit actor, SkillRecord skill, List<BattleUnit> allies, List<BattleUnit> opponents)
        {
        }

        private static bool IsTagSuppressed(BattleUnit actor, string tag)
        {
            return actor.TagSuppressActions.TryGetValue(tag, out var remaining) && remaining > 0;
        }

        private static void TickTagSuppressions(BattleUnit actor)
        {
            if (actor.TagSuppressActions.Count == 0)
            {
                return;
            }

            var keys = new List<string>(actor.TagSuppressActions.Keys);
            foreach (var key in keys)
            {
                actor.TagSuppressActions[key]--;
                if (actor.TagSuppressActions[key] <= 0)
                {
                    actor.TagSuppressActions.Remove(key);
                }
            }
        }

        private bool IsTriggerConditionMet(string conditionType, List<BattleUnit> allies, List<BattleUnit> opponents)
        {
            if (conditionType == "EnemyHasBuff")
            {
                foreach (var unit in AliveUnits(opponents))
                {
                    if (HasDispellableBuff(unit))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (conditionType == "EnemyHasShield")
            {
                foreach (var unit in AliveUnits(opponents))
                {
                    if (HasShieldLikeBuff(unit))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (conditionType == "AllyHasDebuff")
            {
                foreach (var unit in AliveUnits(allies))
                {
                    if (HasDispellableDebuff(unit))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (conditionType == "AllyControlled")
            {
                foreach (var unit in AliveUnits(allies))
                {
                    if (HasControlDebuff(unit, "Stun") || HasControlDebuff(unit, "SkillBlock"))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (conditionType == "EnemyLowHp")
            {
                foreach (var unit in AliveUnits(opponents))
                {
                    if (unit.CurrentHp <= GetCurrentStats(unit).Hp * 0.35f)
                    {
                        return true;
                    }
                }
            }

            if (conditionType == "EnemyGaugeHigh")
            {
                foreach (var unit in AliveUnits(opponents))
                {
                    if (unit.ActionGauge >= ActionGaugeThreshold * 0.70f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool HasDispellableBuff(BattleUnit unit)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Buff" && IsDispellableEffect(buff.EffectId))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasDispellableDebuff(BattleUnit unit)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Debuff" && IsDispellableEffect(buff.EffectId))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasTag(string tags, string expectedTag)
        {
            if (string.IsNullOrWhiteSpace(tags) || string.IsNullOrWhiteSpace(expectedTag))
            {
                return false;
            }

            var raw = tags.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var tag in raw)
            {
                if (tag.Trim() == expectedTag)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryCleanseControlDebuff(BattleUnit unit, List<BattleTargetChangeLog> changes)
        {
            var cleanse = FindPassiveSkill(unit, "PassiveControlCleanse");
            if (cleanse == null)
            {
                return;
            }

            for (var i = 0; i < unit.Buffs.Count; i++)
            {
                if (unit.Buffs[i].EffectKind != "Debuff" || !IsControlEffect(unit.Buffs[i].EffectType))
                {
                    continue;
                }

                var removedBuff = unit.Buffs[i];
                unit.Buffs.RemoveAt(i);
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(unit),
                    BeforeHp = unit.CurrentHp,
                    AfterHp = unit.CurrentHp,
                    MaxHp = GetCurrentStats(unit).Hp,
                    Value = 0,
                    DisplaySkillId = cleanse.Id,
                    DisplayEffectId = removedBuff.EffectId,
                    DisplayKind = removedBuff.EffectKind,
                    DisplayEvent = "Remove",
                    DisplayText = "解控",
                });
                return;
            }
        }

        private static bool IsControlEffect(string effectType)
        {
            return effectType == "Stun" || effectType == "SkillBlock" || effectType == "HealBlock";
        }

        private bool IsDispellableEffect(string effectId)
        {
            if (string.IsNullOrWhiteSpace(effectId))
            {
                return true;
            }

            return !store.SkillEffectById.TryGetValue(effectId, out var effect)
                || effect.DispelType != "Undispellable";
        }

        private static bool HasControlDebuff(BattleUnit unit, string effectType)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Debuff" && buff.EffectType == effectType)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasDebuff(BattleUnit unit, string effectType)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Debuff" && buff.EffectType == effectType)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasBuff(BattleUnit unit, string effectType)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Buff" && buff.EffectType == effectType)
                {
                    return true;
                }
            }

            return false;
        }

        private static string FindActiveEffectId(BattleUnit unit, string effectType)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Buff" && buff.EffectType == effectType)
                {
                    return buff.EffectId;
                }
            }

            return string.Empty;
        }

        private static bool HasAnyBuff(BattleUnit unit)
        {
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Buff")
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountDebuffs(BattleUnit unit)
        {
            var count = 0;
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectKind == "Debuff")
                {
                    count++;
                }
            }

            return count;
        }

        private List<BattleActionLog> ApplyActionStartEffects(int round, BattleUnit unit)
        {
            var logs = new List<BattleActionLog>();
            var changes = new List<BattleTargetChangeLog>();
            TryCleanseControlDebuff(unit, changes);
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds <= 0)
                {
                    continue;
                }

                if (buff.EffectType == "RegenPercent")
                {
                    var maxHp = GetCurrentStats(unit).Hp;
                    var before = unit.CurrentHp;
                    unit.CurrentHp = Math.Min(maxHp, unit.CurrentHp + Math.Max(1, Round(maxHp * buff.Value)));
                    changes.Add(new BattleTargetChangeLog
                    {
                        TargetId = GetUnitId(unit),
                        BeforeHp = before,
                        AfterHp = unit.CurrentHp,
                        MaxHp = maxHp,
                        Value = unit.CurrentHp - before,
                        DisplaySkillId = buff.SourceSkillId,
                    });
                }
                else if (IsPoisonEffect(buff.EffectType) && unit.Character.EnemyType != "首领")
                {
                    var maxHp = GetCurrentStats(unit).Hp;
                    var stackCount = Math.Max(1, buff.StackCount);
                    var consumedStacks = Math.Max(1, stackCount / 3);
                    var ratio = unit.Character.EnemyType == "精英" ? buff.Value * 0.5f : buff.Value;
                    var before = unit.CurrentHp;
                    if (!HasBuff(unit, "Invincible"))
                    {
                        unit.CurrentHp = Math.Max(1, unit.CurrentHp - Math.Max(1, Round(maxHp * ratio * consumedStacks)));
                    }

                    buff.StackCount = Math.Max(0, stackCount - consumedStacks);
                    buff.RemainingRounds = buff.StackCount > 0 ? 1 : 0;
                    changes.Add(new BattleTargetChangeLog
                    {
                        TargetId = GetUnitId(unit),
                        BeforeHp = before,
                        AfterHp = unit.CurrentHp,
                        MaxHp = maxHp,
                        Value = before - unit.CurrentHp,
                        DisplaySkillId = buff.SourceSkillId,
                        DisplayEffectId = buff.EffectId,
                        DisplayTextId = "TXT_EFFECT_POISON_10_NAME",
                        DisplayKind = buff.EffectKind,
                        DisplayEvent = buff.StackCount > 0 ? "Add" : "Remove",
                        DisplayStacks = buff.StackCount,
                    });
                }
                else if (buff.EffectType == "BossSummonCountdown" && buff.RemainingRounds <= 1)
                {
                    var maxHp = GetCurrentStats(unit).Hp;
                    var before = unit.CurrentHp;
                    if (!HasBuff(unit, "Invincible"))
                    {
                        unit.CurrentHp = Math.Max(1, unit.CurrentHp - Math.Max(1, Round(maxHp * 0.18f)));
                    }

                    buff.RemainingRounds = 0;
                    changes.Add(new BattleTargetChangeLog
                    {
                        TargetId = GetUnitId(unit),
                        BeforeHp = before,
                        AfterHp = unit.CurrentHp,
                        MaxHp = maxHp,
                        Value = before - unit.CurrentHp,
                        DisplaySkillId = buff.SourceSkillId,
                        DisplayEffectId = buff.EffectId,
                        DisplayKind = buff.EffectKind,
                        DisplayEvent = "Remove",
                        DisplayText = "召唤压迫",
                    });
                }
            }

            unit.Buffs.RemoveAll(buff => buff.RemainingRounds <= 0);

            if (changes.Count > 0)
            {
                logs.Add(CreateLog(round, unit, "status_tick", "Status", new List<BattleUnit> { unit }, 0, changes));
            }

            return logs;
        }

        private void TryAddActionStartPassiveHealLog(int round, BattleUnit actor, List<BattleUnit> allies, List<BattleActionLog> logs)
        {
            if (actor == null || !actor.IsAlive || allies == null || logs == null)
            {
                return;
            }

            var passive = FindPassiveSkill(actor, "PassiveHealBoost");
            if (passive == null)
            {
                return;
            }

            var targets = PickLowestHpUnits(allies, 1);
            if (targets.Count == 0 || targets[0] == null || !targets[0].IsAlive)
            {
                return;
            }

            var target = targets[0];
            var changes = new List<BattleTargetChangeLog>();
            for (var i = 0; i < 2; i++)
            {
                if (!RemoveOneDebuff(target, out var removedBuff))
                {
                    break;
                }

                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = target.CurrentHp,
                    AfterHp = target.CurrentHp,
                    MaxHp = GetCurrentStats(target).Hp,
                    Value = 0,
                    DisplaySkillId = passive.Id,
                    DisplayEffectId = removedBuff.EffectId,
                    DisplayKind = removedBuff.EffectKind,
                    DisplayEvent = "Remove",
                    DisplayText = "净化",
                });
            }

            var healRatio = GetLeveledMechanicParam(passive, "ally_heal", GetMechanicParam(passive, "ally_heal", 0.15f));
            if (healRatio > 0f && !HasControlDebuff(target, "HealBlock"))
            {
                var maxHp = GetCurrentStats(target).Hp;
                var before = target.CurrentHp;
                target.CurrentHp = Math.Min(maxHp, target.CurrentHp + Math.Max(1, Round(maxHp * healRatio)));
                var actualHeal = target.CurrentHp - before;
                if (actualHeal > 0)
                {
                    changes.Add(new BattleTargetChangeLog
                    {
                        TargetId = GetUnitId(target),
                        BeforeHp = before,
                        AfterHp = target.CurrentHp,
                        MaxHp = maxHp,
                        Value = actualHeal,
                        DisplaySkillId = passive.Id,
                    });
                }
            }

            if (changes.Count > 0)
            {
                logs.Add(CreateLog(round, actor, passive.Id, "Passive", new List<BattleUnit> { target }, 0, changes));
            }
        }

        private void TryAddDarkMagePainLog(int round, BattleUnit actor, List<BattleUnit> opponents, List<BattleActionLog> logs)
        {
            if (actor == null || !actor.IsAlive || opponents == null || logs == null)
            {
                return;
            }

            var passive = FindPassiveSkill(actor, "PassiveSwDarkMagePain");
            if (passive == null)
            {
                return;
            }

            var changes = new List<BattleTargetChangeLog>();
            var affected = new List<BattleUnit>();
            var candidateEffectIds = new[] { "effect_spd_down_30", "effect_heal_block_1", "effect_glancing_1", "effect_buff_block_2" };
            foreach (var target in opponents)
            {
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                foreach (var effectId in candidateEffectIds)
                {
                    if (!store.SkillEffectById.TryGetValue(effectId, out var effect) || HasActiveEffect(target, effectId))
                    {
                        continue;
                    }

                    if (ApplyEffect(actor, target, passive.Id, effect))
                    {
                        AddEffectChange(changes, target, effect);
                        affected.Add(target);
                    }

                    break;
                }
            }

            if (changes.Count > 0)
            {
                logs.Add(CreateLog(round, actor, passive.Id, "Passive", affected, 0, changes));
            }
        }

        private void TryAddLightMermaidMistsHealLog(int round, BattleUnit actor, List<BattleUnit> allies, List<BattleActionLog> logs)
        {
            if (actor == null || !actor.IsAlive || allies == null || logs == null)
            {
                return;
            }

            var passive = FindPassiveSkill(actor, "PassiveSwLightMermaidMists");
            if (passive == null)
            {
                return;
            }

            var targets = PickLowestHpUnits(allies, 1);
            if (targets.Count == 0 || targets[0] == null || !targets[0].IsAlive)
            {
                return;
            }

            var target = targets[0];
            var maxHp = GetCurrentStats(target).Hp;
            if (target.CurrentHp >= maxHp)
            {
                return;
            }

            var before = target.CurrentHp;
            var healRatio = Math.Max(0f, passive.FlatValue) / 100f;
            target.CurrentHp = Math.Min(maxHp, target.CurrentHp + Math.Max(1, Round(maxHp * healRatio)));
            var changes = new List<BattleTargetChangeLog>
            {
                new BattleTargetChangeLog
                {
                    TargetId = GetUnitId(target),
                    BeforeHp = before,
                    AfterHp = target.CurrentHp,
                    MaxHp = maxHp,
                    Value = target.CurrentHp - before,
                    DisplaySkillId = passive.Id,
                }
            };
            logs.Add(CreateLog(round, actor, passive.Id, "Passive", new List<BattleUnit> { target }, 0, changes));
        }

        private bool RollBossControlMarkSkip(BattleUnit unit, out BattleBuff controlMark)
        {
            controlMark = null;
            foreach (var buff in unit.Buffs)
            {
                if (buff.RemainingRounds > 0 && buff.EffectType == "BossControlMark")
                {
                    controlMark = buff;
                    break;
                }
            }

            return controlMark != null && random.NextDouble() < 0.35;
        }

        private int CalculateBuffValue(BattleUnit target, SkillRecord skill)
        {
            var stats = target.BaseFinalStats;
            if (skill.BuffStat == "Atk")
            {
                return Math.Max(1, Round(stats.Atk * skill.Power + skill.FlatValue));
            }

            if (skill.BuffStat == "Spd")
            {
                return Math.Max(1, Round(stats.Spd * skill.Power + skill.FlatValue));
            }

            if (skill.BuffStat == "Hp")
            {
                return Math.Max(1, Round(stats.Hp * skill.Power + skill.FlatValue));
            }

            return 0;
        }

        private BattleUnit PickNextTimelineActor(List<BattleUnit> units)
        {
            while (HasAlive(units))
            {
                BattleUnit best = null;
                foreach (var unit in units)
                {
                    if (!unit.IsAlive || unit.ActionGauge < ActionGaugeThreshold)
                    {
                        continue;
                    }

                    if (best == null || CompareTimelinePriority(unit, best) < 0)
                    {
                        best = unit;
                    }
                }

                if (best != null)
                {
                    return best;
                }

                foreach (var unit in units)
                {
                    if (!unit.IsAlive)
                    {
                        continue;
                    }

                    unit.ActionGauge += Math.Max(1, GetCurrentStats(unit).Spd);
                }
            }

            return null;
        }

        private void TryTriggerInscriptionViolent(BattleUnit actor)
        {
            if (actor == null || !actor.IsAlive)
            {
                return;
            }

            var chance = Math.Max(0f, Math.Min(1f, GetInscriptionResonanceBonus(actor, "ExtraTurnChance")));
            if (chance <= 0f || random.NextDouble() >= chance)
            {
                return;
            }

            actor.ActionGauge = Math.Max(actor.ActionGauge, ActionGaugeThreshold);
        }

        private int CompareTimelinePriority(BattleUnit left, BattleUnit right)
        {
            var gaugeCompare = right.ActionGauge.CompareTo(left.ActionGauge);
            if (gaugeCompare != 0)
            {
                return gaugeCompare;
            }

            var speedCompare = GetCurrentStats(right).Spd.CompareTo(GetCurrentStats(left).Spd);
            if (speedCompare != 0)
            {
                return speedCompare;
            }

            return string.CompareOrdinal(left.Character.InstanceId, right.Character.InstanceId);
        }

        private static bool IsTimelineRoundComplete(List<BattleUnit> units, HashSet<string> actedThisRound)
        {
            foreach (var unit in units)
            {
                if (unit.IsAlive && !actedThisRound.Contains(GetUnitId(unit)))
                {
                    return false;
                }
            }

            return actedThisRound.Count > 0;
        }

        private static void SetCooldown(BattleUnit actor, SkillRecord skill)
        {
            actor.Cooldowns[skill.Id] = Math.Max(0, skill.Cooldown);
        }

        private void TickRound(int round, List<BattleUnit> units, List<BattleActionLog> logs)
        {
            foreach (var unit in units)
            {
                var keys = new List<string>(unit.Cooldowns.Keys);
                foreach (var key in keys)
                {
                    unit.Cooldowns[key] = Math.Max(0, unit.Cooldowns[key] - 1);
                }

                var changes = new List<BattleTargetChangeLog>();
                foreach (var buff in unit.Buffs)
                {
                    if (IsPoisonEffect(buff.EffectType))
                    {
                        continue;
                    }

                    buff.RemainingRounds--;
                    if (buff.RemainingRounds <= 0)
                    {
                        AddExpiredEffectChange(changes, unit, buff);
                    }
                }

                unit.Buffs.RemoveAll(buff => buff.RemainingRounds <= 0);
                if (changes.Count > 0)
                {
                    logs.Add(CreateLog(round, unit, "status_expire", "State", new List<BattleUnit> { unit }, 0, changes));
                }

                unit.CurrentHp = Math.Min(unit.CurrentHp, unit.BaseFinalStats.Hp);
            }
        }

        private void TickGhostRevivesForAction(int round, List<BattleUnit> units, List<BattleActionLog> logs)
        {
            foreach (var unit in units)
            {
                if (unit.IsAlive || unit.GhostReviveRounds <= 0 || unit.GhostReviveBlocked)
                {
                    continue;
                }

                unit.GhostReviveRounds--;
                if (unit.GhostReviveRounds <= 0)
                {
                    var before = unit.CurrentHp;
                    unit.CurrentHp = Math.Max(1, Round(GetCurrentStats(unit).Hp * unit.GhostReviveHpRatio));
                    logs.Add(CreateLog(
                        round,
                        unit,
                        "ghost_revive",
                        "State",
                        new List<BattleUnit> { unit },
                        0,
                        new List<BattleTargetChangeLog>
                        {
                            new BattleTargetChangeLog
                            {
                                TargetId = GetUnitId(unit),
                                BeforeHp = before,
                                AfterHp = unit.CurrentHp,
                                MaxHp = GetCurrentStats(unit).Hp,
                                Value = unit.CurrentHp - before,
                                DisplaySkillId = FindPassiveSkill(unit, "PassiveGhost")?.Id,
                                DisplayText = "复活",
                                DisplayKind = "Buff",
                                DisplayEvent = "GhostRevive",
                            },
                        }));
                }
                else
                {
                    logs.Add(CreateLog(
                        round,
                        unit,
                        "ghost_tick",
                        "State",
                        new List<BattleUnit> { unit },
                        0,
                        new List<BattleTargetChangeLog> { CreateGhostReviveChange(unit, "GhostTick", unit.GhostReviveRounds) }));
                }
            }
        }

        private BattleTargetChangeLog CreateGhostReviveChange(BattleUnit unit, string displayEvent, int duration)
        {
            return new BattleTargetChangeLog
            {
                TargetId = GetUnitId(unit),
                BeforeHp = unit.CurrentHp,
                AfterHp = unit.CurrentHp,
                MaxHp = GetCurrentStats(unit).Hp,
                Value = 0,
                DisplaySkillId = FindPassiveSkill(unit, "PassiveGhost")?.Id,
                DisplayEffectId = "ghost_revive",
                DisplayKind = "Buff",
                DisplayEvent = displayEvent,
                DisplayDuration = Math.Max(0, duration),
                DisplayText = "复活" + Math.Max(0, duration),
            };
        }

        private void AddExpiredEffectChange(List<BattleTargetChangeLog> changes, BattleUnit unit, BattleBuff buff)
        {
            if (changes == null || unit == null || buff == null)
            {
                return;
            }

            changes.Add(new BattleTargetChangeLog
            {
                TargetId = GetUnitId(unit),
                BeforeHp = unit.CurrentHp,
                AfterHp = unit.CurrentHp,
                MaxHp = GetCurrentStats(unit).Hp,
                Value = 0,
                DisplayEffectId = buff.EffectId,
                DisplayKind = buff.EffectKind,
                DisplayEvent = "Remove",
            });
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

        private static int Round(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        private static float Clamp01(float value)
        {
            if (value <= 0f)
            {
                return 0f;
            }

            return value >= 1f ? 1f : value;
        }
    }
}



