using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const string BattleFloatingBlockTextId = "TXT_BATTLE_FLOATING_BLOCK";
        private const string BattleFloatingActionGaugeTextId = "TXT_UI_ACTION_GAUGE";
        private const float TriggeredSkillIconToastSize = 96f;

        private IEnumerator AnimateBattle(BattleResult battle)
        {
            EnsureActiveBattleViews(battle);
            if (battle == null || battle.Logs.Count == 0)
            {
                var wait = 0f;
                while (wait < 0.6f)
                {
                    var delta = GetBattlePlaybackDelta(Time.deltaTime);
                    wait += delta;
                    if (TickBattleTimer(GetBattleTimerDelta(Time.deltaTime)))
                    {
                        yield break;
                    }

                    yield return null;
                }

                yield break;
            }

            var endingActionLog = ShouldPlayBattleEndingSlowDeath(battle) ? FindBattleEndingActionLog(battle) : null;
            var actionRound = 0;
            foreach (var log in battle.Logs)
            {
                if (battleInterrupted || battleTimeLimitReached)
                {
                    yield break;
                }

                var isEndingAction = ReferenceEquals(log, endingActionLog);
                if (log.ActionType == "State")
                {
                    ApplyTargetChanges(log, isEndingAction);
                    if (isEndingAction)
                    {
                        yield return WaitBattleEndingSlowDeaths();
                    }

                    continue;
                }

                actionRound++;
                displayRound = actionRound;
                if (battleRoundText != null)
                {
                    battleRoundText.text = FormatBattleTimer();
                }

                activeUnitAnimation = StartCoroutine(AnimateAction(log, isEndingAction));
                yield return activeUnitAnimation;
                activeUnitAnimation = null;
                StopActorAnimation();
            }
        }

        private BattleActionLog FindBattleEndingActionLog(BattleResult battle)
        {
            if (battle == null || battle.Logs == null || battle.Logs.Count == 0)
            {
                return null;
            }

            if (battle.Status != BattleResultStatus.PlayerWin && battle.Status != BattleResultStatus.EnemyWin)
            {
                return null;
            }

            var defeatedSide = battle.Status == BattleResultStatus.PlayerWin ? BattleSide.Enemy : BattleSide.Player;
            var unitSideById = new Dictionary<string, BattleSide>(StringComparer.Ordinal);
            var currentHpByUnitId = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var unit in battle.InitialUnits)
            {
                if (unit == null || string.IsNullOrWhiteSpace(unit.UnitId))
                {
                    continue;
                }

                unitSideById[unit.UnitId] = unit.Side;
                currentHpByUnitId[unit.UnitId] = unit.CurrentHp;
            }

            foreach (var log in battle.Logs)
            {
                if (log == null || log.TargetChanges == null)
                {
                    continue;
                }

                var hasDecisiveDeath = false;
                foreach (var change in log.TargetChanges)
                {
                    if (change == null || string.IsNullOrWhiteSpace(change.TargetId))
                    {
                        continue;
                    }

                    currentHpByUnitId[change.TargetId] = change.AfterHp;
                    if (change.BeforeHp > 0
                        && change.AfterHp <= 0
                        && unitSideById.TryGetValue(change.TargetId, out var targetSide)
                        && targetSide == defeatedSide)
                    {
                        hasDecisiveDeath = true;
                    }
                }

                if (hasDecisiveDeath && IsBattleSideDefeated(defeatedSide, unitSideById, currentHpByUnitId))
                {
                    return log;
                }
            }

            return null;
        }

        private bool ShouldPlayBattleEndingSlowDeath(BattleResult battle)
        {
            if (activeBattle != null && activeBattle.Setup != null)
            {
                var setup = activeBattle.Setup;
                if (setup.EncounterType == TowerStageRoute.EncounterBoss)
                {
                    return true;
                }

                if (setup.Stage != null && setup.SubStageIndex >= TowerStageRoute.GetSubStageCount(setup.Stage.StageId))
                {
                    return true;
                }
            }

            return battle != null && battle.EncounterType == TowerStageRoute.EncounterBoss;
        }

        private static bool IsBattleSideDefeated(
            BattleSide side,
            Dictionary<string, BattleSide> unitSideById,
            Dictionary<string, int> currentHpByUnitId)
        {
            var found = false;
            foreach (var pair in unitSideById)
            {
                if (pair.Value != side)
                {
                    continue;
                }

                found = true;
                currentHpByUnitId.TryGetValue(pair.Key, out var hp);
                if (hp > 0)
                {
                    return false;
                }
            }

            return found;
        }

        private BattleResult CreateInterruptedBattleResult(BattleResult source)
        {
            var result = new BattleResult
            {
                Status = BattleResultStatus.EnemyWin,
                Rounds = Math.Max(1, displayRound)
            };

            if (source == null)
            {
                return result;
            }

            result.InitialUnits.AddRange(source.InitialUnits);
            return result;
        }

        private BattleResult CreateTimedOutBattleResult(BattleResult source)
        {
            var result = new BattleResult
            {
                Status = BattleResultStatus.EnemyWin,
                Rounds = Math.Max(1, displayRound),
            };

            if (source == null)
            {
                return result;
            }

            result.EncounterType = source.EncounterType;
            result.InitialUnits.AddRange(source.InitialUnits);
            return result;
        }

        private void StopActorAnimation()
        {
            if (activeUnitAnimation != null)
            {
                StopCoroutine(activeUnitAnimation);
                activeUnitAnimation = null;
            }

            RestoreActiveActorAnimation();

            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view.Root != null)
                {
                    view.Root.localScale = Vector3.one;
                }

                if (view.AnimationRoot != null)
                {
                    view.AnimationRoot.anchoredPosition = view.RestingAnimationPosition;
                    view.AnimationRoot.localScale = view.RestingAnimationScale;
                    view.AnimationRoot.localEulerAngles = Vector3.zero;
                }
            }
        }

        private IEnumerator WaitBattleTimerSeconds(float seconds)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                var delta = GetBattlePlaybackDelta(Time.deltaTime);
                elapsed += delta;
                if (TickBattleTimer(GetBattleTimerDelta(Time.deltaTime)))
                {
                    yield break;
                }

                yield return null;
            }
        }

        private IEnumerator AnimateAction(BattleActionLog log, bool isEndingAction = false)
        {
            if (log == null)
            {
                yield return WaitBattleTimerSeconds(BattleAttackActionSeconds);
                yield break;
            }

            BattleUnitView actorView = null;
            if (!string.IsNullOrWhiteSpace(log.ActorId))
            {
                battleUnitViews.TryGetValue(log.ActorId, out actorView);
            }
            var targetView = FindPrimaryTargetView(log);
            var actorAnimationRoot = GetBattleCardFeedbackRoot(actorView);
            var skillVfx = ResolveSkillVfx(log);
            var useBattleCastPosition = ShouldUseBattleCastPosition(log, skillVfx);
            var isCastInPlace = skillVfx.MotionTag != "MeleeDashSingle" || useBattleCastPosition || log.ActionType == "Heal" || log.ActionType == "Buff" || log.ActionType == "Debuff" || log.ActionType == "Effect" || log.ActionType == "State";
            var actionSeconds = isCastInPlace ? BattleCastActionSeconds : BattleAttackActionSeconds;
            if (useBattleCastPosition)
            {
                actionSeconds += BattleCastPositionMoveSeconds + BattleCastPositionSettleSeconds;
            }
            AnimateBattleActionGauge(log.ActorId, actorView, 1f, BattleActionGaugeReadyTweenSeconds);
            if (actorView == null || actorView.Root == null || actorAnimationRoot == null)
            {
                yield return WaitBattleTimerSeconds(actionSeconds * 0.50f);
                if (battleTimeLimitReached)
                {
                    yield break;
                }

                ApplyTargetChanges(log, isEndingAction, HasDedicatedSkillImpactVfx(skillVfx));
                if (isEndingAction)
                {
                    yield return WaitBattleEndingSlowDeaths();
                }

                yield return WaitBattleTimerSeconds(actionSeconds * 0.50f);
                yield break;
            }

            RestoreActiveActorAnimation();
            StopShakeCard(actorAnimationRoot);
            UseCenterScalePivot(actorAnimationRoot);
            PromoteActorToBattleAnimationLayer(actorAnimationRoot, actorView.Root);
            activeAnimatedRoot = actorAnimationRoot;
            activeAnimatedStartPosition = actorAnimationRoot.anchoredPosition;
            activeAnimatedStartScale = actorAnimationRoot.localScale;
            activeAnimatedStartRotation = actorAnimationRoot.localEulerAngles;
            var motionFollowerStarts = CaptureActorMotionFollowerStarts(actorView, actorAnimationRoot);
            ShowActorSkillName(actorAnimationRoot, actorView, log.ActorId, actorView.Side, log.SkillId);
            var assistAnimations = isCastInPlace ? new List<AssistAttackAnimation>() : PrepareAssistAttackAnimations(log, targetView);
            const float castLiftDirection = 1f;
            var lungeOffset = isCastInPlace ? Vector2.zero : CalculateLungeOffset(actorView, targetView);
            var castMoveRatio = useBattleCastPosition
                ? BattleCastPositionMoveSeconds / Math.Max(0.01f, actionSeconds)
                : 0f;
            var castSettleRatio = useBattleCastPosition
                ? BattleCastPositionSettleSeconds / Math.Max(0.01f, actionSeconds)
                : 0f;
            var castActionStart = castMoveRatio + castSettleRatio;
            var castActionScale = useBattleCastPosition
                ? BattleCastActionSeconds / Math.Max(0.01f, actionSeconds)
                : 1f;
            var takeoffEnd = castActionStart + 0.26f * castActionScale;
            var takeoffPauseEnd = castActionStart + (isCastInPlace ? 0.28f : 0.31f) * castActionScale;
            var windupEnd = isCastInPlace ? takeoffPauseEnd : castActionStart + 0.49f * castActionScale;
            var impactTime = castActionStart + (isCastInPlace ? 0.26f : 0.62f) * castActionScale;
            var recoilEnd = castActionStart + (isCastInPlace ? 0.78f : 0.74f) * castActionScale;
            var landingStart = castActionStart + 0.86f * castActionScale;
            var actionStartPosition = useBattleCastPosition ? CalculateCastPosition(actorView, activeAnimatedStartPosition) : activeAnimatedStartPosition;
            var takeoffPosition = actionStartPosition + new Vector2(0f, castLiftDirection * CastInPlaceLiftHeight);
            var hitPosition = activeAnimatedStartPosition + lungeOffset;
            var takeoffScale = activeAnimatedStartScale * 1.08f;
            var windupScale = activeAnimatedStartScale * 1.04f;
            var attackDirection = lungeOffset.sqrMagnitude > 1f ? lungeOffset.normalized : new Vector2(0f, 1f);
            var windupPullDirection = isCastInPlace
                ? Vector2.zero
                : -attackDirection;
            var windupPosition = takeoffPosition + windupPullDirection * BattleAttackWindupPullDistance;
            var attackFlightLift = -54f;
            var hoverPosition = isCastInPlace ? takeoffPosition : hitPosition;
            var impactPosition = isCastInPlace ? hoverPosition : hitPosition + new Vector2(0f, attackFlightLift);
            var elapsed = 0f;
            var applyState = new BattleActionApplyState(log, isEndingAction, HasDedicatedSkillImpactVfx(skillVfx));

            while (elapsed < actionSeconds)
            {
                if (battleInterrupted || actorView.Root == null || actorAnimationRoot == null)
                {
                    RestoreActorMotionFollowers(motionFollowerStarts);
                    RestoreActiveActorAnimation();
                    RestoreAssistAttackAnimations(assistAnimations);
                    yield break;
                }

                var delta = GetBattlePlaybackDelta(Time.deltaTime);
                if (TickBattleTimer(GetBattleTimerDelta(Time.deltaTime)))
                {
                    RestoreActorMotionFollowers(motionFollowerStarts);
                    RestoreActiveActorAnimation();
                    RestoreAssistAttackAnimations(assistAnimations);
                    yield break;
                }

                elapsed += delta;
                var t = Mathf.Clamp01(elapsed / actionSeconds);
                if (!applyState.Started && t >= impactTime)
                {
                    SetActorImpactFrame(
                        actorAnimationRoot,
                        isCastInPlace,
                        hoverPosition,
                        impactPosition,
                        activeAnimatedStartScale,
                        activeAnimatedStartRotation);
                    ApplyActorMotionFollowerOffset(motionFollowerStarts, actorAnimationRoot.anchoredPosition - activeAnimatedStartPosition);
                    applyState.Started = true;
                    var delayedByVfx = PlaySkillVfx(log, skillVfx, actorAnimationRoot, actorView, applyState);
                    if (!delayedByVfx)
                    {
                        ApplyRemainingTargetChanges(applyState);
                    }

                    SetAssistAttackImpactFrames(assistAnimations);
                    yield return null;
                    continue;
                }

                if (t < takeoffEnd)
                {
                    if (useBattleCastPosition && t < castMoveRatio)
                    {
                        var moveK = t / Math.Max(0.01f, castMoveRatio);
                        actorAnimationRoot.anchoredPosition = Vector2.Lerp(activeAnimatedStartPosition, actionStartPosition, EaseOut(moveK));
                        actorAnimationRoot.localScale = activeAnimatedStartScale;
                    }
                    else if (useBattleCastPosition && t < castActionStart)
                    {
                        actorAnimationRoot.anchoredPosition = actionStartPosition;
                        actorAnimationRoot.localScale = activeAnimatedStartScale;
                    }
                    else
                    {
                        var k = useBattleCastPosition
                            ? (t - castActionStart) / Math.Max(0.01f, takeoffEnd - castActionStart)
                            : t / takeoffEnd;
                        actorAnimationRoot.anchoredPosition = Vector2.Lerp(actionStartPosition, takeoffPosition, EaseOut(k));
                        actorAnimationRoot.localScale = Vector3.Lerp(activeAnimatedStartScale, takeoffScale, k);
                    }

                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (isCastInPlace && t < landingStart)
                {
                    actorAnimationRoot.anchoredPosition = takeoffPosition;
                    actorAnimationRoot.localScale = takeoffScale;
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < takeoffPauseEnd)
                {
                    actorAnimationRoot.anchoredPosition = takeoffPosition;
                    actorAnimationRoot.localScale = takeoffScale;
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < windupEnd)
                {
                    var k = (t - takeoffPauseEnd) / (windupEnd - takeoffPauseEnd);
                    actorAnimationRoot.anchoredPosition = Vector2.Lerp(takeoffPosition, windupPosition, Mathf.SmoothStep(0f, 1f, k));
                    actorAnimationRoot.localScale = Vector3.Lerp(takeoffScale, windupScale, k);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < impactTime)
                {
                    var k = (t - windupEnd) / (impactTime - windupEnd);
                    var attackK = EaseInCubic(k);
                    var lift = isCastInPlace ? Mathf.Sin(k * Mathf.PI) * 10f : attackFlightLift * attackK;
                    actorAnimationRoot.anchoredPosition = isCastInPlace
                        ? Vector2.Lerp(windupPosition, takeoffPosition, EaseOutCubic(k)) + new Vector2(0f, castLiftDirection * lift)
                        : Vector2.Lerp(windupPosition, hitPosition, attackK) + new Vector2(0f, lift);
                    actorAnimationRoot.localScale = isCastInPlace
                        ? Vector3.Lerp(windupScale, activeAnimatedStartScale * 1.12f, EaseOut(k))
                        : Vector3.Lerp(windupScale, activeAnimatedStartScale * 1.26f, attackK);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < recoilEnd)
                {
                    var k = (t - impactTime) / (recoilEnd - impactTime);
                    var lift = isCastInPlace ? Mathf.Sin(k * Mathf.PI) * 10f : 0f;
                    actorAnimationRoot.anchoredPosition = isCastInPlace
                        ? takeoffPosition
                        : Vector2.Lerp(impactPosition, takeoffPosition, EaseOutCubic(k));
                    actorAnimationRoot.localScale = activeAnimatedStartScale * ((isCastInPlace ? 1.12f : 1.26f) - (isCastInPlace ? 0.02f : 0.18f) * k);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < landingStart)
                {
                    actorAnimationRoot.anchoredPosition = takeoffPosition;
                    actorAnimationRoot.localScale = activeAnimatedStartScale * (isCastInPlace ? 1.10f : 1.08f);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else
                {
                    var k = (t - landingStart) / (1f - landingStart);
                    actorAnimationRoot.anchoredPosition = isCastInPlace
                        ? Vector2.Lerp(takeoffPosition, useBattleCastPosition ? activeAnimatedStartPosition : actionStartPosition, EaseOut(k))
                        : Vector2.Lerp(takeoffPosition, activeAnimatedStartPosition, EaseOut(k));
                    actorAnimationRoot.localScale = activeAnimatedStartScale * (1.08f - 0.08f * k);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }

                ApplyActorMotionFollowerOffset(motionFollowerStarts, actorAnimationRoot.anchoredPosition - activeAnimatedStartPosition);
                yield return null;
            }

            if (!applyState.IsComplete)
            {
                ApplyRemainingTargetChanges(applyState);
            }

            RestoreActorMotionFollowers(motionFollowerStarts);
            RestoreActiveActorAnimation();
            RestoreAssistAttackAnimations(assistAnimations);
            if (isEndingAction)
            {
                yield return WaitBattleEndingSlowDeaths();
            }
        }

        private IEnumerator WaitBattleEndingSlowDeaths()
        {
            if (!battleEndingSlowDeathStarted)
            {
                yield break;
            }

            var elapsed = 0f;
            while (battleEndingSlowDeathCount > 0 && elapsed < BattleEndingDeathMaxWaitSeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private List<AssistAttackAnimation> PrepareAssistAttackAnimations(BattleActionLog log, BattleUnitView targetView)
        {
            var result = new List<AssistAttackAnimation>();
            if (log == null || log.AssistActorIds == null || log.AssistActorIds.Count == 0)
            {
                return result;
            }

            foreach (var assistActorId in log.AssistActorIds)
            {
                if (string.IsNullOrWhiteSpace(assistActorId) || assistActorId == log.ActorId)
                {
                    continue;
                }

                if (!battleUnitViews.TryGetValue(assistActorId, out var assistView) || assistView == null || assistView.AnimationRoot == null)
                {
                    continue;
                }

                var root = assistView.AnimationRoot;
                StopShakeCard(root);
                UseCenterScalePivot(root);
                var start = root.anchoredPosition;
                var lunge = CalculateAssistLungeOffset(assistView, targetView);
                result.Add(new AssistAttackAnimation
                {
                    Root = root,
                    StartPosition = start,
                    ImpactPosition = start + lunge,
                    StartScale = root.localScale,
                    StartRotation = root.localEulerAngles,
                });
            }

            return result;
        }

        private static Vector2 CalculateAssistLungeOffset(BattleUnitView assistView, BattleUnitView targetView)
        {
            if (assistView == null || assistView.Root == null || targetView == null || targetView.Root == null)
            {
                throw new InvalidOperationException("Missing assist lunge view.");
            }

            var parent = assistView.Root.parent as RectTransform;
            if (parent == null)
            {
                throw new InvalidOperationException("Missing assist lunge parent.");
            }

            var assistWorld = assistView.Root.TransformPoint(assistView.Root.rect.center);
            var assistLocal = (Vector2)parent.InverseTransformPoint(assistWorld);
            var targetWorld = targetView.Root.TransformPoint(targetView.Root.rect.center);
            var targetLocal = (Vector2)parent.InverseTransformPoint(targetWorld);
            var delta = targetLocal - assistLocal;
            if (delta.sqrMagnitude < 1f)
            {
                throw new InvalidOperationException("Invalid assist lunge target offset.");
            }

            return delta.normalized * Mathf.Min(78f, Mathf.Max(46f, delta.magnitude * 0.34f));
        }

        private static void UpdateAssistAttackAnimations(
            List<AssistAttackAnimation> animations,
            float t,
            float takeoffEnd,
            float windupEnd,
            float impactTime,
            float recoilEnd,
            float landingStart)
        {
            if (animations == null || animations.Count == 0)
            {
                return;
            }

            foreach (var animation in animations)
            {
                if (animation.Root == null)
                {
                    continue;
                }

                if (t < windupEnd)
                {
                    animation.Root.anchoredPosition = animation.StartPosition;
                    animation.Root.localScale = animation.StartScale;
                }
                else if (t < impactTime)
                {
                    var k = EaseInCubic((t - windupEnd) / Math.Max(0.01f, impactTime - windupEnd));
                    animation.Root.anchoredPosition = Vector2.Lerp(animation.StartPosition, animation.ImpactPosition, k);
                    animation.Root.localScale = Vector3.Lerp(animation.StartScale, animation.StartScale * 1.16f, k);
                }
                else if (t < recoilEnd)
                {
                    var k = EaseOutCubic((t - impactTime) / Math.Max(0.01f, recoilEnd - impactTime));
                    animation.Root.anchoredPosition = Vector2.Lerp(animation.ImpactPosition, animation.StartPosition, k);
                    animation.Root.localScale = Vector3.Lerp(animation.StartScale * 1.16f, animation.StartScale, k);
                }
                else
                {
                    animation.Root.anchoredPosition = animation.StartPosition;
                    animation.Root.localScale = animation.StartScale;
                }

                animation.Root.localEulerAngles = animation.StartRotation;
            }
        }

        private static void SetAssistAttackImpactFrames(List<AssistAttackAnimation> animations)
        {
            if (animations == null)
            {
                return;
            }

            foreach (var animation in animations)
            {
                if (animation.Root == null)
                {
                    continue;
                }

                animation.Root.anchoredPosition = animation.ImpactPosition;
                animation.Root.localScale = animation.StartScale * 1.16f;
                animation.Root.localEulerAngles = animation.StartRotation;
            }
        }

        private static void RestoreAssistAttackAnimations(List<AssistAttackAnimation> animations)
        {
            if (animations == null)
            {
                return;
            }

            foreach (var animation in animations)
            {
                if (animation.Root == null)
                {
                    continue;
                }

                animation.Root.anchoredPosition = animation.StartPosition;
                animation.Root.localScale = animation.StartScale;
                animation.Root.localEulerAngles = animation.StartRotation;
            }
        }

        private void ApplyTargetChanges(BattleActionLog log, bool isEndingAction = false, bool suppressDefaultHitFeedback = false)
        {
            if (isEndingAction)
            {
                battleEndingSlowDeathStarted = false;
                battleEndingSlowDeathCount = 0;
            }

            var floatingSlotByTargetId = new Dictionary<string, int>(StringComparer.Ordinal);
            var pendingBlockLabelByTargetId = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var change in log.TargetChanges)
            {
                if (TryStorePendingBlockFloatingLabel(change, pendingBlockLabelByTargetId))
                {
                    continue;
                }

                var floatingSlot = 0;
                if (!string.IsNullOrWhiteSpace(change.TargetId))
                {
                    floatingSlotByTargetId.TryGetValue(change.TargetId, out floatingSlot);
                    floatingSlotByTargetId[change.TargetId] = floatingSlot + 1;
                }

                var blockLabel = ConsumePendingBlockFloatingLabel(change, pendingBlockLabelByTargetId);
                ApplyHpChange(change, log.ActionType, log.ActorId, log.SkillId, floatingSlot, isEndingAction, suppressDefaultHitFeedback, blockLabel);
                AccumulateBattleRuntimeStats(log, change);
            }

            UpdateBattleActionGauges(log);
            RenderBattleStatsPanel();
        }

        private void ApplyTargetChangesForTarget(BattleActionApplyState state, string targetId)
        {
            if (state == null || state.Log == null || string.IsNullOrWhiteSpace(targetId) || state.AppliedTargetIds.Contains(targetId))
            {
                return;
            }

            if (state.IsEndingAction && !state.AnyApplied)
            {
                battleEndingSlowDeathStarted = false;
                battleEndingSlowDeathCount = 0;
            }

            var floatingSlotByTargetId = new Dictionary<string, int>(StringComparer.Ordinal);
            var pendingBlockLabelByTargetId = new Dictionary<string, string>(StringComparer.Ordinal);
            if (state.Log.TargetChanges != null)
            {
                foreach (var change in state.Log.TargetChanges)
                {
                    if (change == null || !string.Equals(change.TargetId, targetId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (TryStorePendingBlockFloatingLabel(change, pendingBlockLabelByTargetId))
                    {
                        continue;
                    }

                    floatingSlotByTargetId.TryGetValue(change.TargetId, out var floatingSlot);
                    floatingSlotByTargetId[change.TargetId] = floatingSlot + 1;
                    var blockLabel = ConsumePendingBlockFloatingLabel(change, pendingBlockLabelByTargetId);
                    ApplyHpChange(change, state.Log.ActionType, state.Log.ActorId, state.Log.SkillId, floatingSlot, state.IsEndingAction, state.SuppressDefaultHitFeedback, blockLabel);
                    AccumulateBattleRuntimeStats(state.Log, change);
                }
            }

            state.AppliedTargetIds.Add(targetId);
            state.AnyApplied = true;
            if (state.IsComplete)
            {
                UpdateBattleActionGauges(state.Log);
            }

            RenderBattleStatsPanel();
        }

        private void ApplyRemainingTargetChanges(BattleActionApplyState state)
        {
            if (state == null || state.Log == null)
            {
                return;
            }

            if (state.IsEndingAction && !state.AnyApplied)
            {
                battleEndingSlowDeathStarted = false;
                battleEndingSlowDeathCount = 0;
            }

            var floatingSlotByTargetId = new Dictionary<string, int>(StringComparer.Ordinal);
            var pendingBlockLabelByTargetId = new Dictionary<string, string>(StringComparer.Ordinal);
            if (state.Log.TargetChanges != null)
            {
                foreach (var change in state.Log.TargetChanges)
                {
                    if (change == null || string.IsNullOrWhiteSpace(change.TargetId) || state.AppliedTargetIds.Contains(change.TargetId))
                    {
                        continue;
                    }

                    if (TryStorePendingBlockFloatingLabel(change, pendingBlockLabelByTargetId))
                    {
                        continue;
                    }

                    floatingSlotByTargetId.TryGetValue(change.TargetId, out var floatingSlot);
                    floatingSlotByTargetId[change.TargetId] = floatingSlot + 1;
                    var blockLabel = ConsumePendingBlockFloatingLabel(change, pendingBlockLabelByTargetId);
                    ApplyHpChange(change, state.Log.ActionType, state.Log.ActorId, state.Log.SkillId, floatingSlot, state.IsEndingAction, state.SuppressDefaultHitFeedback, blockLabel);
                    AccumulateBattleRuntimeStats(state.Log, change);
                }
            }

            state.MarkAllTargetsApplied();
            state.AnyApplied = true;
            UpdateBattleActionGauges(state.Log);
            RenderBattleStatsPanel();
        }

        private void UpdateBattleActionGauges(BattleActionLog log)
        {
            if (log == null || log.GaugeStates == null)
            {
                return;
            }

            foreach (var gauge in log.GaugeStates)
            {
                if (string.IsNullOrWhiteSpace(gauge.UnitId))
                {
                    continue;
                }

                var ratio = Mathf.Clamp01(gauge.Ratio);
                battleActionGaugeByUnitId[gauge.UnitId] = ratio;
                if (battleUnitViews.TryGetValue(gauge.UnitId, out var view))
                {
                    AnimateBattleActionGauge(gauge.UnitId, view, ratio, BattleActionGaugeTweenSeconds);
                }
            }
        }

        private void AnimateBattleActionGauge(string unitId, BattleUnitView view, float ratio, float duration)
        {
            if (string.IsNullOrWhiteSpace(unitId) || view == null || view.ActionGaugeFill == null)
            {
                return;
            }

            if (battleActionGaugeCoroutines.TryGetValue(unitId, out var running) && running != null)
            {
                StopCoroutine(running);
            }

            battleActionGaugeCoroutines[unitId] = StartCoroutine(AnimateBattleActionGaugeFill(unitId, view, Mathf.Clamp01(ratio), duration));
        }

        private IEnumerator AnimateBattleActionGaugeFill(string unitId, BattleUnitView view, float targetRatio, float duration)
        {
            if (view == null || view.ActionGaugeFill == null)
            {
                yield break;
            }

            var fill = view.ActionGaugeFill;
            var startRatio = Mathf.Clamp01(fill.anchorMax.x);
            if (duration <= 0.01f || Mathf.Abs(startRatio - targetRatio) < 0.001f)
            {
                SetBattleActionGauge(view, targetRatio);
                battleActionGaugeCoroutines.Remove(unitId);
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (view.Root == null || fill == null)
                {
                    battleActionGaugeCoroutines.Remove(unitId);
                    yield break;
                }

                elapsed += GetBattlePlaybackDelta(Time.deltaTime);
                var k = Mathf.Clamp01(elapsed / duration);
                SetBattleActionGauge(view, Mathf.Lerp(startRatio, targetRatio, Mathf.SmoothStep(0f, 1f, k)));
                yield return null;
            }

            SetBattleActionGauge(view, targetRatio);
            battleActionGaugeCoroutines.Remove(unitId);
        }

        private void StopBattleActionGaugeAnimations()
        {
            foreach (var pair in battleActionGaugeCoroutines)
            {
                if (pair.Value != null)
                {
                    StopCoroutine(pair.Value);
                }
            }

            battleActionGaugeCoroutines.Clear();
        }

        private static void SetBattleActionGauge(BattleUnitView view, float ratio)
        {
            if (view == null || view.ActionGaugeFill == null)
            {
                return;
            }

            view.ActionGaugeFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        }

        private void ShowActorSkillName(RectTransform actorRoot, BattleUnitView actorView, string actorId, BattleSide actorSide, string skillId)
        {
            if (actorRoot == null
                || string.IsNullOrWhiteSpace(skillId)
                || IsBattleUnitFirstSkill(actorId, actorSide, skillId)
                || !runtime.Store.SkillById.ContainsKey(skillId))
            {
                return;
            }

            floatingNumberCoroutines.Add(StartCoroutine(SkillNameFloatingLabel(actorRoot, skillId)));
            ShowTriggeredSkillIcon(actorView, skillId);
        }

        private bool IsBattleUnitFirstSkill(string unitId, BattleSide side, string skillId)
        {
            var character = FindBattleUnit(unitId, side);
            return character != null
                && character.SkillIds != null
                && character.SkillIds.Length > 0
                && string.Equals(character.SkillIds[0], skillId, StringComparison.Ordinal);
        }

        private IEnumerator SkillNameFloatingLabel(RectTransform parent, string skillId)
        {
            if (parent == null)
            {
                yield break;
            }

            var group = CreateContainer(parent, "SkillNameToast");
            var groupLayout = group.gameObject.AddComponent<LayoutElement>();
            groupLayout.ignoreLayout = true;
            group.anchorMin = new Vector2(0.5f, 0.72f);
            group.anchorMax = new Vector2(0.5f, 0.72f);
            group.pivot = new Vector2(0.5f, 0.5f);
            group.sizeDelta = new Vector2(260f, 46f);
            group.localScale = ReadableFloatingTextScale(parent);

            var text = AddText(group, GetSkillName(skillId), PlaneBattleSkillTextFontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var textRect = text.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var duration = 1.2f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (group == null || text == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var alpha = 1f - elapsed / duration;
                group.anchoredPosition = new Vector2(0f, elapsed / duration * 38f);
                text.color = new Color(1f, 1f, 1f, alpha);

                yield return null;
            }

            if (group != null)
            {
                Destroy(group.gameObject);
            }
        }

        private void ShowTriggeredSkillIcon(BattleUnitView view, string skillId)
        {
            if (view == null
                || string.IsNullOrWhiteSpace(skillId)
                || !runtime.Store.SkillById.ContainsKey(skillId))
            {
                return;
            }

            var host = ResolveTriggeredSkillIconHost(view, out var portraitHost);
            if (host == null)
            {
                return;
            }

            floatingNumberCoroutines.Add(StartCoroutine(TriggeredSkillIconToast(host, view, skillId, portraitHost)));
        }

        private static RectTransform ResolveTriggeredSkillIconHost(BattleUnitView view, out bool portraitHost)
        {
            portraitHost = false;
            if (view == null)
            {
                return null;
            }

            if (view.ExternalBarRoot != null && view.Body != null)
            {
                portraitHost = true;
                return view.Body;
            }

            return view.HpBarRoot != null ? view.HpBarRoot : view.Root;
        }

        private IEnumerator TriggeredSkillIconToast(RectTransform host, BattleUnitView view, string skillId, bool portraitHost)
        {
            if (host == null)
            {
                yield break;
            }

            var iconKey = ResolveSkillIconKey(skillId, false);
            if (string.IsNullOrWhiteSpace(iconKey) || !icons.TryGetValue(iconKey, out var skillSprite))
            {
                yield break;
            }

            var iconObject = new GameObject("TriggeredSkillIcon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(host, false);
            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 0f);
            var iconSize = ResolveTriggeredSkillIconSize();
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            var startOffsetY = portraitHost ? -18f : 4f;
            var floatOffsetY = portraitHost ? 6f : 12f;
            iconRect.anchoredPosition = new Vector2(0f, startOffsetY);
            iconRect.localScale = ResolveTriggeredSkillIconLocalScale(host, 0.78f);
            iconRect.SetAsLastSibling();

            var iconImage = iconObject.GetComponent<Image>();
            iconImage.sprite = skillSprite;
            iconImage.raycastTarget = false;
            iconImage.preserveAspect = true;
            iconImage.color = new Color(1f, 1f, 1f, 0f);

            var duration = 0.92f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (iconRect == null || iconImage == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pop = t < 0.18f ? EaseOutBack(t / 0.18f) : 1f;
                var fade = t < 0.76f ? 1f : 1f - (t - 0.76f) / 0.24f;
                iconRect.localScale = ResolveTriggeredSkillIconLocalScale(host, Mathf.LerpUnclamped(0.78f, 1f, pop));
                iconRect.anchoredPosition = new Vector2(0f, startOffsetY + EaseOut(t) * floatOffsetY);
                iconImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fade));
                yield return null;
            }

            if (iconRect != null)
            {
                Destroy(iconRect.gameObject);
            }
        }

        private static float ResolveTriggeredSkillIconSize()
        {
            return TriggeredSkillIconToastSize;
        }

        private static Vector3 ResolveTriggeredSkillIconLocalScale(RectTransform host, float scale)
        {
            var xSign = host != null && host.lossyScale.x < 0f ? -1f : 1f;
            return new Vector3(xSign * scale, scale, scale);
        }

        private void ShowTriggeredChangeSkillIcon(BattleTargetChangeLog change, string actorId, string actionSkillId)
        {
            if (change == null
                || string.IsNullOrWhiteSpace(change.DisplaySkillId)
                || string.Equals(change.DisplaySkillId, actionSkillId, StringComparison.Ordinal)
                || !runtime.Store.SkillById.ContainsKey(change.DisplaySkillId))
            {
                return;
            }

            var ownerView = FindBattleUnitViewWithSkill(actorId, change.DisplaySkillId);
            if (ownerView == null)
            {
                ownerView = FindBattleUnitViewWithSkill(change.TargetId, change.DisplaySkillId);
            }

            if (ownerView == null)
            {
                ownerView = FindBattleUnitViewWithSkill(change.DisplaySkillId);
            }

            if (ownerView == null && !string.IsNullOrWhiteSpace(change.TargetId))
            {
                battleUnitViews.TryGetValue(change.TargetId, out ownerView);
            }

            ShowTriggeredSkillIcon(ownerView, change.DisplaySkillId);
        }

        private BattleUnitView FindBattleUnitViewWithSkill(string unitId, string skillId)
        {
            if (string.IsNullOrWhiteSpace(unitId)
                || string.IsNullOrWhiteSpace(skillId)
                || !battleUnitViews.TryGetValue(unitId, out var view)
                || view == null)
            {
                return null;
            }

            var character = FindBattleUnit(view.UnitId, view.Side);
            if (character == null || character.SkillIds == null)
            {
                return null;
            }

            for (var i = 0; i < character.SkillIds.Length; i++)
            {
                if (string.Equals(character.SkillIds[i], skillId, StringComparison.Ordinal))
                {
                    return view;
                }
            }

            return null;
        }

        private BattleUnitView FindBattleUnitViewWithSkill(string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return null;
            }

            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view == null)
                {
                    continue;
                }

                var character = FindBattleUnit(view.UnitId, view.Side);
                if (character == null || character.SkillIds == null)
                {
                    continue;
                }

                for (var i = 0; i < character.SkillIds.Length; i++)
                {
                    if (string.Equals(character.SkillIds[i], skillId, StringComparison.Ordinal))
                    {
                        return view;
                    }
                }
            }

            return null;
        }

        private BattleUnitView FindPrimaryTargetView(BattleActionLog log)
        {
            foreach (var change in log.TargetChanges)
            {
                if (battleUnitViews.TryGetValue(change.TargetId, out var view) && view.Root != null)
                {
                    return view;
                }
            }

            foreach (var targetId in log.TargetIds)
            {
                if (battleUnitViews.TryGetValue(targetId, out var view) && view.Root != null)
                {
                    return view;
                }
            }

            return null;
        }

        private bool ShouldUseBattleCastPosition(BattleActionLog log, SkillBattleVfx skillVfx = null)
        {
            if (log == null)
            {
                return false;
            }

            if (!IsOffensiveBattleAction(log))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(log.SkillId) || runtime == null || runtime.Store == null)
            {
                return false;
            }

            if (!runtime.Store.SkillById.TryGetValue(log.SkillId, out var skill))
            {
                return false;
            }

            if (IsFriendlyOrSelfSkillTarget(skill.TargetType))
            {
                return false;
            }

            if (skillVfx != null
                && (skillVfx.MotionTag == "CastProjectileAoE" || skillVfx.MotionTag == "CastDropAoE" || skillVfx.MotionTag == "CastImpactAoE"))
            {
                return true;
            }

            return ShouldUseAreaSkillVfx(log, skill.TargetType);
        }

        private bool IsFriendlyOrSelfSkillTarget(string targetType)
        {
            return string.Equals(targetType, "Self", StringComparison.Ordinal)
                || string.Equals(targetType, "SingleAlly", StringComparison.Ordinal)
                || string.Equals(targetType, "AllAlly", StringComparison.Ordinal)
                || string.Equals(targetType, "LowestHpAlly", StringComparison.Ordinal);
        }

        private SkillBattleVfx ResolveSkillVfx(BattleActionLog log)
        {
            var result = new SkillBattleVfx
            {
                MotionTag = "MeleeDashSingle",
                ThemeTag = "ElementOrb",
                ImpactTag = "ElementBurst",
                Element = ResolveBattleUnitElementOrDefault(log == null ? string.Empty : log.ActorId, ResolveBattleUnitSide(log == null ? string.Empty : log.ActorId)),
            };

            if (log == null)
            {
                return result;
            }

            var targetType = string.Empty;
            SkillRecord resolvedSkill = null;
            if (!string.IsNullOrWhiteSpace(log.SkillId)
                && runtime != null
                && runtime.Store != null
                && runtime.Store.SkillById.TryGetValue(log.SkillId, out var skill))
            {
                resolvedSkill = skill;
                result.MotionTag = string.IsNullOrWhiteSpace(skill.SkillVfxMotionTag) ? result.MotionTag : skill.SkillVfxMotionTag;
                result.ThemeTag = string.IsNullOrWhiteSpace(skill.SkillVfxThemeTag) ? result.ThemeTag : skill.SkillVfxThemeTag;
                result.ImpactTag = string.IsNullOrWhiteSpace(skill.SkillVfxImpactTag) ? result.ImpactTag : skill.SkillVfxImpactTag;
                targetType = skill.TargetType;
            }
            else if (log.ActionType == "Heal")
            {
                result.MotionTag = "CastDropSingle";
                result.ThemeTag = "AuraBurst";
                result.ImpactTag = "HealGlow";
            }
            else if (log.ActionType == "Buff")
            {
                result.MotionTag = "CastDropSingle";
                result.ThemeTag = "AuraBurst";
                result.ImpactTag = "BuffGlow";
            }
            else if (log.ActionType == "Debuff" || log.ActionType == "Effect")
            {
                result.MotionTag = "CastDropSingle";
                result.ThemeTag = "AuraBurst";
                result.ImpactTag = "DebuffMark";
            }

            if (IsFriendlySupportBattleAction(log, resolvedSkill, targetType))
            {
                result.MotionTag = "SupportInstant";
                result.ThemeTag = "AuraBurst";
                result.ImpactTag = log.ActionType == "Heal" || resolvedSkill != null && resolvedSkill.SkillType == "Heal"
                    ? "HealGlow"
                    : "BuffGlow";
                return result;
            }

            if (ShouldUseAreaSkillVfx(log, targetType))
            {
                if (result.MotionTag == "CastProjectileSingle")
                {
                    result.MotionTag = "CastProjectileAoE";
                }
                else if (result.MotionTag == "CastDropSingle" || result.MotionTag == "MeleeDashSingle")
                {
                    result.MotionTag = "CastDropAoE";
                }
            }

            return result;
        }

        private bool IsFriendlySupportBattleAction(BattleActionLog log, SkillRecord skill, string targetType)
        {
            if (log == null)
            {
                return false;
            }

            var actionType = string.IsNullOrWhiteSpace(log.ActionType) ? string.Empty : log.ActionType;
            var skillType = skill == null || string.IsNullOrWhiteSpace(skill.SkillType) ? string.Empty : skill.SkillType;
            return IsFriendlyOrSelfSkillTarget(targetType)
                && (string.Equals(actionType, "Heal", StringComparison.Ordinal)
                    || string.Equals(actionType, "Buff", StringComparison.Ordinal)
                    || string.Equals(skillType, "Heal", StringComparison.Ordinal)
                    || string.Equals(skillType, "Buff", StringComparison.Ordinal));
        }

        private static bool ShouldUseAreaSkillVfx(BattleActionLog log, string targetType)
        {
            if (string.Equals(targetType, "SingleEnemy", StringComparison.Ordinal)
                || string.Equals(targetType, "Self", StringComparison.Ordinal)
                || string.Equals(targetType, "SingleAlly", StringComparison.Ordinal)
                || string.Equals(targetType, "LowestHpAlly", StringComparison.Ordinal))
            {
                return false;
            }

            if (string.Equals(targetType, "AllEnemy", StringComparison.Ordinal)
                || string.Equals(targetType, "AllAlly", StringComparison.Ordinal))
            {
                return true;
            }

            return CountBattleActionTargets(log) > 1;
        }

        private BattleSide ResolveBattleUnitSide(string unitId)
        {
            if (!string.IsNullOrWhiteSpace(unitId) && battleUnitViews.TryGetValue(unitId, out var view))
            {
                return view.Side;
            }

            return BattleSide.Player;
        }

        private string ResolveBattleUnitElementOrDefault(string unitId, BattleSide side)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                return RuntimeGameRules.ElementWater;
            }

            var character = FindBattleUnit(unitId, side);
            return character == null ? RuntimeGameRules.ElementWater : ResolveCharacterElement(character);
        }

        private bool PlaySkillVfx(BattleActionLog log, SkillBattleVfx skillVfx, RectTransform actorRoot, BattleUnitView actorView, BattleActionApplyState applyState)
        {
            if (log == null || skillVfx == null || actorRoot == null || battleAnimationLayer == null)
            {
                return false;
            }

            if (skillVfx.MotionTag == "MeleeDashSingle" && !ShouldPlayMeleeImpactVfx(skillVfx))
            {
                return false;
            }

            if (skillVfx.MotionTag == "SupportInstant")
            {
                return false;
            }

            var detachedHealPlayed = PlayDetachedHealVfx(log, skillVfx, applyState);
            var targets = FindSkillVfxTargets(log);
            if (targets.Count == 0)
            {
                return detachedHealPlayed;
            }

            var start = BattleAnimationLayerCenter(actorRoot);
            var delaysHpChangeUntilVfxImpact = DelaysHpChangeUntilVfxImpact(skillVfx);
            foreach (var target in targets)
            {
                var end = BattleAnimationLayerCenter(GetBattleCardFeedbackRoot(target));
                if (skillVfx.MotionTag == "CastProjectileSingle" || skillVfx.MotionTag == "CastProjectileAoE")
                {
                    StartBattleFeedbackCoroutine(SkillProjectileVfx(start, end, skillVfx, true, target, delaysHpChangeUntilVfxImpact ? applyState : null));
                }
                else if (skillVfx.MotionTag == "CastImpactSingle" || skillVfx.MotionTag == "CastImpactAoE" || skillVfx.MotionTag == "MeleeDashSingle")
                {
                    StartBattleFeedbackCoroutine(SkillImpactVfx(end, skillVfx, target));
                }
                else
                {
                    StartBattleFeedbackCoroutine(SkillDropVfx(end, skillVfx, true, target, delaysHpChangeUntilVfxImpact ? applyState : null));
                }
            }

            return delaysHpChangeUntilVfxImpact;
        }

        private static bool DelaysHpChangeUntilVfxImpact(SkillBattleVfx skillVfx)
        {
            return skillVfx != null
                && (string.Equals(skillVfx.MotionTag, "CastProjectileSingle", StringComparison.Ordinal)
                    || string.Equals(skillVfx.MotionTag, "CastProjectileAoE", StringComparison.Ordinal)
                    || string.Equals(skillVfx.MotionTag, "CastDropSingle", StringComparison.Ordinal)
                    || string.Equals(skillVfx.MotionTag, "CastDropAoE", StringComparison.Ordinal));
        }

        private bool ShouldPlayMeleeImpactVfx(SkillBattleVfx skillVfx)
        {
            return skillVfx != null
                && string.Equals(skillVfx.MotionTag, "MeleeDashSingle", StringComparison.Ordinal)
                && (string.Equals(skillVfx.ThemeTag, "ClawMark", StringComparison.Ordinal)
                    || string.Equals(skillVfx.ThemeTag, "HeavyImpact", StringComparison.Ordinal)
                    || string.Equals(skillVfx.ImpactTag, "HeavyHit", StringComparison.Ordinal));
        }

        private List<BattleUnitView> FindSkillVfxTargets(BattleActionLog log)
        {
            var result = new List<BattleUnitView>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (log.TargetChanges != null)
            {
                foreach (var change in log.TargetChanges)
                {
                    if (change == null
                        || string.IsNullOrWhiteSpace(change.TargetId)
                        || IsPureHealTargetChange(change)
                        || !seen.Add(change.TargetId))
                    {
                        continue;
                    }

                    if (battleUnitViews.TryGetValue(change.TargetId, out var view) && view.Root != null)
                    {
                        result.Add(view);
                    }
                }
            }

            if (result.Count > 0 || log.TargetIds == null)
            {
                return result;
            }

            foreach (var targetId in log.TargetIds)
            {
                if (string.IsNullOrWhiteSpace(targetId) || !seen.Add(targetId))
                {
                    continue;
                }

                if (battleUnitViews.TryGetValue(targetId, out var view) && view.Root != null)
                {
                    result.Add(view);
                }
            }

            return result;
        }

        private bool PlayDetachedHealVfx(BattleActionLog log, SkillBattleVfx sourceVfx, BattleActionApplyState applyState)
        {
            if (log == null || log.TargetChanges == null || battleAnimationLayer == null)
            {
                return false;
            }

            var played = false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var change in log.TargetChanges)
            {
                if (change == null
                    || string.IsNullOrWhiteSpace(change.TargetId)
                    || !IsPureHealTargetChange(change)
                    || !seen.Add(change.TargetId))
                {
                    continue;
                }

                if (!battleUnitViews.TryGetValue(change.TargetId, out var view) || view == null || view.Root == null)
                {
                    continue;
                }

                var healVfx = new SkillBattleVfx
                {
                    MotionTag = "SupportInstant",
                    ThemeTag = "AuraBurst",
                    ImpactTag = "HealGlow",
                    Element = sourceVfx == null ? RuntimeGameRules.ElementWater : sourceVfx.Element,
                };
                var target = BattleAnimationLayerCenter(GetBattleCardFeedbackRoot(view));
                StartBattleFeedbackCoroutine(DetachedHealImpactVfx(target, healVfx, view, applyState));
                played = true;
            }

            return played;
        }

        private IEnumerator DetachedHealImpactVfx(Vector2 target, SkillBattleVfx vfx, BattleUnitView impactTarget, BattleActionApplyState applyState)
        {
            yield return WaitBattleTimerSeconds(0.10f);
            ApplyTargetChangesForTarget(applyState, impactTarget == null ? string.Empty : impactTarget.UnitId);
            yield return SkillImpactVfx(target, vfx, impactTarget);
        }

        private static bool IsPureHealTargetChange(BattleTargetChangeLog change)
        {
            return change != null
                && string.IsNullOrWhiteSpace(change.DisplayEvent)
                && (string.Equals(change.DisplayKind, "Heal", StringComparison.Ordinal)
                    || change.Value > 0 && change.AfterHp > change.BeforeHp);
        }

        private Vector2 BattleAnimationLayerCenter(RectTransform rect)
        {
            if (rect == null || battleAnimationLayer == null)
            {
                return Vector2.zero;
            }

            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var localMin = (Vector2)battleAnimationLayer.InverseTransformPoint(corners[0]);
            var localMax = (Vector2)battleAnimationLayer.InverseTransformPoint(corners[2]);
            return (localMin + localMax) * 0.5f;
        }

        private static bool IsOffensiveBattleAction(BattleActionLog log)
        {
            return log != null
                && (string.Equals(log.ActionType, "Damage", StringComparison.Ordinal)
                    || string.Equals(log.ActionType, "BasicAttack", StringComparison.Ordinal));
        }

        private static int CountBattleActionTargets(BattleActionLog log)
        {
            if (log == null)
            {
                return 0;
            }

            var targetIds = new HashSet<string>(StringComparer.Ordinal);
            if (log.TargetIds != null)
            {
                foreach (var targetId in log.TargetIds)
                {
                    if (!string.IsNullOrWhiteSpace(targetId))
                    {
                        targetIds.Add(targetId);
                    }
                }
            }

            if (targetIds.Count > 0)
            {
                return targetIds.Count;
            }

            if (log.TargetChanges != null)
            {
                foreach (var change in log.TargetChanges)
                {
                    if (change != null && !string.IsNullOrWhiteSpace(change.TargetId))
                    {
                        targetIds.Add(change.TargetId);
                    }
                }
            }

            return targetIds.Count;
        }

        private static Vector2 CalculateLungeOffset(BattleUnitView actorView, BattleUnitView targetView)
        {
            if (actorView == null || actorView.Root == null || targetView == null || targetView.Root == null)
            {
                return new Vector2(0f, 28f);
            }

            var parent = actorView.Root.parent as RectTransform;
            if (parent == null)
            {
                return new Vector2(0f, 28f);
            }

            var actorWorld = actorView.Root.TransformPoint(actorView.Root.rect.center);
            var actorLocal = (Vector2)parent.InverseTransformPoint(actorWorld);
            var targetWorld = targetView.Root.TransformPoint(targetView.Root.rect.center);
            var targetLocal = (Vector2)parent.InverseTransformPoint(targetWorld);
            var delta = targetLocal - actorLocal;
            if (delta.sqrMagnitude < 1f)
            {
                return new Vector2(0f, 28f);
            }

            var distance = delta.magnitude;
            return delta.normalized * Mathf.Min(214f, Mathf.Max(72f, distance * 0.66f));
        }

        private Vector2 CalculateCastPosition(BattleUnitView actorView, Vector2 actorStartPosition)
        {
            if (actorView == null || actorView.Root == null || battleAnimationLayer == null)
            {
                return actorStartPosition;
            }

            var field = actorView.Root.parent as RectTransform;
            if (field == null)
            {
                return actorStartPosition;
            }

            var castAnchor = new Vector2(
                actorView.Side == BattleSide.Player ? PlaneBattlePlayerCastAnchorX : PlaneBattleEnemyCastAnchorX,
                PlaneBattleMiddleLaneAnchorY);
            var castWorld = field.TransformPoint(new Vector3(
                field.rect.xMin + field.rect.width * castAnchor.x,
                field.rect.yMin + field.rect.height * castAnchor.y,
                0f));
            return (Vector2)battleAnimationLayer.InverseTransformPoint(castWorld) + new Vector2(0f, PlaneBattleUnitVerticalOffset);
        }

        private static void SetActorImpactFrame(
            RectTransform actorRoot,
            bool isCastInPlace,
            Vector2 hoverPosition,
            Vector2 hitPosition,
            Vector3 startScale,
            Vector3 startRotation)
        {
            if (actorRoot == null)
            {
                return;
            }

            actorRoot.anchoredPosition = isCastInPlace ? hoverPosition : hitPosition;
            actorRoot.localScale = startScale * (isCastInPlace ? 1.10f : 1.26f);
            actorRoot.localEulerAngles = startRotation;
        }

        private static Dictionary<RectTransform, Vector2> CaptureActorMotionFollowerStarts(BattleUnitView view, RectTransform actorRoot)
        {
            var result = new Dictionary<RectTransform, Vector2>();
            if (view == null || !view.IsBattlePawn || view.MotionFollowerRoot == null || view.MotionFollowerRoot == actorRoot)
            {
                return result;
            }

            result[view.MotionFollowerRoot] = view.MotionFollowerRoot.anchoredPosition;
            return result;
        }

        private static void SetActorActionPosition(
            RectTransform actorRoot,
            Vector2 position,
            Vector2 actorStartPosition,
            Dictionary<RectTransform, Vector2> motionFollowerStarts)
        {
            if (actorRoot == null)
            {
                return;
            }

            actorRoot.anchoredPosition = position;
            ApplyActorMotionFollowerOffset(motionFollowerStarts, position - actorStartPosition);
        }

        private static void ApplyActorMotionFollowerOffset(Dictionary<RectTransform, Vector2> motionFollowerStarts, Vector2 offset)
        {
            if (motionFollowerStarts == null)
            {
                return;
            }

            foreach (var pair in motionFollowerStarts)
            {
                if (pair.Key != null)
                {
                    pair.Key.anchoredPosition = pair.Value + offset;
                }
            }
        }

        private static void RestoreActorMotionFollowers(Dictionary<RectTransform, Vector2> motionFollowerStarts)
        {
            if (motionFollowerStarts == null)
            {
                return;
            }

            foreach (var pair in motionFollowerStarts)
            {
                if (pair.Key != null)
                {
                    pair.Key.anchoredPosition = pair.Value;
                }
            }
        }

        private static float EaseIn(float value)
        {
            return value * value;
        }

        private static float EaseInCubic(float value)
        {
            return value * value * value;
        }

        private static float EaseOut(float value)
        {
            return 1f - (1f - value) * (1f - value);
        }

        private static float EaseOutCubic(float value)
        {
            var t = 1f - value;
            return 1f - t * t * t;
        }

        private static float EaseOutBack(float value)
        {
            const float overshoot = 1.72f;
            var t = value - 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }

        private void ApplyHpChange(BattleTargetChangeLog change, string actionType, string actorId, string actionSkillId, int floatingSlot, bool isEndingAction = false, bool suppressDefaultHitFeedback = false, string blockLabel = null)
        {
            battleCurrentHpByUnitId[change.TargetId] = change.AfterHp;
            if (!battleUnitViews.TryGetValue(change.TargetId, out var view))
            {
                return;
            }

            if (view.Root == null || view.Fill == null)
            {
                return;
            }

            view.CurrentHp = change.AfterHp;
            if (change.AfterHp > 0)
            {
                SetBattleCardVisible(view, true);
            }

            var ratio = Mathf.Clamp01(change.AfterHp / (float)Math.Max(1, change.MaxHp));
            UpdateBattleHpBar(view, ratio, change.AfterHp > change.BeforeHp);
            if (view.HpText != null)
            {
                view.HpText.text = change.AfterHp + "/" + change.MaxHp;
            }
            UpdateBattleStatusIcons(view, change);
            ShowTriggeredChangeSkillIcon(change, actorId, actionSkillId);
            var floatingValue = ResolveTargetFloatingValue(change);
            var hasValue = floatingValue > 0;
            var isHeal = actionType == "Heal" && (hasValue || change.DisplayKind == "Heal") || change.AfterHp > change.BeforeHp;
            var feedbackKind = ResolveCombatFeedbackKind(change, isHeal);
            var hasBlockLabel = !string.IsNullOrWhiteSpace(blockLabel);
            var color = hasBlockLabel ? ResolveBlockFloatingTextColor() : ResolveFloatingTextColor(change, isHeal);
            var label = BuildTargetFloatingLabel(change, isHeal, blockLabel);
            var isEndingFatalDeath = isEndingAction
                && change.BeforeHp > 0
                && change.AfterHp <= 0
                && ShouldHideDeadBattleCard(change.TargetId, view.Side, actorId);
            if (string.IsNullOrWhiteSpace(label))
            {
                if (feedbackKind != "None" && (feedbackKind != "Hit" || !suppressDefaultHitFeedback))
                {
                    StartBattleFeedbackCoroutine(CombatFeedbackEffect(GetBattleCardFeedbackRoot(view), feedbackKind, isEndingFatalDeath));
                }

                if (change.DisplayEvent == "GhostStart")
                {
                    StartBattleFeedbackCoroutine(GhostDeathCard(view));
                }

                return;
            }

            if (feedbackKind != "None" && (feedbackKind != "Hit" || !suppressDefaultHitFeedback))
            {
                StartBattleFeedbackCoroutine(CombatFeedbackEffect(GetBattleCardFeedbackRoot(view), feedbackKind, isEndingFatalDeath));
            }

            var isCritical = !hasBlockLabel && IsCriticalDamage(change, isHeal, hasValue);
            var isGaugeChange = change.DisplayEvent == "Gauge";
            if (!suppressDefaultHitFeedback && !isHeal && hasValue && !isGaugeChange && (change.AfterHp > 0 || isEndingFatalDeath))
            {
                StartNormalHitCardReaction(view, isEndingFatalDeath);
            }

            floatingNumberCoroutines.Add(StartCoroutine(isCritical
                ? CriticalDamageFloatingNumber(view.Root, label, floatingSlot)
                : !isHeal && hasValue && !isGaugeChange
                    ? DamageFloatingNumber(view.Root, label, color, floatingSlot)
                    : FloatingNumber(view.Root, label, color, PlaneBattleFloatingTextFontSize, floatingSlot)));
            if (change.DisplayEvent == "GhostStart")
            {
                StartBattleFeedbackCoroutine(GhostDeathCard(view));
            }
            else if (change.DisplayEvent == "GhostRevive")
            {
                StartBattleFeedbackCoroutine(ReviveCard(view));
            }

            if (change.AfterHp <= 0 && ShouldHideDeadBattleCard(change.TargetId, view.Side, actorId))
            {
                var showCorpseLoot = view.Side == BattleSide.Enemy && change.BeforeHp > 0;
                if (isEndingAction && change.BeforeHp > 0)
                {
                    battleEndingSlowDeathStarted = true;
                    StartBattleFeedbackCoroutine(BattleEndingSlowDeathCard(view, showCorpseLoot));
                }
                else
                {
                    StartBattleFeedbackCoroutine(ShatterDeadBattleCard(view, 0.58f, showCorpseLoot));
                }
            }
        }

        private bool ShouldHideDeadBattleCard(string targetId, BattleSide targetSide, string actorId)
        {
            if (!HasStayOnFieldAfterDeathSkill(targetId, targetSide))
            {
                return true;
            }

            return ActorBlocksStayOnFieldAfterDeath(actorId);
        }

        private bool ActorBlocksStayOnFieldAfterDeath(string actorId)
        {
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return false;
            }

            if (battleUnitViews.TryGetValue(actorId, out var actorView))
            {
                var actor = FindBattleUnit(actorId, actorView.Side);
                return HasSkillType(actor, "PassiveExorcism");
            }

            return HasSkillType(FindBattleUnit(actorId, BattleSide.Player), "PassiveExorcism")
                || HasSkillType(FindBattleUnit(actorId, BattleSide.Enemy), "PassiveExorcism");
        }

        private IEnumerator HideDeadBattleCard(BattleUnitView view)
        {
            yield return new WaitForSeconds(0.52f);
            if (view == null || view.Root == null || view.CurrentHp > 0)
            {
                yield break;
            }

            SetBattleCardVisible(view, false);
        }

        private IEnumerator ShatterDeadBattleCard(BattleUnitView view, float delay, bool showCorpseLoot = false)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            yield return new WaitForSeconds(Mathf.Max(0f, delay));
            yield return ShatterCardVisual(view, true);
            if (showCorpseLoot)
            {
                ShowCorpseLootDrop(view);
            }

            if (view != null && view.CurrentHp <= 0)
            {
                SetBattleCardVisible(view, false);
            }
        }

        private IEnumerator BattleEndingSlowDeathCard(BattleUnitView view, bool showCorpseLoot)
        {
            battleEndingSlowDeathCount++;
            yield return SlowEndingDeathCard(view, showCorpseLoot);
            battleEndingSlowDeathCount = Math.Max(0, battleEndingSlowDeathCount - 1);
        }

        private void ShowCorpseLootDrop(BattleUnitView view)
        {
            var root = view == null ? null : view.Root;
            var parentLayer = battleAnimationLayer != null ? battleAnimationLayer : (root == null ? null : root.parent as RectTransform);
            if (root == null || parentLayer == null)
            {
                return;
            }

            var corners = new Vector3[4];
            root.GetWorldCorners(corners);
            var worldCenter = (corners[0] + corners[2]) * 0.5f;
            var localCenter = (Vector2)parentLayer.InverseTransformPoint(worldCenter);
            var parent = CreateContainer(parentLayer, "CorpseLootDrop");
            parent.anchorMin = new Vector2(0.5f, 0.5f);
            parent.anchorMax = new Vector2(0.5f, 0.5f);
            parent.pivot = new Vector2(0.5f, 0.5f);
            parent.sizeDelta = new Vector2(160f, 160f);
            parent.anchoredPosition = localCenter + new Vector2(0f, -20f);
            parent.SetAsLastSibling();
            persistentCorpseLootDrops.Add(parent);

            var loot = PickCorpseLootVisuals();
            for (var i = 0; i < loot.Count; i++)
            {
                var item = loot[i];
                var x = (i - (loot.Count - 1) * 0.5f) * 42f;
                if (item.ShowBeam)
                {
                    CreateLootLightPillar(parent, new Vector2(x, 8f), item.Color);
                }

                var icon = CreatePanel(parent, "CorpseLootIcon", item.Color);
                icon.anchorMin = new Vector2(0.5f, 0.5f);
                icon.anchorMax = new Vector2(0.5f, 0.5f);
                icon.pivot = new Vector2(0.5f, 0.5f);
                icon.sizeDelta = new Vector2(34f, 34f);
                icon.anchoredPosition = new Vector2(x, -8f);
                var image = icon.GetComponent<Image>();
                if (icons.TryGetValue(item.IconKey, out var sprite))
                {
                    image.sprite = sprite;
                    image.color = Color.white;
                    image.preserveAspect = true;
                }
            }
        }

        private List<LootVisualItem> PickCorpseLootVisuals()
        {
            var result = new List<LootVisualItem>
            {
                new LootVisualItem { IconKey = "gold", Color = Color.white, ShowBeam = false },
            };

            if (UnityEngine.Random.Range(0, 100) < 18)
            {
                result.Add(new LootVisualItem { IconKey = "diamond", Color = new Color(0.36f, 0.88f, 1f, 1f), ShowBeam = true });
            }

            if (UnityEngine.Random.Range(0, 100) < 35)
            {
                var qualities = new[] { "green", "blue", "purple", "orange" };
                var quality = qualities[UnityEngine.Random.Range(0, qualities.Length)];
                result.Add(new LootVisualItem
                {
                    IconKey = "weapon",
                    Color = QualityColor(quality),
                    ShowBeam = quality != "white",
                });
            }

            return result;
        }

        private void CreateLootLightPillar(RectTransform parent, Vector2 position, Color color)
        {
            var pillar = CreatePanel(parent, "LootLightPillar", color);
            pillar.anchorMin = new Vector2(0.5f, 0.5f);
            pillar.anchorMax = new Vector2(0.5f, 0.5f);
            pillar.pivot = new Vector2(0.5f, 0f);
            pillar.sizeDelta = new Vector2(20f, 96f);
            pillar.anchoredPosition = position + new Vector2(0f, -10f);
            var image = pillar.GetComponent<Image>();
            image.color = new Color(color.r, color.g, color.b, 0.42f);

            var core = CreatePanel(parent, "LootLightCore", color);
            core.anchorMin = new Vector2(0.5f, 0.5f);
            core.anchorMax = new Vector2(0.5f, 0.5f);
            core.pivot = new Vector2(0.5f, 0f);
            core.sizeDelta = new Vector2(7f, 104f);
            core.anchoredPosition = position + new Vector2(0f, -12f);
            core.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.62f);
        }

        private IEnumerator SlowEndingDeathCard(BattleUnitView view, bool showCorpseLoot = false)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            yield return new WaitForSeconds(0.48f);
            if (view == null || view.Root == null || view.CurrentHp > 0)
            {
                yield break;
            }

            var visual = GetBattleCardFeedbackRoot(view);
            if (visual != null)
            {
                StopShakeCard(visual);
                var startScale = visual.localScale;
                var startRotation = visual.localEulerAngles;
                var leanRotation = startRotation + new Vector3(0f, 0f, view.Side == BattleSide.Player ? 5f : -5f);
                var elapsed = 0f;
                const float anticipation = 0.72f;
                while (elapsed < anticipation)
                {
                    if (visual == null || view.Root == null || view.CurrentHp > 0)
                    {
                        yield break;
                    }

                    elapsed += Time.deltaTime;
                    var t = Mathf.Clamp01(elapsed / anticipation);
                    visual.localScale = Vector3.Lerp(startScale, startScale * 1.08f, EaseOutBack(t));
                    visual.localEulerAngles = Vector3.Lerp(startRotation, leanRotation, EaseOut(t));
                    yield return null;
                }
            }

            yield return ShatterCardVisual(view, true, 2.05f);
            if (showCorpseLoot)
            {
                ShowCorpseLootDrop(view);
            }

            if (view != null && view.CurrentHp <= 0)
            {
                SetBattleCardVisible(view, false);
            }
        }

        private IEnumerator GhostDeathCard(BattleUnitView view)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            yield return ShatterCardVisual(view, false);
            SetVisualAlpha(view.AnimationRoot, 0.18f);
        }

        private IEnumerator ShatterCardVisual(BattleUnitView view, bool fadeOut, float duration = 0.68f)
        {
            var visual = GetBattleCardFeedbackRoot(view);
            if (visual == null)
            {
                yield break;
            }

            StopShakeCard(visual);
            var shardLayer = CreateContainer(visual.parent, fadeOut ? "DeathShatter" : "GhostShatter");
            Stretch(shardLayer);
            UseCenterScalePivot(shardLayer);
            shardLayer.anchoredPosition = Vector2.zero;
            var shards = CreateCardShatterParticles(shardLayer, fadeOut);
            SetVisualAlpha(visual, 0f);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (shardLayer == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                foreach (var shard in shards)
                {
                    if (shard.Rect == null || shard.Image == null)
                    {
                        continue;
                    }

                    var eased = EaseOutCubic(t);
                    shard.Rect.anchoredPosition = Vector2.Lerp(shard.Start, shard.End, eased);
                    shard.Rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, shard.Rotation, eased));
                    shard.Rect.localScale = Vector3.one * Mathf.Lerp(shard.StartScale, shard.EndScale, t);
                    var color = shard.Color;
                    shard.Image.color = new Color(color.r, color.g, color.b, 1f - EaseIn(t));
                }

                yield return null;
            }

            if (shardLayer != null)
            {
                Destroy(shardLayer.gameObject);
            }

            if (!fadeOut)
            {
                SetVisualAlpha(visual, 0.18f);
            }
        }

        private List<EffectParticle> CreateCardShatterParticles(RectTransform parent, bool fadeOut)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(0.34f, 0.27f, 0.17f, 1f),
                new Color(0.18f, 0.13f, 0.08f, 1f),
                new Color(0.70f, 0.18f, 0.12f, 1f),
                new Color(0.95f, 0.72f, 0.30f, 1f),
            };
            var ends = new[]
            {
                new Vector2(-96f, 72f), new Vector2(-66f, 104f), new Vector2(-24f, 118f),
                new Vector2(28f, 114f), new Vector2(72f, 88f), new Vector2(106f, 48f),
                new Vector2(116f, -8f), new Vector2(86f, -62f), new Vector2(44f, -102f),
                new Vector2(-10f, -116f), new Vector2(-58f, -92f), new Vector2(-102f, -48f),
                new Vector2(-122f, 4f), new Vector2(122f, 34f), new Vector2(4f, 132f),
                new Vector2(18f, -132f), new Vector2(-38f, 38f), new Vector2(40f, -36f),
            };

            for (var i = 0; i < ends.Length; i++)
            {
                var size = i % 4 == 0 ? 18f : i % 4 == 1 ? 15f : i % 4 == 2 ? 12f : 10f;
                var start = new Vector2((i % 5 - 2) * 10f, (i / 5 - 1) * 12f);
                var particle = CreateEffectParticle(parent, "CardShard" + i, start, ends[i], size, colors[i % colors.Length], 0f, 1f, fadeOut ? 0.42f : 0.34f);
                particle.Rect.sizeDelta = new Vector2(size, size * (i % 2 == 0 ? 0.58f : 0.86f));
                particle.Rotation = i % 2 == 0 ? 180f + i * 11f : -160f - i * 9f;
                result.Add(particle);
            }

            return result;
        }

        private IEnumerator DodgeCardReaction(BattleUnitView view)
        {
            var target = GetBattleCardFeedbackRoot(view);
            if (target == null)
            {
                yield break;
            }

            var start = target.anchoredPosition;
            var back = start + GetDodgeRetreatOffset(view);
            var duration = 0.42f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (t < 0.34f)
                {
                    var k = t / 0.34f;
                    target.anchoredPosition = Vector2.Lerp(start, back, EaseOut(k));
                }
                else if (t < 0.56f)
                {
                    target.anchoredPosition = back;
                }
                else
                {
                    var k = (t - 0.56f) / 0.44f;
                    target.anchoredPosition = Vector2.Lerp(back, start, EaseOutCubic(k));
                }

                yield return null;
            }

            if (target != null)
            {
                target.anchoredPosition = start;
            }
        }

        private static Vector2 GetDodgeRetreatOffset(BattleUnitView view)
        {
            if (view == null)
            {
                return new Vector2(0f, -24f);
            }

            return view.Side == BattleSide.Player ? new Vector2(-34f, 0f) : new Vector2(34f, 0f);
        }

        private IEnumerator ReviveCard(BattleUnitView view)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            SetBattleCardVisible(view, true);
            SetVisualAlpha(view.AnimationRoot, 1f);
            yield return CombatFeedbackEffect(GetBattleCardFeedbackRoot(view), "Revive");
        }

        private static void SetVisualAlpha(RectTransform target, float alpha)
        {
            if (target == null)
            {
                return;
            }

            var group = target.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = target.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = alpha;
        }

        private static void SetBattleCardVisible(BattleUnitView view, bool visible)
        {
            if (view == null || view.Root == null)
            {
                return;
            }

            var group = view.Root.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = view.Root.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }

        private void UpdateBattleHpBar(BattleUnitView view, float ratio, bool isHeal)
        {
            if (view.HpDelayCoroutine != null)
            {
                StopCoroutine(view.HpDelayCoroutine);
                view.HpDelayCoroutine = null;
            }

            view.Fill.anchorMax = new Vector2(ratio, 1f);
            if (view.DelayFill == null)
            {
                return;
            }

            if (isHeal)
            {
                view.DelayFill.anchorMax = new Vector2(ratio, 1f);
                return;
            }

            var currentDelayRatio = view.DelayFill.anchorMax.x;
            if (currentDelayRatio <= ratio)
            {
                view.DelayFill.anchorMax = new Vector2(ratio, 1f);
                return;
            }

            view.HpDelayCoroutine = StartCoroutine(AnimateDelayedHpFill(view, currentDelayRatio, ratio));
        }

        private IEnumerator AnimateDelayedHpFill(BattleUnitView view, float fromRatio, float toRatio)
        {
            yield return new WaitForSeconds(0.18f);
            const float duration = 0.42f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (view == null || view.DelayFill == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                view.DelayFill.anchorMax = new Vector2(Mathf.Lerp(fromRatio, toRatio, EaseOut(t)), 1f);
                yield return null;
            }

            if (view != null && view.DelayFill != null)
            {
                view.DelayFill.anchorMax = new Vector2(toRatio, 1f);
                view.HpDelayCoroutine = null;
            }
        }

        private string ResolveCombatFeedbackKind(BattleTargetChangeLog change, bool isHeal)
        {
            if (isHeal)
            {
                return "Heal";
            }

            if (change.DisplayKind == "Buff")
            {
                return ResolveBuffFeedbackKind(change);
            }

            if (change.DisplayKind == "Debuff")
            {
                return ResolveDebuffFeedbackKind(change);
            }


            return "Hit";
        }

        private string ResolveBuffFeedbackKind(BattleTargetChangeLog change)
        {
            var effect = ResolveDisplayEffect(change);
            if (effect == null)
            {
                return "Buff";
            }

            if (IsEffectType(effect, "AtkPercent") || IsEffectType(effect, "CritRate") || IsEffectType(effect, "CritDamage"))
            {
                return "BuffAttack";
            }

            if (IsEffectType(effect, "SpdPercent") || IsEffectType(effect, "ActionGaugePercent"))
            {
                return "BuffSpeed";
            }

            if (IsEffectType(effect, "FinalDamageTakenPercent") && effect.Value < 0f || IsEffectType(effect, "Guard"))
            {
                return "BuffGuard";
            }

            if (IsEffectType(effect, "RegenPercent"))
            {
                return "BuffRegen";
            }

            if (IsEffectType(effect, "Immunity") || IsEffectType(effect, "Invincible") || IsEffectType(effect, "ShieldHp") || IsEffectType(effect, "Endure"))
            {
                return "BuffProtect";
            }

            return "Buff";
        }

        private string ResolveDebuffFeedbackKind(BattleTargetChangeLog change)
        {
            var effect = ResolveDisplayEffect(change);
            if (effect == null)
            {
                return "Debuff";
            }

            if (IsEffectType(effect, "PoisonPercent") || IsEffectType(effect, "BleedPercent"))
            {
                return "DebuffPoison";
            }

            if (IsEffectType(effect, "Stun") || IsEffectType(effect, "SkillBlock") || IsEffectType(effect, "HealBlock") || IsEffectType(effect, "BuffBlock"))
            {
                return "DebuffControl";
            }

            if (IsEffectType(effect, "AtkPercent") && effect.Value < 0f)
            {
                return "DebuffAttack";
            }

            if (IsEffectType(effect, "SpdPercent") && effect.Value < 0f)
            {
                return "DebuffSpeed";
            }

            if (IsEffectType(effect, "FinalDamageTakenPercent") && effect.Value > 0f)
            {
                return "DebuffVulnerable";
            }

            return "Debuff";
        }

        private SkillEffectRecord ResolveDisplayEffect(BattleTargetChangeLog change)
        {
            if (change == null || string.IsNullOrWhiteSpace(change.DisplayEffectId) || runtime == null || runtime.Store == null)
            {
                return null;
            }

            return runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var effect) && effect.Enabled
                ? effect
                : null;
        }

        private static bool IsEffectType(SkillEffectRecord effect, string effectType)
        {
            return effect != null && string.Equals(effect.EffectType, effectType, StringComparison.Ordinal);
        }

        private bool TryStorePendingBlockFloatingLabel(BattleTargetChangeLog change, Dictionary<string, string> pendingBlockLabelByTargetId)
        {
            if (!IsBlockFloatingChange(change) || pendingBlockLabelByTargetId == null || string.IsNullOrWhiteSpace(change.TargetId))
            {
                return false;
            }

            var label = ResolveFloatingDisplayText(change);
            if (!string.IsNullOrWhiteSpace(label))
            {
                pendingBlockLabelByTargetId[change.TargetId] = label;
            }

            return true;
        }

        private static string ConsumePendingBlockFloatingLabel(BattleTargetChangeLog change, Dictionary<string, string> pendingBlockLabelByTargetId)
        {
            if (change == null || pendingBlockLabelByTargetId == null || string.IsNullOrWhiteSpace(change.TargetId))
            {
                return null;
            }

            if (!pendingBlockLabelByTargetId.TryGetValue(change.TargetId, out var label))
            {
                return null;
            }

            pendingBlockLabelByTargetId.Remove(change.TargetId);
            return label;
        }

        private static bool IsBlockFloatingChange(BattleTargetChangeLog change)
        {
            return change != null
                && string.Equals(change.DisplayTextId, BattleFloatingBlockTextId, StringComparison.Ordinal);
        }

        private string ResolveFloatingDisplayText(BattleTargetChangeLog change)
        {
            if (change == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(change.DisplayTextId))
            {
                return runtime.Language.Get(change.DisplayTextId);
            }

            return change.DisplayText ?? string.Empty;
        }

        private static string CombineFloatingLabel(string prefixLabel, string valueLabel)
        {
            if (string.IsNullOrWhiteSpace(prefixLabel))
            {
                return valueLabel ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(valueLabel))
            {
                return prefixLabel;
            }

            return prefixLabel + " " + valueLabel;
        }

        private string BuildTargetFloatingLabel(BattleTargetChangeLog change, bool isHeal, string prefixLabel = null)
        {
            if (change.DisplayEvent == "GhostStart" || change.DisplayEvent == "GhostTick")
            {
                return string.Empty;
            }

            if (change.DisplayEvent == "Gauge")
            {
                var gaugeValue = ResolveTargetFloatingValue(change);
                if (gaugeValue == 0)
                {
                    return runtime.Language.Get(BattleFloatingActionGaugeTextId);
                }

                var valueLabel = gaugeValue > 0 ? "+" + gaugeValue : gaugeValue.ToString();
                return CombineFloatingLabel(runtime.Language.Get(BattleFloatingActionGaugeTextId), valueLabel);
            }

            var floatingValue = ResolveTargetFloatingValue(change);
            if (floatingValue > 0)
            {
                return CombineFloatingLabel(prefixLabel, (isHeal ? "+" : "-") + floatingValue);
            }

            if (!string.IsNullOrWhiteSpace(change.DisplayTextId))
            {
                return CombineFloatingLabel(prefixLabel, runtime.Language.Get(change.DisplayTextId));
            }

            return CombineFloatingLabel(prefixLabel, change.DisplayText);
        }

        private static int ResolveTargetFloatingValue(BattleTargetChangeLog change)
        {
            if (change == null)
            {
                return 0;
            }

            return change.DisplayValue > 0 ? change.DisplayValue : change.Value;
        }

        private static bool IsCriticalDamage(BattleTargetChangeLog change, bool isHeal, bool hasValue)
        {
            return !isHeal
                && hasValue
                && string.Equals(change.DisplayText, "暴击", StringComparison.Ordinal);
        }

        private void UpdateBattleStatusIcons(BattleUnitView view, BattleTargetChangeLog change)
        {
            if (view == null || view.StatusBar == null || string.IsNullOrWhiteSpace(change.DisplayEffectId))
            {
                return;
            }

            if (change.DisplayKind != "Buff" && change.DisplayKind != "Debuff")
            {
                return;
            }

            if (change.DisplayEvent == "GhostRevive")
            {
                view.StatusIcons.RemoveAll(icon => icon.EffectId == "ghost_revive");
                RenderBattleStatusIcons(view);
                return;
            }

            if (change.DisplayEvent == "Remove")
            {
                view.StatusIcons.RemoveAll(icon => icon.EffectId == change.DisplayEffectId);
                RenderBattleStatusIcons(view);
                return;
            }

            if (!string.IsNullOrWhiteSpace(change.DisplayEvent)
                && change.DisplayEvent != "Add"
                && change.DisplayEvent != "GhostStart"
                && change.DisplayEvent != "GhostTick")
            {
                return;
            }

            var label = ResolveBattleStatusIconLabel(change);
            var existing = view.StatusIcons.Find(icon => icon.EffectId == change.DisplayEffectId);
            if (existing != null)
            {
                existing.Label = label;
                existing.Kind = change.DisplayKind;
                existing.Undispellable = IsUndispellableStatus(change.DisplayEffectId);
            }
            else
            {
                if (view.StatusIcons.Count >= 6)
                {
                    view.StatusIcons.RemoveAt(0);
                }

                view.StatusIcons.Add(new BattleStatusIcon
                {
                    EffectId = change.DisplayEffectId,
                    Label = label,
                    Kind = change.DisplayKind,
                    Undispellable = IsUndispellableStatus(change.DisplayEffectId),
                });
            }

            RenderBattleStatusIcons(view);
        }

        private string ResolveBattleStatusIconLabel(BattleTargetChangeLog change)
        {
            if (change.DisplayEffectId == "ghost_revive")
            {
                return Math.Max(0, change.DisplayDuration).ToString();
            }

            if (runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var stackEffect)
                && (stackEffect.EffectType == "PoisonPercent" || stackEffect.EffectType == "BleedPercent")
                && change.DisplayStacks > 0)
            {
                return Math.Min(9, change.DisplayStacks).ToString();
            }

            if (runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var mechanicEffect)
                && mechanicEffect.IsMechanic
                && change.DisplayDuration > 0)
            {
                return Math.Max(0, change.DisplayDuration).ToString();
            }

            var text = string.Empty;
            if (!string.IsNullOrWhiteSpace(change.DisplayTextId))
            {
                text = runtime.Language.Get(change.DisplayTextId);
            }
            else if (!string.IsNullOrWhiteSpace(change.DisplayText))
            {
                text = change.DisplayText;
            }
            else if (runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var effect))
            {
                text = runtime.Language.Get(effect.NameTextId);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                text = change.DisplayKind == "Buff" ? "\u589e" : "\u51cf";
            }

            return text.Substring(0, 1);
        }

        private void RenderBattleStatusIcons(BattleUnitView view)
        {
            ClearChildren(view.StatusBar);
            var iconSize = view.IsBattlePawn ? 22f : BattleCardBodyWidth / 6f;
            var textSize = view.IsBattlePawn ? 13 : 18;
            for (var i = 0; i < 6; i++)
            {
                if (i >= view.StatusIcons.Count)
                {
                    BuildBattleStatusEmptyCell(view.StatusBar, iconSize);
                    continue;
                }

                var icon = view.StatusIcons[i];
                var cell = CreatePanel(view.StatusBar, "StatusIcon", ResolveBattleStatusIconColor(icon.Kind));
                SetFixedLayout(cell, iconSize, iconSize);
                cell.GetComponent<Image>().raycastTarget = false;
                if (icon.Undispellable)
                {
                    var outline = cell.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(1f, 1f, 1f, 0.95f);
                    outline.effectDistance = new Vector2(2f, -2f);
                }

                var text = AddCompactText(cell, icon.Label, textSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform);
                AddTextOutline(text);
            }
        }

        private static Color ResolveBattleStatusIconColor(string kind)
        {
            return kind == "Buff"
                ? new Color(0.12f, 0.35f, 0.92f, 0.95f)
                : new Color(0.55f, 0.24f, 0.86f, 0.95f);
        }

        private bool IsUndispellableStatus(string effectId)
        {
            if (effectId == "ghost_revive")
            {
                return true;
            }

            return runtime != null
                && runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect)
                && effect.DispelType == "Undispellable";
        }

        private static Color ResolveFloatingTextColor(BattleTargetChangeLog change, bool isHeal)
        {
            if (isHeal)
            {
                return new Color(0.35f, 1f, 0.42f, 1f);
            }

            if (change.DisplayEvent == "Gauge")
            {
                return new Color(1f, 0.82f, 0.16f, 1f);
            }


            if (change.DisplayKind == "Buff")
            {
                return new Color(0.25f, 0.55f, 1f, 1f);
            }

            if (change.DisplayKind == "Debuff")
            {
                return new Color(0.72f, 0.38f, 1f, 1f);
            }

            return new Color(1f, 0.35f, 0.25f, 1f);
        }

        private static Color ResolveBlockFloatingTextColor()
        {
            return new Color(0.34f, 0.86f, 1f, 1f);
        }

        private void StartNormalHitCardReaction(BattleUnitView view, bool slow = false)
        {
            var target = GetBattleCardFeedbackRoot(view);
            if (target == null)
            {
                return;
            }

            StartShakeCard(target, slow);
        }

        private static RectTransform GetBattleCardFeedbackRoot(BattleUnitView view)
        {
            if (view == null)
            {
                return null;
            }

            return view.AnimationRoot != null ? view.AnimationRoot : view.Body != null ? view.Body : view.Root;
        }

        private Coroutine StartBattleFeedbackCoroutine(IEnumerator routine)
        {
            var coroutine = StartCoroutine(routine);
            battleFeedbackCoroutines.Add(coroutine);
            return coroutine;
        }

        private void PromoteActorToBattleAnimationLayer(RectTransform actorRoot, RectTransform cardReference)
        {
            activeAnimatedOriginalParent = null;
            if (actorRoot == null || battleAnimationLayer == null || actorRoot.parent == battleAnimationLayer)
            {
                return;
            }

            activeAnimatedOriginalParent = actorRoot.parent as RectTransform;
            if (activeAnimatedOriginalParent == null)
            {
                return;
            }

            activeAnimatedOriginalSiblingIndex = actorRoot.GetSiblingIndex();
            activeAnimatedOriginalAnchorMin = actorRoot.anchorMin;
            activeAnimatedOriginalAnchorMax = actorRoot.anchorMax;
            activeAnimatedOriginalAnchoredPosition = actorRoot.anchoredPosition;
            activeAnimatedOriginalSizeDelta = actorRoot.sizeDelta;
            activeAnimatedOriginalOffsetMin = actorRoot.offsetMin;
            activeAnimatedOriginalOffsetMax = actorRoot.offsetMax;
            activeAnimatedOriginalPivot = actorRoot.pivot;
            activeAnimatedOriginalScale = actorRoot.localScale;
            activeAnimatedOriginalRotation = actorRoot.localEulerAngles;

            var reference = cardReference != null ? cardReference : actorRoot;
            var referenceCorners = new Vector3[4];
            reference.GetWorldCorners(referenceCorners);
            var referenceLocalMin = (Vector2)battleAnimationLayer.InverseTransformPoint(referenceCorners[0]);
            var referenceLocalMax = (Vector2)battleAnimationLayer.InverseTransformPoint(referenceCorners[2]);
            var localSize = referenceLocalMax - referenceLocalMin;

            var actorCorners = new Vector3[4];
            actorRoot.GetWorldCorners(actorCorners);
            var actorLocalMin = (Vector2)battleAnimationLayer.InverseTransformPoint(actorCorners[0]);
            var actorLocalMax = (Vector2)battleAnimationLayer.InverseTransformPoint(actorCorners[2]);
            var localCenter = (actorLocalMin + actorLocalMax) * 0.5f;

            actorRoot.SetParent(battleAnimationLayer, false);
            actorRoot.SetAsLastSibling();
            actorRoot.anchorMin = new Vector2(0.5f, 0.5f);
            actorRoot.anchorMax = new Vector2(0.5f, 0.5f);
            actorRoot.pivot = new Vector2(0.5f, 0.5f);
            actorRoot.sizeDelta = localSize;
            actorRoot.anchoredPosition = localCenter;
            actorRoot.localScale = activeAnimatedOriginalScale;
            actorRoot.localEulerAngles = activeAnimatedOriginalRotation;
        }

        private void StartShakeCard(RectTransform target, bool slow = false)
        {
            if (target == null || target == activeAnimatedRoot)
            {
                return;
            }

            if (activeShakeCoroutines.TryGetValue(target, out var running))
            {
                if (running != null)
                {
                    StopCoroutine(running);
                }

                if (shakeStartPositions.TryGetValue(target, out var start))
                {
                    target.anchoredPosition = start;
                }
            }
            else
            {
                shakeStartPositions[target] = target.anchoredPosition;
            }

            activeShakeCoroutines[target] = StartCoroutine(ShakeCard(target, shakeStartPositions[target], slow));
        }

        private void StopShakeCard(RectTransform target)
        {
            if (target == null)
            {
                return;
            }

            if (activeShakeCoroutines.TryGetValue(target, out var running) && running != null)
            {
                StopCoroutine(running);
            }

            if (shakeStartPositions.TryGetValue(target, out var start))
            {
                target.anchoredPosition = start;
            }

            activeShakeCoroutines.Remove(target);
            shakeStartPositions.Remove(target);
        }

        private IEnumerator ShakeCard(RectTransform target, Vector2 start, bool slow = false)
        {
            if (target == null || target == activeAnimatedRoot)
            {
                yield break;
            }

            var duration = slow ? 0.95f : 0.34f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null)
                {
                    yield break;
                }

                if (target == activeAnimatedRoot)
                {
                    target.anchoredPosition = start;
                    activeShakeCoroutines.Remove(target);
                    shakeStartPositions.Remove(target);
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var strength = Mathf.Lerp(slow ? 18f : 12f, 0f, EaseOut(t));
                var phase = Mathf.FloorToInt(t * (slow ? 6f : 10f));
                var x = phase % 2 == 0 ? strength : -strength;
                var y = phase % 3 == 0 ? strength * 0.55f : -strength * 0.35f;
                target.anchoredPosition = start + new Vector2(x, y);
                yield return null;
            }

            if (target != null)
            {
                target.anchoredPosition = start;
                activeShakeCoroutines.Remove(target);
                shakeStartPositions.Remove(target);
            }
        }

        private IEnumerator CombatFeedbackEffect(RectTransform parent, string feedbackKind, bool slow = false)
        {
            if (parent == null)
            {
                yield break;
            }

            var heal = feedbackKind == "Heal";
            var buff = IsBuffFeedbackKind(feedbackKind);
            var debuff = IsDebuffFeedbackKind(feedbackKind);
            var revive = feedbackKind == "Revive";
            var hit = feedbackKind == "Hit";
            var effect = CreateContainer(parent, feedbackKind + "Effect");
            effect.anchorMin = new Vector2(0.5f, 0.5f);
            effect.anchorMax = new Vector2(0.5f, 0.5f);
            effect.pivot = new Vector2(0.5f, 0.5f);
            effect.sizeDelta = new Vector2(PlaneBattleFeedbackLayerSize, PlaneBattleFeedbackLayerSize);
            UseCenterScalePivot(effect);
            effect.anchoredPosition = Vector2.zero;
            var feedbackScale = heal ? PlaneBattleFeedbackScale * 1.15f : revive ? PlaneBattleFeedbackScale * 1.10f : PlaneBattleFeedbackScale;
            effect.localScale = Vector3.one * feedbackScale;
            var layout = effect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var particles = heal
                ? CreateHealEffectParticles(effect)
                : revive
                    ? CreateReviveEffectParticles(effect)
                : buff
                    ? CreateBuffEffectParticles(effect, feedbackKind)
                    : debuff
                        ? CreateDebuffEffectParticles(effect, feedbackKind)
                : CreateHitEffectParticles(effect);
            if (hit)
            {
                AddHitExplosionCircle(effect, "HitExplosionRingA", 58f, new Color(1f, 0.12f, 0.10f, 0.95f));
                AddHitExplosionCircle(effect, "HitExplosionRingB", 34f, new Color(0.82f, 0.02f, 0.04f, 0.85f));
            }

            var duration = slow && hit ? 1.42f : heal ? 0.95f : revive ? 0.95f : hit ? 0.58f : 0.82f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (effect == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (hit)
                {
                    UpdateHitExplosionCircles(effect, t);
                }

                foreach (var particle in particles)
                {
                    if (particle.Rect == null || particle.Image == null)
                    {
                        continue;
                    }

                    var localT = Mathf.Clamp01((t - particle.Delay) / Math.Max(0.01f, 1f - particle.Delay));
                    var eased = hit ? EaseOut(localT) : EaseOutCubic(localT);
                    particle.Rect.anchoredPosition = Vector2.Lerp(particle.Start, particle.End, eased);
                    particle.Rect.localScale = Vector3.one * Mathf.Lerp(particle.StartScale, particle.EndScale, localT);
                    var alpha = Mathf.Sin(localT * Mathf.PI);
                    if (hit)
                    {
                        alpha = 1f - localT;
                    }

                    var color = particle.Color;
                    particle.Image.color = new Color(color.r, color.g, color.b, alpha);
                }

                yield return null;
            }

            if (effect != null)
            {
                Destroy(effect.gameObject);
            }
        }

        private static bool IsBuffFeedbackKind(string feedbackKind)
        {
            return !string.IsNullOrWhiteSpace(feedbackKind)
                && feedbackKind.StartsWith("Buff", StringComparison.Ordinal);
        }

        private static bool IsDebuffFeedbackKind(string feedbackKind)
        {
            return !string.IsNullOrWhiteSpace(feedbackKind)
                && feedbackKind.StartsWith("Debuff", StringComparison.Ordinal);
        }
        private IEnumerator SkillProjectileVfx(Vector2 start, Vector2 end, SkillBattleVfx vfx, bool playImpactOnHit = false, BattleUnitView impactTarget = null, BattleActionApplyState applyState = null)
        {
            if (battleAnimationLayer == null)
            {
                yield break;
            }

            var root = CreateContainer(battleAnimationLayer, "SkillProjectileVfx");
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1f, 1f);
            root.anchoredPosition = start;
            var layout = root.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var color = SkillVfxColor(vfx);
            var pixels = CreateProjectilePixels(root, vfx, color);

            var direction = end - start;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            root.localEulerAngles = new Vector3(0f, 0f, angle);
            var duration = Mathf.Clamp(
                Vector2.Distance(start, end) / Math.Max(1f, BattleVfxProjectilePixelsPerSecond),
                BattleVfxProjectileMinSeconds,
                BattleVfxProjectileMaxSeconds);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (root == null)
                {
                    yield break;
                }

                elapsed += GetBattlePlaybackDelta(Time.deltaTime);
                var t = Mathf.Clamp01(elapsed / duration);
                var local = Vector2.Lerp(start, end, t);
                root.anchoredPosition = local;
                root.localScale = Vector3.one * 0.85f;
                var alpha = 1f;
                UpdateSkillVfxParticles(pixels, t, alpha);
                yield return null;
            }

            if (root != null)
            {
                Destroy(root.gameObject);
            }

            if (playImpactOnHit)
            {
                ApplyTargetChangesForTarget(applyState, impactTarget == null ? string.Empty : impactTarget.UnitId);
                StartBattleFeedbackCoroutine(SkillImpactVfx(end, vfx, impactTarget));
            }
        }

        private IEnumerator SkillDropVfx(Vector2 target, SkillBattleVfx vfx, bool playImpactOnHit = false, BattleUnitView impactTarget = null, BattleActionApplyState applyState = null)
        {
            if (battleAnimationLayer == null)
            {
                yield break;
            }

            var root = CreateContainer(battleAnimationLayer, "SkillDropVfx");
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1f, 1f);
            var layout = root.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var color = SkillVfxColor(vfx);
            var pixels = CreateDropPixels(root, vfx, color);
            var start = target + new Vector2(0f, 164f);
            var elapsed = 0f;
            while (elapsed < BattleVfxDropSeconds)
            {
                if (root == null)
                {
                    yield break;
                }

                elapsed += GetBattlePlaybackDelta(Time.deltaTime);
                var t = Mathf.Clamp01(elapsed / BattleVfxDropSeconds);
                var slamT = EaseInCubic(Mathf.Clamp01(t / 0.74f));
                root.anchoredPosition = Vector2.Lerp(start, target, slamT);
                root.localScale = Vector3.one * Mathf.Lerp(1.08f, 1.28f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                var alpha = t < 0.84f ? 1f : 1f - (t - 0.84f) / 0.16f;
                UpdateSkillVfxParticles(pixels, t, alpha);
                yield return null;
            }

            if (root != null)
            {
                Destroy(root.gameObject);
            }

            if (playImpactOnHit)
            {
                ApplyTargetChangesForTarget(applyState, impactTarget == null ? string.Empty : impactTarget.UnitId);
                StartBattleFeedbackCoroutine(SkillImpactVfx(target, vfx, impactTarget));
            }
        }

        private IEnumerator SkillImpactVfx(Vector2 target, SkillBattleVfx vfx, BattleUnitView impactTarget = null)
        {
            if (battleAnimationLayer == null)
            {
                yield break;
            }

            if (impactTarget != null && !IsSupportImpactVfx(vfx))
            {
                StartNormalHitCardReaction(impactTarget);
            }

            var root = CreateContainer(battleAnimationLayer, "SkillImpactVfx");
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1f, 1f);
            root.anchoredPosition = target;
            var layout = root.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var color = SkillVfxColor(vfx);
            var particles = CreateImpactPixels(root, vfx, color);

            var duration = IsSupportImpactVfx(vfx) ? 0.46f : IsClawImpactVfx(vfx) ? 0.46f : IsMeleeImpactVfx(vfx) ? 0.38f : 0.32f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (root == null)
                {
                    yield break;
                }

                elapsed += GetBattlePlaybackDelta(Time.deltaTime);
                var t = Mathf.Clamp01(elapsed / duration);
                root.localScale = Vector3.one * (IsSupportImpactVfx(vfx)
                    ? Mathf.Lerp(0.90f, 1.06f, Mathf.Sin(t * Mathf.PI))
                    : IsClawImpactVfx(vfx)
                        ? Mathf.Lerp(1.24f, 0.88f, EaseOut(t))
                        : IsMeleeImpactVfx(vfx)
                        ? Mathf.Lerp(1.16f, 0.84f, EaseOut(t))
                        : Mathf.Lerp(1.08f, 0.78f, EaseOut(t)));
                foreach (var particle in particles)
                {
                    if (particle.Rect == null || particle.Image == null)
                    {
                        continue;
                    }

                    var localT = Mathf.Clamp01((t - particle.Delay) / Math.Max(0.01f, 1f - particle.Delay));
                    particle.Rect.anchoredPosition = Vector2.Lerp(particle.Start, particle.End, EaseOut(localT));
                    particle.Rect.localScale = Vector3.one * Mathf.Lerp(particle.StartScale, particle.EndScale, localT);
                    var c = particle.Color;
                    particle.Image.color = new Color(c.r, c.g, c.b, 1f - localT);
                }

                yield return null;
            }

            if (root != null)
            {
                Destroy(root.gameObject);
            }
        }

        private static bool IsSupportImpactVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && (vfx.ImpactTag == "HealGlow"
                    || vfx.ImpactTag == "BuffGlow"
                    || vfx.ImpactTag == "CleanseGlow");
        }

        private static bool IsMeleeImpactVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && vfx.MotionTag == "MeleeDashSingle"
                && (vfx.ImpactTag == "SlashHit"
                    || vfx.ImpactTag == "HeavyHit"
                    || vfx.ThemeTag == "ClawMark"
                    || vfx.ThemeTag == "HeavyImpact");
        }

        private static bool IsClawImpactVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && vfx.MotionTag == "MeleeDashSingle"
                && vfx.ImpactTag == "SlashHit"
                && vfx.ThemeTag == "ClawMark";
        }

        private static bool IsWindVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && vfx.Element == RuntimeGameRules.ElementWind;
        }

        private static bool IsProjectileVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && (vfx.MotionTag == "CastProjectileSingle"
                    || vfx.MotionTag == "CastProjectileAoE");
        }

        private static bool HasDedicatedSkillImpactVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && (IsProjectileVfx(vfx)
                    || vfx.MotionTag == "CastDropSingle"
                    || vfx.MotionTag == "CastDropAoE"
                    || vfx.MotionTag == "CastImpactSingle"
                    || vfx.MotionTag == "CastImpactAoE"
                    || IsDedicatedMeleeImpactVfx(vfx));
        }

        private static bool IsDedicatedMeleeImpactVfx(SkillBattleVfx vfx)
        {
            return vfx != null
                && vfx.MotionTag == "MeleeDashSingle"
                && (vfx.ThemeTag == "ClawMark"
                    || vfx.ThemeTag == "HeavyImpact"
                    || vfx.ImpactTag == "HeavyHit");
        }

        private List<EffectParticle> CreateImpactPixels(RectTransform parent, SkillBattleVfx vfx, Color color)
        {
            var result = new List<EffectParticle>();
            if (vfx != null && vfx.ThemeTag == "HeavyImpact")
            {
                var heavyImpactHot = Color.Lerp(color, Color.white, 0.30f);
                AddPixelShardLine(result, parent, "HeavyImpactA", new Vector2(-8f, 0f), new Vector2(-72f, 22f), color, 8, 12f, 0f, 0f);
                AddPixelShardLine(result, parent, "HeavyImpactB", new Vector2(8f, -2f), new Vector2(72f, -20f), heavyImpactHot, 8, 11f, 0.02f, 0f);
                AddPixelShardLine(result, parent, "HeavyImpactC", new Vector2(0f, 8f), new Vector2(0f, 64f), heavyImpactHot, 6, 10f, 0.04f, 90f);
                AddPixelDustBurst(result, parent, "HeavyImpactDust", Vector2.zero, color, 16, 76f, 0.03f);
                return result;
            }

            if (vfx != null && vfx.ImpactTag == "SlashHit")
            {
                var slashHitHot = Color.Lerp(color, Color.white, 0.50f);
                AddPixelShardLine(result, parent, "ClawFlashA", new Vector2(-70f, 34f), new Vector2(62f, -38f), slashHitHot, 12, 13f, 0f, -28f);
                AddPixelShardLine(result, parent, "ClawFlashB", new Vector2(-58f, -38f), new Vector2(58f, 34f), slashHitHot, 11, 12f, 0.018f, 26f);
                AddPixelShardLine(result, parent, "ClawFlashC", new Vector2(-16f, 62f), new Vector2(24f, -64f), Color.Lerp(color, Color.white, 0.28f), 8, 10f, 0.03f, -70f);

                var starts = new[] { new Vector2(-78f, 54f), new Vector2(-28f, 70f), new Vector2(22f, 54f) };
                var ends = new[] { new Vector2(28f, -66f), new Vector2(74f, -48f), new Vector2(94f, -18f) };
                for (var i = 0; i < starts.Length; i++)
                {
                    AddPixelShardLine(result, parent, "ClawMark" + i, starts[i], ends[i], i == 1 ? slashHitHot : color, 12, 11f, 0.035f + i * 0.025f, -38f);
                }

                AddPixelDustBurst(result, parent, "ClawSpark", new Vector2(18f, -10f), slashHitHot, 22, 82f, 0.055f);
                AddPixelDustBurst(result, parent, "ClawChip", new Vector2(36f, -18f), color, 14, 58f, 0.075f);

                return result;
            }

            if (IsSupportImpactVfx(vfx))
            {
                result.Add(CreateSkillPixel(parent, "ImpactGlowCore", Vector2.zero, Vector2.zero, new Vector2(10f, 10f), Color.Lerp(color, Color.white, 0.35f), 0f, 0f));
                AddPixelShardLine(result, parent, "ImpactGlowN", new Vector2(0f, 18f), new Vector2(0f, 42f), color, 3, 5f, 0.02f, 0f);
                AddPixelShardLine(result, parent, "ImpactGlowE", new Vector2(18f, 0f), new Vector2(42f, 0f), color, 3, 5f, 0.04f, 0f);
                AddPixelShardLine(result, parent, "ImpactGlowS", new Vector2(0f, -18f), new Vector2(0f, -42f), color, 3, 5f, 0.06f, 0f);
                AddPixelShardLine(result, parent, "ImpactGlowW", new Vector2(-18f, 0f), new Vector2(-42f, 0f), color, 3, 5f, 0.08f, 0f);
                AddPixelDustBurst(result, parent, "ImpactGlowDust", Vector2.zero, Color.Lerp(color, Color.white, 0.18f), 8, 30f, 0.03f);
                return result;
            }

            if (IsWindVfx(vfx))
            {
                AddEnergyImpactBurst(result, parent, "WindImpact", color);
                return result;
            }

            if (IsProjectileVfx(vfx))
            {
                AddEnergyImpactBurst(result, parent, "ProjectileImpact", color);
                return result;
            }

            var hot = Color.Lerp(color, Color.white, 0.35f);
            AddPixelShardLine(result, parent, "ImpactHitFlash", new Vector2(-52f, 8f), new Vector2(18f, 0f), hot, 9, 12f, 0f, -8f);
            AddPixelShardLine(result, parent, "ImpactHitCrackA", new Vector2(6f, 0f), new Vector2(88f, 32f), color, 8, 11f, 0.02f, 18f);
            AddPixelShardLine(result, parent, "ImpactHitCrackB", new Vector2(4f, -2f), new Vector2(78f, -38f), color, 8, 11f, 0.03f, -24f);
            AddPixelDustBurst(result, parent, "ImpactHitChip", new Vector2(4f, 0f), hot, 20, 82f, 0.03f);
            return result;
        }

        private List<EffectParticle> CreateProjectilePixels(RectTransform parent, SkillBattleVfx vfx, Color color)
        {
            var result = new List<EffectParticle>();
            if (IsWindVfx(vfx))
            {
                AddEnergyBallProjectile(result, parent, "WindEnergyBall", color);
                return result;
            }

            if (vfx != null && vfx.ThemeTag == "Beam")
            {
                AddPixelShardLine(result, parent, "BeamCore", new Vector2(-18f, 0f), new Vector2(32f, 0f), Color.Lerp(color, Color.white, 0.24f), 8, 7f, 0f, 0f);
                AddPixelShardLine(result, parent, "BeamSparkA", new Vector2(-24f, 8f), new Vector2(-46f, 10f), color, 4, 5f, 0.02f, 0f);
                AddPixelShardLine(result, parent, "BeamSparkB", new Vector2(-14f, -8f), new Vector2(-40f, -10f), color, 4, 5f, 0.05f, 0f);
                AddPixelDustBurst(result, parent, "BeamDust", new Vector2(-8f, 0f), color, 5, 18f, 0.04f);
                return result;
            }

            if (vfx != null && vfx.ThemeTag == "BladeWave")
            {
                AddPixelShardLine(result, parent, "BladeCore", new Vector2(-10f, 0f), new Vector2(30f, -2f), Color.Lerp(color, Color.white, 0.15f), 6, 8f, 0f, -12f);
                AddPixelShardLine(result, parent, "BladeTailA", new Vector2(-18f, 9f), new Vector2(-42f, 13f), color, 4, 5f, 0.03f, -12f);
                AddPixelShardLine(result, parent, "BladeTailB", new Vector2(-22f, -7f), new Vector2(-44f, -10f), color, 4, 5f, 0.06f, -12f);
                AddPixelDustBurst(result, parent, "BladeDust", new Vector2(10f, -2f), color, 4, 18f, 0.04f);
                return result;
            }

            AddEnergyBallProjectile(result, parent, "EnergyBall", color);
            return result;
        }

        private List<EffectParticle> CreateDropPixels(RectTransform parent, SkillBattleVfx vfx, Color color)
        {
            var result = new List<EffectParticle>();
            if (vfx != null && vfx.Element == RuntimeGameRules.ElementFire)
            {
                AddElementDropMeteor(result, parent, color);
                return result;
            }

            if (vfx != null && vfx.Element == RuntimeGameRules.ElementWater)
            {
                AddElementDropIce(result, parent, color);
                return result;
            }

            if (vfx != null && vfx.Element == RuntimeGameRules.ElementWind)
            {
                AddElementDropGale(result, parent, color);
                return result;
            }

            AddElementDropMeteor(result, parent, color);
            return result;
        }

        private void AddElementDropMeteor(List<EffectParticle> result, RectTransform parent, Color color)
        {
            var hot = Color.Lerp(color, Color.white, 0.35f);
            result.Add(CreateSkillPixel(parent, "MeteorCoreA", new Vector2(-12f, -18f), new Vector2(4f, 18f), new Vector2(15f, 15f), hot, 0f, 45f));
            result.Add(CreateSkillPixel(parent, "MeteorCoreB", new Vector2(4f, -12f), new Vector2(16f, 12f), new Vector2(14f, 14f), color, 0.012f, 24f));
            result.Add(CreateSkillPixel(parent, "MeteorCoreC", new Vector2(18f, -4f), new Vector2(28f, 16f), new Vector2(12f, 12f), Color.Lerp(color, Color.white, 0.10f), 0.024f, 12f));
            result.Add(CreateSkillPixel(parent, "MeteorCoreD", new Vector2(-26f, -4f), new Vector2(-38f, -18f), new Vector2(12f, 12f), Color.Lerp(color, Color.black, 0.12f), 0.04f, -18f));
            AddPixelShardLine(result, parent, "MeteorFlameA", new Vector2(-4f, 18f), new Vector2(-20f, 72f), hot, 7, 11f, 0.02f, 72f);
            AddPixelShardLine(result, parent, "MeteorFlameB", new Vector2(12f, 16f), new Vector2(36f, 64f), color, 7, 10f, 0.04f, 58f);
            AddPixelDustBurst(result, parent, "MeteorEmber", new Vector2(0f, 10f), hot, 12, 42f, 0.05f);
        }

        private void AddElementDropIce(List<EffectParticle> result, RectTransform parent, Color color)
        {
            var hot = Color.Lerp(color, Color.white, 0.42f);
            result.Add(CreateSkillPixel(parent, "IceBlockCoreA", new Vector2(-5f, -12f), new Vector2(-2f, 20f), new Vector2(14f, 18f), hot, 0f, 0f));
            result.Add(CreateSkillPixel(parent, "IceBlockCoreB", new Vector2(8f, -6f), new Vector2(8f, 18f), new Vector2(13f, 17f), Color.Lerp(color, Color.white, 0.24f), 0.014f, 0f));
            result.Add(CreateSkillPixel(parent, "IceBlockLeft", new Vector2(-20f, -2f), new Vector2(-30f, -18f), new Vector2(12f, 17f), color, 0.025f, -20f));
            result.Add(CreateSkillPixel(parent, "IceBlockRight", new Vector2(20f, -2f), new Vector2(30f, -18f), new Vector2(12f, 17f), Color.Lerp(color, Color.white, 0.18f), 0.04f, 20f));
            AddPixelShardLine(result, parent, "IceShardTrailA", new Vector2(-4f, 24f), new Vector2(-18f, 74f), hot, 7, 10f, 0.02f, 76f);
            AddPixelShardLine(result, parent, "IceShardTrailB", new Vector2(10f, 18f), new Vector2(32f, 68f), color, 7, 10f, 0.04f, 58f);
            AddPixelDustBurst(result, parent, "IceChip", Vector2.zero, hot, 12, 38f, 0.04f);
        }

        private void AddElementDropGale(List<EffectParticle> result, RectTransform parent, Color color)
        {
            var hot = Color.Lerp(color, Color.white, 0.34f);
            result.Add(CreateSkillPixel(parent, "GaleWoodCoreA", new Vector2(-4f, -14f), new Vector2(4f, 16f), new Vector2(12f, 19f), Color.Lerp(color, Color.black, 0.10f), 0f, -18f));
            result.Add(CreateSkillPixel(parent, "GaleWoodCoreB", new Vector2(8f, -2f), new Vector2(14f, 20f), new Vector2(11f, 17f), color, 0.014f, -18f));
            result.Add(CreateSkillPixel(parent, "GaleWoodCapA", new Vector2(-18f, -4f), new Vector2(-30f, -14f), new Vector2(12f, 13f), hot, 0.025f, 25f));
            result.Add(CreateSkillPixel(parent, "GaleWoodCapB", new Vector2(18f, 4f), new Vector2(34f, -6f), new Vector2(11f, 13f), color, 0.04f, -30f));
            AddPixelShardLine(result, parent, "GaleBladeA", new Vector2(-32f, 16f), new Vector2(42f, 46f), hot, 8, 10f, 0.02f, 24f);
            AddPixelShardLine(result, parent, "GaleBladeB", new Vector2(30f, 0f), new Vector2(-46f, 52f), color, 8, 10f, 0.04f, -28f);
            AddPixelDustBurst(result, parent, "GaleLeaf", Vector2.zero, hot, 13, 44f, 0.05f);
        }

        private void AddPixelShardLine(
            List<EffectParticle> result,
            RectTransform parent,
            string name,
            Vector2 start,
            Vector2 end,
            Color color,
            int count,
            float pixelSize,
            float delay,
            float rotation)
        {
            var total = Math.Max(1, count);
            var direction = end - start;
            var perpendicular = direction.sqrMagnitude > 0.01f
                ? new Vector2(-direction.y, direction.x).normalized
                : Vector2.up;
            for (var i = 0; i < total; i++)
            {
                var k = total == 1 ? 0.5f : i / (float)(total - 1);
                var jitter = perpendicular * (((i % 2) * 2f - 1f) * (2f + i % 3));
                var pieceStart = Vector2.Lerp(start, end, k * 0.62f) + jitter * 0.45f;
                var pieceEnd = Vector2.Lerp(start, end, Mathf.Clamp01(k + 0.18f)) + jitter;
                var size = Mathf.Max(3f, pixelSize - i * 0.7f);
                var shade = i % 2 == 0 ? Color.Lerp(color, Color.white, 0.18f) : Color.Lerp(color, Color.black, 0.10f);
                result.Add(CreateSkillPixel(parent, name + i, pieceStart, pieceEnd, new Vector2(size, Mathf.Max(3f, size * 0.55f)), shade, delay + i * 0.012f, rotation));
            }
        }

        private void AddPixelDustBurst(
            List<EffectParticle> result,
            RectTransform parent,
            string name,
            Vector2 center,
            Color color,
            int count,
            float radius,
            float delay)
        {
            var total = Math.Max(1, count);
            for (var i = 0; i < total; i++)
            {
                var angle = (Mathf.PI * 2f * i / total) + (i % 2) * 0.27f;
                var distance = radius * (0.46f + (i % 4) * 0.13f);
                var end = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                var start = center + end.normalized * 4f;
                var size = 7f + i % 3 * 1.5f;
                var shade = i % 2 == 0 ? Color.Lerp(color, Color.white, 0.24f) : color;
                result.Add(CreateSkillPixel(parent, name + i, start, end, new Vector2(size, size), shade, delay + i * 0.009f, 0f));
            }
        }

        private void AddEnergyBallProjectile(List<EffectParticle> result, RectTransform parent, string name, Color color)
        {
            var hot = Color.Lerp(color, Color.white, 0.48f);
            var dim = new Color(color.r, color.g, color.b, 0.58f);
            result.Add(CreateSkillPixel(parent, name + "GlowBackA", new Vector2(-14f, -10f), new Vector2(-12f, -8f), new Vector2(16f, 16f), dim, 0f, 45f));
            result.Add(CreateSkillPixel(parent, name + "GlowBackB", new Vector2(2f, -14f), new Vector2(4f, -12f), new Vector2(15f, 15f), dim, 0.008f, 45f));
            result.Add(CreateSkillPixel(parent, name + "GlowBackC", new Vector2(14f, 10f), new Vector2(16f, 10f), new Vector2(16f, 16f), dim, 0.016f, 45f));
            result.Add(CreateSkillPixel(parent, name + "CoreA", new Vector2(6f, -8f), new Vector2(12f, -6f), new Vector2(15f, 15f), hot, 0f, 45f));
            result.Add(CreateSkillPixel(parent, name + "CoreB", new Vector2(18f, 8f), new Vector2(24f, 8f), new Vector2(14f, 14f), color, 0.015f, 45f));
            result.Add(CreateSkillPixel(parent, name + "CoreC", new Vector2(18f, -2f), new Vector2(24f, -1f), new Vector2(12f, 12f), Color.Lerp(hot, Color.white, 0.18f), 0.024f, 45f));
            result.Add(CreateSkillPixel(parent, name + "Center", new Vector2(16f, 0f), new Vector2(22f, 0f), new Vector2(12f, 12f), Color.Lerp(hot, Color.white, 0.28f), 0f, 0f));
            result.Add(CreateSkillPixel(parent, name + "RimN", new Vector2(10f, 24f), new Vector2(16f, 26f), new Vector2(16f, 7f), color, 0.015f, 0f));
            result.Add(CreateSkillPixel(parent, name + "RimS", new Vector2(10f, -24f), new Vector2(16f, -26f), new Vector2(16f, 7f), color, 0.03f, 0f));
            result.Add(CreateSkillPixel(parent, name + "RimE", new Vector2(32f, 0f), new Vector2(40f, 0f), new Vector2(8f, 16f), hot, 0.01f, 0f));
            result.Add(CreateSkillPixel(parent, name + "TailA", new Vector2(-24f, 10f), new Vector2(-72f, 18f), new Vector2(14f, 8f), color, 0.035f, 0f));
            result.Add(CreateSkillPixel(parent, name + "TailB", new Vector2(-26f, -9f), new Vector2(-80f, -17f), new Vector2(13f, 8f), Color.Lerp(color, Color.white, 0.20f), 0.055f, 0f));
            result.Add(CreateSkillPixel(parent, name + "TailC", new Vector2(-10f, 0f), new Vector2(-54f, 0f), new Vector2(12f, 7f), hot, 0.075f, 0f));
            AddPixelDustBurst(result, parent, name + "Spark", new Vector2(-8f, 0f), hot, 10, 30f, 0.04f);
        }

        private void AddEnergyImpactBurst(List<EffectParticle> result, RectTransform parent, string name, Color color)
        {
            var hot = Color.Lerp(color, Color.white, 0.50f);
            var dim = new Color(color.r, color.g, color.b, 0.55f);
            AddPixelDustBurst(result, parent, name + "FlashBack", Vector2.zero, dim, 22, 68f, 0f);
            result.Add(CreateSkillPixel(parent, name + "FlashCoreA", new Vector2(-14f, -8f), new Vector2(-4f, -2f), new Vector2(16f, 16f), hot, 0f, 45f));
            result.Add(CreateSkillPixel(parent, name + "FlashCoreB", new Vector2(2f, -10f), new Vector2(0f, -4f), new Vector2(14f, 14f), hot, 0.006f, 45f));
            result.Add(CreateSkillPixel(parent, name + "FlashCoreC", new Vector2(12f, 8f), new Vector2(4f, 2f), new Vector2(15f, 15f), hot, 0.012f, 45f));
            result.Add(CreateSkillPixel(parent, name + "FlashCoreD", new Vector2(-2f, 10f), new Vector2(2f, 4f), new Vector2(13f, 13f), color, 0.018f, 45f));
            result.Add(CreateSkillPixel(parent, name + "WhiteFlashA", new Vector2(-8f, 8f), Vector2.zero, new Vector2(13f, 13f), Color.Lerp(hot, Color.white, 0.55f), 0f, 45f));
            result.Add(CreateSkillPixel(parent, name + "WhiteFlashB", new Vector2(10f, -6f), Vector2.zero, new Vector2(13f, 13f), Color.Lerp(hot, Color.white, 0.55f), 0.012f, 45f));
            AddPixelShardLine(result, parent, name + "BurstE", new Vector2(-16f, 0f), new Vector2(118f, 0f), hot, 12, 13f, 0.02f, 0f);
            AddPixelShardLine(result, parent, name + "BurstW", new Vector2(16f, 0f), new Vector2(-118f, 0f), color, 12, 13f, 0.03f, 0f);
            AddPixelShardLine(result, parent, name + "BurstN", new Vector2(0f, -12f), new Vector2(0f, 112f), hot, 11, 12f, 0.045f, 90f);
            AddPixelShardLine(result, parent, name + "BurstS", new Vector2(0f, 12f), new Vector2(0f, -112f), color, 11, 12f, 0.06f, 90f);
            AddPixelShardLine(result, parent, name + "BurstSlashA", new Vector2(-82f, 56f), new Vector2(86f, -60f), hot, 10, 11f, 0.025f, -34f);
            AddPixelShardLine(result, parent, name + "BurstSlashB", new Vector2(-78f, -54f), new Vector2(84f, 58f), color, 10, 11f, 0.04f, 34f);
            AddPixelDustBurst(result, parent, name + "Fragments", Vector2.zero, hot, 24, 90f, 0.055f);
        }

        private EffectParticle CreateSkillPixel(RectTransform parent, string name, Vector2 start, Vector2 end, Vector2 size, Color color, float delay, float rotation)
        {
            var particle = CreatePanel(parent, name, color);
            particle.GetComponent<Image>().raycastTarget = false;
            particle.anchorMin = new Vector2(0.5f, 0.5f);
            particle.anchorMax = new Vector2(0.5f, 0.5f);
            particle.pivot = new Vector2(0.5f, 0.5f);
            particle.sizeDelta = size;
            particle.anchoredPosition = start;
            particle.localEulerAngles = new Vector3(0f, 0f, rotation);
            var layout = particle.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return new EffectParticle
            {
                Rect = particle,
                Image = particle.GetComponent<Image>(),
                Start = start,
                End = end,
                Color = color,
                Delay = delay,
                StartScale = 0.82f,
                EndScale = 1.08f,
                Rotation = rotation,
            };
        }

        private static void UpdateSkillVfxParticles(List<EffectParticle> particles, float t, float alpha)
        {
            if (particles == null)
            {
                return;
            }

            foreach (var particle in particles)
            {
                if (particle == null || particle.Rect == null || particle.Image == null)
                {
                    continue;
                }

                var localT = Mathf.Clamp01((t - particle.Delay) / Math.Max(0.01f, 1f - particle.Delay));
                particle.Rect.anchoredPosition = Vector2.Lerp(particle.Start, particle.End, EaseOut(localT));
                particle.Rect.localScale = Vector3.one * Mathf.Lerp(particle.StartScale, particle.EndScale, Mathf.Sin(localT * Mathf.PI));
                var c = particle.Color;
                particle.Image.color = new Color(c.r, c.g, c.b, alpha * (1f - localT * 0.25f));
            }
        }

        private Color SkillVfxColor(SkillBattleVfx vfx)
        {
            var baseColor = ElementIconColor(vfx == null ? RuntimeGameRules.ElementWater : vfx.Element);
            if (vfx != null && vfx.ImpactTag == "HealGlow")
            {
                return Color.Lerp(baseColor, new Color(0.50f, 1f, 0.58f, 1f), 0.45f);
            }

            if (vfx != null && vfx.ImpactTag == "CleanseGlow")
            {
                return Color.Lerp(baseColor, new Color(1f, 0.92f, 0.58f, 1f), 0.50f);
            }

            if (vfx != null && vfx.ImpactTag == "DebuffMark")
            {
                return Color.Lerp(baseColor, new Color(0.64f, 0.24f, 1f, 1f), 0.42f);
            }

            return baseColor;
        }

        private IEnumerator CombatSpriteSequenceEffect(RectTransform parent, string prefix, float duration)
        {
            if (parent == null || !battleEffectFrames.TryGetValue(prefix, out var frames) || frames.Count == 0)
            {
                yield return new WaitForSeconds(duration);
                yield break;
            }

            var effectObject = new GameObject(prefix + "Effect", typeof(RectTransform), typeof(Image));
            effectObject.transform.SetParent(parent, false);
            effectObject.transform.SetAsLastSibling();
            var rect = effectObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(PlaneBattleFeedbackLayerSize, PlaneBattleFeedbackLayerSize);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one * PlaneBattleFeedbackScale;
            var layout = effectObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var image = effectObject.GetComponent<Image>();
            image.sprite = frames[0];
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = false;

            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (image == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                var frameIndex = Mathf.Min(frames.Count - 1, Mathf.FloorToInt(normalized * frames.Count));
                image.sprite = frames[frameIndex];

                var alpha = normalized < 0.86f ? 1f : 1f - Mathf.Clamp01((normalized - 0.86f) / 0.14f);
                image.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }

            if (effectObject != null)
            {
                Destroy(effectObject);
            }
        }

        private void AddHitExplosionCircle(RectTransform parent, string name, float size, Color color)
        {
            var ring = CreatePanel(parent, name, color);
            ring.anchorMin = new Vector2(0.5f, 0.5f);
            ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.sizeDelta = new Vector2(size, size);
            ring.anchoredPosition = Vector2.zero;
            ring.localScale = Vector3.one * 0.12f;
            var image = ring.GetComponent<Image>();
            image.sprite = GetHitExplosionCircleSprite();
            image.raycastTarget = false;
            var layout = ring.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
        }

        private void UpdateHitExplosionCircles(RectTransform effect, float t)
        {
            UpdateHitExplosionCircle(effect.Find("HitExplosionRingA") as RectTransform, t, 2.0f, 0.00f);
            UpdateHitExplosionCircle(effect.Find("HitExplosionRingB") as RectTransform, t, 1.6f, 0.05f);
        }

        private static void UpdateHitExplosionCircle(RectTransform ring, float t, float maxScale, float delay)
        {
            if (ring == null)
            {
                return;
            }

            var localT = Mathf.Clamp01((t - delay) / 0.42f);
            var eased = EaseOutCubic(localT);
            ring.localScale = Vector3.one * Mathf.LerpUnclamped(0.12f, maxScale, eased);
            var image = ring.GetComponent<Image>();
            if (image != null)
            {
                var color = image.color;
                image.color = new Color(color.r, color.g, color.b, 1f - EaseIn(localT));
            }
        }

        private List<EffectParticle> CreateHitEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var center = Vector2.zero;
            var colors = new[]
            {
                new Color(1f, 0.20f, 0.12f, 1f),
                new Color(0.88f, 0.04f, 0.06f, 1f),
                new Color(0.62f, 0.00f, 0.03f, 1f),
            };
            var ends = new[]
            {
                new Vector2(-76f, 26f), new Vector2(-54f, 58f), new Vector2(-24f, 74f),
                new Vector2(28f, 72f), new Vector2(64f, 48f), new Vector2(82f, 12f),
                new Vector2(70f, -38f), new Vector2(26f, -66f), new Vector2(-22f, -62f),
                new Vector2(-68f, -28f), new Vector2(-90f, 0f), new Vector2(90f, 34f),
                new Vector2(-34f, 8f), new Vector2(36f, -10f), new Vector2(8f, 86f),
                new Vector2(-8f, -82f),
            };

            for (var i = 0; i < ends.Length; i++)
            {
                var size = i % 3 == 0 ? 13f : i % 3 == 1 ? 11f : 9f;
                result.Add(CreateEffectParticle(parent, "HitPixel" + i, center, ends[i], size, colors[i % colors.Length], i * 0.01f, 1.1f, 0.2f));
            }

            result.Add(CreateEffectParticle(parent, "HitCenterA", new Vector2(-10f, 0f), new Vector2(-2f, 0f), 14f, new Color(1f, 0.10f, 0.10f, 1f), 0f, 0.8f, 1.35f));
            result.Add(CreateEffectParticle(parent, "HitCenterB", new Vector2(8f, -4f), new Vector2(1f, -1f), 12f, new Color(0.74f, 0.00f, 0.04f, 1f), 0.012f, 0.8f, 1.2f));
            result.Add(CreateEffectParticle(parent, "HitCenterC", new Vector2(2f, 8f), new Vector2(0f, 2f), 10f, new Color(1f, 0.36f, 0.18f, 1f), 0.024f, 0.8f, 1.18f));
            return result;
        }

        private List<EffectParticle> CreateHealEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(0.32f, 1f, 0.45f, 1f),
                new Color(0.66f, 1f, 0.58f, 1f),
                new Color(0.86f, 1f, 0.52f, 1f),
            };
            var starts = new[]
            {
                new Vector2(-68f, -26f), new Vector2(-44f, -44f), new Vector2(-16f, -52f),
                new Vector2(18f, -50f), new Vector2(50f, -34f), new Vector2(72f, -12f),
                new Vector2(-54f, 12f), new Vector2(56f, 16f), new Vector2(-28f, 34f), new Vector2(30f, 38f),
                new Vector2(-8f, -70f), new Vector2(8f, -72f), new Vector2(-74f, -2f), new Vector2(78f, 4f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var end = starts[i] * 0.14f + new Vector2(0f, 46f + i % 4 * 5f);
                var size = i % 4 == 0 ? 16f : i % 4 == 1 ? 14f : i % 4 == 2 ? 12f : 10f;
                var particle = CreateEffectParticle(parent, "HealCross" + i, starts[i], end, size, colors[i % colors.Length], i * 0.018f, 0.65f, 1.25f);
                particle.Image.sprite = GetHealCrossSprite();
                result.Add(particle);
            }

            var core = CreateEffectParticle(parent, "HealCrossCoreA", new Vector2(-5f, 0f), new Vector2(-2f, 58f), 17f, new Color(0.58f, 1f, 0.62f, 1f), 0f, 0.8f, 1.35f);
            core.Image.sprite = GetHealCrossSprite();
            result.Add(core);

            var coreB = CreateEffectParticle(parent, "HealCrossCoreB", new Vector2(7f, -3f), new Vector2(3f, 54f), 14f, new Color(0.78f, 1f, 0.58f, 1f), 0.018f, 0.8f, 1.25f);
            coreB.Image.sprite = GetHealCrossSprite();
            result.Add(coreB);
            return result;
        }

        private List<EffectParticle> CreateBuffEffectParticles(RectTransform parent, string feedbackKind)
        {
            var result = new List<EffectParticle>();
            var colors = ResolveBuffFeedbackColors(feedbackKind);
            var starts = new[]
            {
                new Vector2(-58f, 22f), new Vector2(-32f, -28f), new Vector2(0f, -46f),
                new Vector2(34f, -24f), new Vector2(58f, 18f), new Vector2(32f, 46f),
                new Vector2(-30f, 48f), new Vector2(-76f, -2f), new Vector2(76f, 0f),
                new Vector2(-12f, 12f), new Vector2(16f, 16f), new Vector2(0f, 0f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var lift = feedbackKind == "BuffSpeed" ? 62f : feedbackKind == "BuffProtect" ? 30f : 44f;
                var spread = feedbackKind == "BuffProtect" ? 0.28f : 0.42f;
                var end = starts[i] * spread + new Vector2(0f, lift + i % 3 * 10f);
                var size = i % 3 == 0 ? 18f : i % 3 == 1 ? 13f : 10f;
                var particle = CreateEffectParticle(parent, "BuffDiamond" + i, starts[i], end, size, colors[i % colors.Length], i * 0.02f, 0.55f, 1.25f);
                particle.Image.sprite = GetBuffDiamondSprite();
                result.Add(particle);
            }

            return result;
        }

        private List<EffectParticle> CreateReviveEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(1f, 0.08f, 0.10f, 1f),
                new Color(1f, 0.22f, 0.28f, 1f),
                new Color(0.78f, 0.00f, 0.08f, 1f),
            };
            var starts = new[]
            {
                new Vector2(-64f, -34f), new Vector2(-40f, -58f), new Vector2(-12f, -70f),
                new Vector2(18f, -66f), new Vector2(48f, -48f), new Vector2(70f, -20f),
                new Vector2(-70f, 0f), new Vector2(68f, 8f), new Vector2(-44f, 28f),
                new Vector2(42f, 34f), new Vector2(-18f, 12f), new Vector2(18f, 8f),
                new Vector2(0f, -28f), new Vector2(-8f, 42f), new Vector2(10f, 48f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var end = starts[i] * 0.22f + new Vector2(0f, 78f + i % 4 * 11f);
                var size = i % 4 == 0 ? 16f : i % 4 == 1 ? 14f : i % 4 == 2 ? 12f : 10f;
                var particle = CreateEffectParticle(parent, "ReviveHeart" + i, starts[i], end, size, colors[i % colors.Length], i * 0.016f, 0.55f, 1.28f);
                particle.Image.sprite = GetReviveHeartSprite();
                result.Add(particle);
            }

            return result;
        }

        private List<EffectParticle> CreateDebuffEffectParticles(RectTransform parent, string feedbackKind)
        {
            var result = new List<EffectParticle>();
            var colors = ResolveDebuffFeedbackColors(feedbackKind);
            var starts = new[]
            {
                new Vector2(-62f, 38f), new Vector2(-32f, 54f), new Vector2(0f, 62f),
                new Vector2(34f, 54f), new Vector2(64f, 36f), new Vector2(-46f, 8f),
                new Vector2(48f, 10f), new Vector2(-18f, 26f), new Vector2(20f, 28f),
                new Vector2(-72f, 0f), new Vector2(74f, 2f), new Vector2(0f, 18f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var fall = feedbackKind == "DebuffControl" ? -38f : -74f;
                var spread = feedbackKind == "DebuffVulnerable" ? 1.05f : feedbackKind == "DebuffControl" ? 0.48f : 0.78f;
                var end = starts[i] * spread + new Vector2(0f, fall - i % 3 * 10f);
                var size = i % 3 == 0 ? 20f : i % 3 == 1 ? 15f : 11f;
                var particle = CreateEffectParticle(parent, "DebuffMark" + i, starts[i], end, size, colors[i % colors.Length], i * 0.018f, 0.85f, 0.75f);
                particle.Image.sprite = GetDebuffMarkSprite();
                result.Add(particle);
            }

            return result;
        }

        private static Color[] ResolveBuffFeedbackColors(string feedbackKind)
        {
            switch (feedbackKind)
            {
                case "BuffAttack":
                    return new[]
                    {
                        new Color(1f, 0.48f, 0.16f, 1f),
                        new Color(1f, 0.74f, 0.24f, 1f),
                        new Color(1f, 0.92f, 0.52f, 1f),
                    };
                case "BuffSpeed":
                    return new[]
                    {
                        new Color(0.24f, 0.92f, 0.72f, 1f),
                        new Color(0.44f, 1f, 0.92f, 1f),
                        new Color(0.74f, 1f, 0.84f, 1f),
                    };
                case "BuffGuard":
                case "BuffProtect":
                    return new[]
                    {
                        new Color(0.30f, 0.58f, 1f, 1f),
                        new Color(0.52f, 0.82f, 1f, 1f),
                        new Color(0.86f, 0.96f, 1f, 1f),
                    };
                case "BuffRegen":
                    return new[]
                    {
                        new Color(0.34f, 1f, 0.38f, 1f),
                        new Color(0.70f, 1f, 0.44f, 1f),
                        new Color(0.90f, 1f, 0.64f, 1f),
                    };
                default:
                    return new[]
                    {
                        new Color(0.24f, 0.56f, 1f, 1f),
                        new Color(0.48f, 0.82f, 1f, 1f),
                        new Color(0.78f, 0.94f, 1f, 1f),
                    };
            }
        }

        private static Color[] ResolveDebuffFeedbackColors(string feedbackKind)
        {
            switch (feedbackKind)
            {
                case "DebuffAttack":
                    return new[]
                    {
                        new Color(0.92f, 0.16f, 0.16f, 1f),
                        new Color(1f, 0.36f, 0.24f, 1f),
                        new Color(0.68f, 0.06f, 0.10f, 1f),
                    };
                case "DebuffSpeed":
                    return new[]
                    {
                        new Color(0.38f, 0.72f, 1f, 1f),
                        new Color(0.60f, 0.88f, 1f, 1f),
                        new Color(0.26f, 0.46f, 0.92f, 1f),
                    };
                case "DebuffPoison":
                    return new[]
                    {
                        new Color(0.26f, 0.82f, 0.20f, 1f),
                        new Color(0.58f, 1f, 0.28f, 1f),
                        new Color(0.16f, 0.54f, 0.18f, 1f),
                    };
                case "DebuffControl":
                    return new[]
                    {
                        new Color(0.86f, 0.84f, 1f, 1f),
                        new Color(0.72f, 0.62f, 1f, 1f),
                        new Color(0.48f, 0.32f, 0.92f, 1f),
                    };
                case "DebuffVulnerable":
                    return new[]
                    {
                        new Color(1f, 0.18f, 0.48f, 1f),
                        new Color(1f, 0.48f, 0.70f, 1f),
                        new Color(0.74f, 0.06f, 0.30f, 1f),
                    };
                default:
                    return new[]
                    {
                        new Color(0.70f, 0.28f, 1f, 1f),
                        new Color(0.88f, 0.42f, 1f, 1f),
                        new Color(0.54f, 0.18f, 0.92f, 1f),
                    };
            }
        }

        private EffectParticle CreateEffectParticle(
            RectTransform parent,
            string name,
            Vector2 start,
            Vector2 end,
            float size,
            Color color,
            float delay,
            float startScale,
            float endScale)
        {
            var particle = CreatePanel(parent, name, color);
            particle.GetComponent<Image>().raycastTarget = false;
            particle.anchorMin = new Vector2(0.5f, 0.5f);
            particle.anchorMax = new Vector2(0.5f, 0.5f);
            particle.pivot = new Vector2(0.5f, 0.5f);
            particle.sizeDelta = new Vector2(size, size);
            particle.anchoredPosition = start;
            var layout = particle.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return new EffectParticle
            {
                Rect = particle,
                Image = particle.GetComponent<Image>(),
                Start = start,
                End = end,
                Color = color,
                Delay = delay,
                StartScale = startScale,
                EndScale = endScale,
            };
        }

        private IEnumerator FloatingNumber(RectTransform parent, string value, Color color, int fontSize = 52, int floatingSlot = 0)
        {
            if (parent == null)
            {
                yield break;
            }

            var delay = GetFloatingSlotDelay(floatingSlot);
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var text = AddText(parent, value, fontSize, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = text.rectTransform;
            rect.localScale = ReadableFloatingTextScale(parent);
            var layout = rect.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.ignoreLayout = true;
            }

            rect.anchorMin = new Vector2(0.05f, 0.45f);
            rect.anchorMax = new Vector2(0.95f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var slotOffset = GetFloatingSlotOffset(floatingSlot);
            var duration = 1.2f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (rect == null || text == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                rect.anchoredPosition = slotOffset * 0.72f + new Vector2(0f, elapsed / duration * 38f);
                text.color = new Color(color.r, color.g, color.b, 1f - elapsed / duration);
                yield return null;
            }

            if (text != null)
            {
                Destroy(text.gameObject);
            }
        }

        private static Vector3 ReadableFloatingTextScale(RectTransform parent)
        {
            if (parent == null || parent.lossyScale.x >= 0f)
            {
                return Vector3.one;
            }

            return new Vector3(-1f, 1f, 1f);
        }

        private IEnumerator DamageFloatingNumber(RectTransform parent, string value, Color color, int floatingSlot = 0)
        {
            if (parent == null)
            {
                yield break;
            }

            var delay = GetFloatingSlotDelay(floatingSlot);
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var text = AddText(parent, value, PlaneBattleDamageTextFontSize, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.transform.SetAsLastSibling();
            var rect = text.rectTransform;
            var layout = rect.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.ignoreLayout = true;
            }

            rect.anchorMin = new Vector2(0.05f, 0.42f);
            rect.anchorMax = new Vector2(0.95f, 0.98f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var slotOffset = GetFloatingSlotOffset(floatingSlot);
            var sideOffset = GetFloatingNumberSideOffset(value) + slotOffset.x;
            var start = new Vector2(sideOffset * 0.18f, -10f);
            var pop = new Vector2(sideOffset * 0.78f, 22f + slotOffset.y * 0.72f);
            var drift = new Vector2(sideOffset * 0.46f, 64f + slotOffset.y * 0.72f);
            var duration = 1.05f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (rect == null || text == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (t < 0.18f)
                {
                    var k = EaseOutBack(t / 0.18f);
                    rect.anchoredPosition = Vector2.LerpUnclamped(start, pop, k);
                    rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.48f, 1.26f, k);
                    text.color = new Color(color.r, color.g, color.b, 1f);
                }
                else if (t < 0.38f)
                {
                    var k = EaseOut((t - 0.18f) / 0.20f);
                    rect.anchoredPosition = Vector2.Lerp(pop, pop + new Vector2(0f, 7f), k);
                    rect.localScale = Vector3.one * Mathf.Lerp(1.26f, 0.98f, k);
                    text.color = new Color(color.r, color.g, color.b, 1f);
                }
                else
                {
                    var k = Mathf.Clamp01((t - 0.38f) / 0.62f);
                    rect.anchoredPosition = Vector2.Lerp(pop + new Vector2(0f, 7f), drift, EaseOut(k));
                    rect.localScale = Vector3.one * Mathf.Lerp(0.98f, 0.76f, k);
                    var alpha = 1f - EaseIn(k);
                    text.color = new Color(color.r, color.g, color.b, alpha);
                }

                yield return null;
            }

            if (text != null)
            {
                Destroy(text.gameObject);
            }
        }

        private IEnumerator CriticalDamageFloatingNumber(RectTransform parent, string value, int floatingSlot = 0)
        {
            if (parent == null)
            {
                yield break;
            }

            var delay = GetFloatingSlotDelay(floatingSlot);
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var group = CreateContainer(parent, "CriticalDamageNumber");
            var groupLayout = group.gameObject.AddComponent<LayoutElement>();
            groupLayout.ignoreLayout = true;
            group.anchorMin = new Vector2(0.5f, 0.62f);
            group.anchorMax = new Vector2(0.5f, 0.62f);
            group.pivot = new Vector2(0.5f, 0.5f);
            group.sizeDelta = new Vector2(260f, 82f);

            var iconObject = new GameObject("CriticalIcon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(group, false);
            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(42f, 42f);
            iconRect.anchoredPosition = new Vector2(42f, 0f);
            var iconImage = iconObject.GetComponent<Image>();
            iconImage.sprite = icons.TryGetValue("crit", out var critSprite) ? critSprite : icons["stat_atk"];
            iconImage.color = new Color(1f, 0.86f, 0.20f, 1f);

            var text = AddText(group, value, PlaneBattleCriticalTextFontSize, FontStyle.Bold, new Color(1f, 0.94f, 0.08f, 1f), TextAnchor.MiddleCenter);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.transform.SetAsLastSibling();
            var textRect = text.rectTransform;
            var textLayout = textRect.GetComponent<LayoutElement>();
            if (textLayout != null)
            {
                textLayout.ignoreLayout = true;
            }

            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(220f, 78f);
            textRect.anchoredPosition = new Vector2(-30f, 0f);

            group.transform.SetAsLastSibling();
            var slotOffset = GetFloatingSlotOffset(floatingSlot);
            var sideOffset = GetFloatingNumberSideOffset(value) * 0.92f + slotOffset.x;
            var start = new Vector2(sideOffset * 0.16f, -18f);
            var pop = new Vector2(sideOffset * 0.80f, 34f + slotOffset.y * 0.72f);
            var slam = pop + new Vector2(sideOffset * 0.12f, 14f);
            var drift = new Vector2(sideOffset * 0.30f, 82f + slotOffset.y * 0.72f);
            var duration = 1.22f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (group == null || text == null || iconRect == null || iconImage == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (t < 0.16f)
                {
                    var k = EaseOutBack(t / 0.16f);
                    group.anchoredPosition = Vector2.LerpUnclamped(start, pop, k);
                    group.localScale = Vector3.one * Mathf.LerpUnclamped(0.36f, 1.55f, k);
                    iconRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(-22f, 10f, k));
                    SetCriticalFloatingAlpha(text, iconImage, 1f);
                }
                else if (t < 0.34f)
                {
                    var k = EaseOut((t - 0.16f) / 0.18f);
                    group.anchoredPosition = Vector2.Lerp(pop, slam, k);
                    group.localScale = Vector3.one * Mathf.Lerp(1.55f, 1.08f, k);
                    iconRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(10f, -8f, k));
                    SetCriticalFloatingAlpha(text, iconImage, 1f);
                }
                else
                {
                    var k = Mathf.Clamp01((t - 0.34f) / 0.66f);
                    group.anchoredPosition = Vector2.Lerp(slam, drift, EaseOut(k));
                    group.localScale = Vector3.one * Mathf.Lerp(1.08f, 0.78f, k);
                    iconRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 18f, k));
                    SetCriticalFloatingAlpha(text, iconImage, 1f - EaseIn(k));
                }

                yield return null;
            }

            if (group != null)
            {
                Destroy(group.gameObject);
            }
        }

        private static void SetCriticalFloatingAlpha(Text text, Image icon, float alpha)
        {
            if (text != null)
            {
                var textColor = text.color;
                text.color = new Color(textColor.r, textColor.g, textColor.b, alpha);
            }

            if (icon != null)
            {
                var iconColor = icon.color;
                icon.color = new Color(iconColor.r, iconColor.g, iconColor.b, alpha);
            }
        }

        private static float GetFloatingNumberSideOffset(string value)
        {
            var hash = string.IsNullOrEmpty(value) ? 0 : value.GetHashCode();
            return hash % 2 == 0 ? -24f : 24f;
        }

        private static Vector2 GetFloatingSlotOffset(int floatingSlot)
        {
            if (floatingSlot <= 0)
            {
                return Vector2.zero;
            }

            var lane = (floatingSlot - 1) % 4;
            var row = (floatingSlot - 1) / 4;
            var x = lane == 0 ? -128f : lane == 1 ? 128f : lane == 2 ? -72f : 72f;
            var y = 46f + row * 54f;
            return new Vector2(x, y);
        }

        private static float GetFloatingSlotDelay(int floatingSlot)
        {
            return Mathf.Min(0.18f, Math.Max(0, floatingSlot) * 0.055f);
        }

        private void StopFloatingNumbers()
        {
            StopActorAnimation();
            StopFloatingFeedback();
        }

        private void StopFloatingFeedback()
        {
            StopShakeFeedback();
            StopBattleHpDelayFeedback();
            ClearPersistentCorpseLootDrops();
            foreach (var coroutine in floatingNumberCoroutines)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }

            floatingNumberCoroutines.Clear();
            foreach (var coroutine in battleFeedbackCoroutines)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }

            battleFeedbackCoroutines.Clear();
            battleEndingSlowDeathStarted = false;
            battleEndingSlowDeathCount = 0;
        }

        private void ClearPersistentCorpseLootDrops()
        {
            foreach (var drop in persistentCorpseLootDrops)
            {
                if (drop != null)
                {
                    Destroy(drop.gameObject);
                }
            }

            persistentCorpseLootDrops.Clear();
        }

        private void StopBattleHpDelayFeedback()
        {
            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view == null || view.HpDelayCoroutine == null)
                {
                    continue;
                }

                StopCoroutine(view.HpDelayCoroutine);
                view.HpDelayCoroutine = null;
            }
        }

        private void StopShakeFeedback()
        {
            foreach (var pair in activeShakeCoroutines)
            {
                if (pair.Value != null)
                {
                    StopCoroutine(pair.Value);
                }
            }

            foreach (var pair in shakeStartPositions)
            {
                if (pair.Key != null)
                {
                    pair.Key.anchoredPosition = pair.Value;
                }
            }

            activeShakeCoroutines.Clear();
            shakeStartPositions.Clear();
        }
    }
}
