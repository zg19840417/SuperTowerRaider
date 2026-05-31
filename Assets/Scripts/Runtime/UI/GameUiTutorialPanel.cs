using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SuperTower.Runtime;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildTutorialOverlay()
        {
            if (tutorialLayer == null)
            {
                return;
            }

            StopTutorialHandAnimation();
            StopTutorialBubbleFloat();
            ClearChildren(tutorialLayer);
            ConfigureOverlayLayer(tutorialLayer, true, true);
            RefreshOverlayLayerOrder();
            if (runtime == null || runtime.State == null)
            {
                return;
            }

#if UNITY_EDITOR
            if (editorUiAuditMode)
            {
                return;
            }
#endif

            if (IsTutorialFullyUnlocked())
            {
                return;
            }

            var step = ResolveTutorialStep();
            if (step <= 0)
            {
                ConfigureOverlayLayer(tutorialLayer, false, false);
                return;
            }

            if (ShouldWaitForTutorialGate(step))
            {
                ConfigureOverlayLayer(tutorialLayer, false, false);
                ResumeTowerAutomationForTutorialGate(step);
                return;
            }

            runtime.State.TutorialStep = step;
            if (chapterDialoguePresentation != null)
            {
                ConfigureOverlayLayer(tutorialLayer, false, false);
                return;
            }

            if (IsTutorialStepTemporarilyHidden(step))
            {
                ConfigureOverlayLayer(tutorialLayer, false, false);
                return;
            }

            var action = GetTutorialAction(step);
            if (action.Kind == TutorialActionKind.UpgradeCharacter)
            {
                if (EnsureTutorialUpgradeGold(step))
                {
                    RequestRefreshAll();
                    return;
                }
            }

            var displayText = HighlightTutorialText(WrapTutorialText(Tr(action.TextId)));
            var tapAnchorMin = TutorialTapAnchorMin(action);
            var tapAnchorMax = TutorialTapAnchorMax(action);
            ResolveTutorialDynamicTapAnchors(step, ref tapAnchorMin, ref tapAnchorMax);
            var overlay = CreatePanel(tutorialLayer, "TutorialOverlay", new Color(0f, 0f, 0f, 0.30f));
            Stretch(overlay);
            var button = overlay.gameObject.AddComponent<Button>();
            button.targetGraphic = overlay.GetComponent<Image>();
            var unlockAllHotZone = BuildTutorialUnlockAllHotZone(overlay);

            if (action.Kind == TutorialActionKind.MoveCharacterToFrontMiddle)
            {
                BuildTutorialDragOverlay(step, action, overlay, tapAnchorMin, tapAnchorMax, displayText);
                if (unlockAllHotZone != null)
                {
                    unlockAllHotZone.transform.SetAsLastSibling();
                }
                return;
            }

            var target = CreatePanel(overlay, "TutorialTarget", TransparentColor);
            target.anchorMin = tapAnchorMin;
            target.anchorMax = tapAnchorMax;
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
            var targetImage = target.GetComponent<Image>();
            targetImage.color = TransparentColor;
            targetImage.raycastTarget = true;
            var targetButton = target.gameObject.AddComponent<Button>();
            targetButton.targetGraphic = targetImage;
            targetButton.transition = Selectable.Transition.None;
            targetButton.onClick.AddListener(delegate { StartCoroutine(PerformTutorialActionAfterFeedback(step, action, targetButton, target)); });
            BuildTutorialTargetSelectionFeedback(target, action.Kind);

            var handHost = BuildTutorialHandAnimationHost(overlay, tapAnchorMin, tapAnchorMax);
            var ripple = BuildTutorialTapRipple(handHost, "TutorialTapRipple", 0.72f, 7);
            var pulse = BuildTutorialTapRipple(handHost, "TutorialTapPulse", 0.88f, 5);
            var pointer = BuildTutorialPointerImage(handHost);
            StartTutorialPointerAnimation(pointer, ripple, pulse);

            var bubbleSize = new Vector2(TutorialBubbleWidth, EstimateTutorialBubbleHeight(displayText));
            var panelAnchor = ResolveTutorialPanelAnchor(action.Kind, step, tapAnchorMin, tapAnchorMax, bubbleSize);
            var npcOnRight = ShouldPlaceTutorialNpcOnRight(tapAnchorMin, tapAnchorMax);
            var panelHost = CreateContainer(overlay, "TutorialTipHost");
            panelHost.anchorMin = panelAnchor;
            panelHost.anchorMax = panelAnchor;
            panelHost.pivot = new Vector2(0.5f, 0.5f);
            panelHost.sizeDelta = bubbleSize;
            panelHost.anchoredPosition = Vector2.zero;
            StartTutorialBubbleFloat(panelHost);

            var panel = CreatePanel(panelHost, "TutorialTipPanel", TutorialBubbleColor);
            Stretch(panel);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = GameUiSpriteFactory.CreateRoundedRectSprite(64, 8);
            panelImage.type = Image.Type.Sliced;
            panelImage.color = TutorialBubbleColor;
            panelImage.raycastTarget = false;
            BuildTutorialBubbleFrame(panel);
            BuildTutorialSpeechTail(panel, npcOnRight);

            BuildTutorialNpcPortrait(overlay, panelAnchor, bubbleSize, npcOnRight);
            target.SetAsLastSibling();
            handHost.SetAsLastSibling();
            if (unlockAllHotZone != null)
            {
                unlockAllHotZone.transform.SetAsLastSibling();
            }

            var text = AddText(panel, displayText, 30, FontStyle.Bold, TutorialBubbleTextColor, TextAnchor.UpperLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(TutorialBubbleHorizontalPadding, TutorialBubbleBottomPadding);
            text.rectTransform.offsetMax = new Vector2(-TutorialBubbleHorizontalPadding, -TutorialBubbleTopPadding);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = TutorialTipTextLineSpacing;
            text.supportRichText = true;
            text.resizeTextForBestFit = false;
            text.raycastTarget = false;
            ApplyTutorialBubbleTextStyle(text);
        }

        private void BuildTutorialDragOverlay(int step, TutorialAction action, RectTransform overlay, Vector2 tapAnchorMin, Vector2 tapAnchorMax, string displayText)
        {
            var target = CreatePanel(overlay, "TutorialDragTarget", TransparentColor);
            target.anchorMin = tapAnchorMin;
            target.anchorMax = tapAnchorMax;
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
            var targetImage = target.GetComponent<Image>();
            targetImage.color = TransparentColor;
            targetImage.raycastTarget = true;
            BuildTutorialTeamDragFeedback(target);

            var handHost = BuildTutorialHandAnimationHost(overlay, tapAnchorMin, tapAnchorMax);
            var ripple = BuildTutorialTapRipple(handHost, "TutorialDragRipple", 0.62f, 7);
            var pulse = BuildTutorialTapRipple(handHost, "TutorialDragPulse", 0.80f, 5);
            var pointer = BuildTutorialPointerImage(handHost);
            StartTutorialDragPathAnimation(pointer, ripple, pulse, tapAnchorMin, tapAnchorMax);

            var trigger = target.gameObject.AddComponent<EventTrigger>();
            var begin = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            begin.callback.AddListener(data => BeginTutorialTeamDrag(data as PointerEventData));
            trigger.triggers.Add(begin);

            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(data => UpdateTutorialTeamDrag(data as PointerEventData));
            trigger.triggers.Add(drag);

            var end = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            end.callback.AddListener(data => EndTutorialTeamDrag(step, action, data as PointerEventData));
            trigger.triggers.Add(end);

            var bubbleSize = new Vector2(TutorialBubbleWidth, EstimateTutorialBubbleHeight(displayText));
            var panelAnchor = ResolveTutorialPanelAnchor(action.Kind, step, tapAnchorMin, tapAnchorMax, bubbleSize);
            var npcOnRight = ShouldPlaceTutorialNpcOnRight(tapAnchorMin, tapAnchorMax);
            var panelHost = CreateContainer(overlay, "TutorialTipHost");
            panelHost.anchorMin = panelAnchor;
            panelHost.anchorMax = panelAnchor;
            panelHost.pivot = new Vector2(0.5f, 0.5f);
            panelHost.sizeDelta = bubbleSize;
            panelHost.anchoredPosition = Vector2.zero;
            StartTutorialBubbleFloat(panelHost);

            var panel = CreatePanel(panelHost, "TutorialTipPanel", TutorialBubbleColor);
            Stretch(panel);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = GameUiSpriteFactory.CreateRoundedRectSprite(64, 8);
            panelImage.type = Image.Type.Sliced;
            panelImage.color = TutorialBubbleColor;
            panelImage.raycastTarget = false;
            BuildTutorialBubbleFrame(panel);
            BuildTutorialSpeechTail(panel, npcOnRight);

            BuildTutorialNpcPortrait(overlay, panelAnchor, bubbleSize, npcOnRight);
            target.SetAsLastSibling();
            handHost.SetAsLastSibling();

            var text = AddText(panel, displayText, 30, FontStyle.Bold, TutorialBubbleTextColor, TextAnchor.UpperLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(TutorialBubbleHorizontalPadding, TutorialBubbleBottomPadding);
            text.rectTransform.offsetMax = new Vector2(-TutorialBubbleHorizontalPadding, -TutorialBubbleTopPadding);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = TutorialTipTextLineSpacing;
            text.supportRichText = true;
            text.resizeTextForBestFit = false;
            text.raycastTarget = false;
            ApplyTutorialBubbleTextStyle(text);
        }

        private static void ApplyTutorialBubbleTextStyle(Text text)
        {
            if (text == null)
            {
                return;
            }

            text.color = TutorialBubbleTextColor;
            text.fontStyle = FontStyle.Bold;
            var effect = text.gameObject.GetComponent<PixelTextEffect>();
            if (effect == null)
            {
                effect = text.gameObject.AddComponent<PixelTextEffect>();
            }

            effect.OutlineColor = new Color(0.015f, 0.010f, 0.006f, 0.92f);
            effect.OutlineDistance = new Vector2(1.25f, 1.25f);
            effect.ShadowColor = new Color(0f, 0f, 0f, 0.50f);
            effect.ShadowDistance = new Vector2(1.5f, -1.5f);
            effect.UseShadow = true;
            effect.Refresh();
        }

        private void RequestTutorialOverlayRefresh()
        {
            if (deferredTutorialOverlayRefreshCoroutine != null)
            {
                StopCoroutine(deferredTutorialOverlayRefreshCoroutine);
            }

            deferredTutorialOverlayRefreshCoroutine = StartCoroutine(RefreshTutorialOverlayNextFrame());
        }

        private IEnumerator RefreshTutorialOverlayNextFrame()
        {
            yield return null;
            deferredTutorialOverlayRefreshCoroutine = null;
            BuildTutorialOverlay();
        }

        private IEnumerator PerformTutorialActionAfterFeedback(int step, TutorialAction action, Button targetButton, RectTransform target)
        {
            if (targetButton != null)
            {
                targetButton.interactable = false;
            }

            yield return TutorialTargetPressFeedback(target, action.Kind);
            PerformTutorialAction(step, action);
        }

        private IEnumerator TutorialTargetPressFeedback(RectTransform target, TutorialActionKind actionKind)
        {
            if (target == null)
            {
                yield break;
            }

            var startScale = target.localScale;
            var flashColor = actionKind == TutorialActionKind.SelectCharacter
                ? new Color(1f, 0.78f, 0.22f, 0.26f)
                : new Color(1f, 0.92f, 0.58f, 0.22f);
            var flash = CreatePanel(target, "TutorialPressFlash", flashColor);
            Stretch(flash);
            flash.GetComponent<Image>().raycastTarget = false;
            flash.SetAsLastSibling();

            target.localScale = startScale * 0.96f;
            yield return null;
            if (target != null)
            {
                target.localScale = startScale * 1.015f;
            }

            var flashImage = flash == null ? null : flash.GetComponent<Image>();
            if (flashImage != null)
            {
                flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * 0.55f);
            }

            yield return null;
            if (target != null)
            {
                target.localScale = startScale;
            }

            if (flash != null)
            {
                Destroy(flash.gameObject);
            }
        }

        private void BuildTutorialTargetSelectionFeedback(RectTransform target, TutorialActionKind actionKind)
        {
            if (target == null || actionKind != TutorialActionKind.SelectCharacter)
            {
                return;
            }

            var wash = CreatePanel(target, "TutorialSelectionCardWash", new Color(1f, 0.82f, 0.30f, 0.10f));
            Stretch(wash);
            wash.offsetMin = new Vector2(3f, 3f);
            wash.offsetMax = new Vector2(-3f, -3f);
            wash.GetComponent<Image>().raycastTarget = false;

            var bottomLight = CreatePanel(target, "TutorialSelectionBottomLight", new Color(1f, 0.78f, 0.22f, 0.58f));
            bottomLight.anchorMin = new Vector2(0f, 0f);
            bottomLight.anchorMax = new Vector2(1f, 0f);
            bottomLight.pivot = new Vector2(0.5f, 0f);
            bottomLight.offsetMin = new Vector2(12f, 4f);
            bottomLight.offsetMax = new Vector2(-12f, 8f);
            bottomLight.GetComponent<Image>().raycastTarget = false;

            var topSpark = CreatePanel(target, "TutorialSelectionTopPixelLight", new Color(1f, 0.92f, 0.58f, 0.48f));
            topSpark.anchorMin = new Vector2(0.18f, 1f);
            topSpark.anchorMax = new Vector2(0.82f, 1f);
            topSpark.pivot = new Vector2(0.5f, 1f);
            topSpark.offsetMin = new Vector2(0f, -8f);
            topSpark.offsetMax = new Vector2(0f, -4f);
            topSpark.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildTutorialTeamDragFeedback(RectTransform target)
        {
            // The drag hot zone must stay invisible; large blocks here cover the formation and cards.
        }

        private void BeginTutorialTeamDrag(PointerEventData eventData)
        {
            tutorialTeamDragStarted = true;
            tutorialTeamDragStartedFromSource = IsPointerPressInsideRect(eventData, tutorialTeamDragSourceRect);
            tutorialTeamDragMoved = false;
            if (!tutorialTeamDragStartedFromSource)
            {
                DestroyTutorialTeamDragGhost();
                return;
            }

            CreateTutorialTeamDragGhost(eventData);
        }

        private void UpdateTutorialTeamDrag(PointerEventData eventData)
        {
            if (!tutorialTeamDragStarted)
            {
                BeginTutorialTeamDrag(eventData);
            }

            tutorialTeamDragMoved = true;
            MoveTutorialTeamDragGhost(eventData);
        }

        private void EndTutorialTeamDrag(int step, TutorialAction action, PointerEventData eventData)
        {
            var hitTarget = tutorialTeamDragStartedFromSource
                && tutorialTeamDragMoved
                && IsPointerInsideRect(eventData, tutorialTeamFrontMiddleTargetRect);
            DestroyTutorialTeamDragGhost();
            tutorialTeamDragStarted = false;
            tutorialTeamDragStartedFromSource = false;
            tutorialTeamDragMoved = false;
            if (!hitTarget)
            {
                return;
            }

            CompleteTutorialTeamDragToFrontMiddle(step, action);
        }

        private void CreateTutorialTeamDragGhost(PointerEventData eventData)
        {
            DestroyTutorialTeamDragGhost();
            if (tutorialLayer == null)
            {
                return;
            }

            tutorialTeamDragGhost = CreateContainer(tutorialLayer, "TutorialTeamDragGhost");
            tutorialTeamDragGhost.anchorMin = new Vector2(0.5f, 0.5f);
            tutorialTeamDragGhost.anchorMax = new Vector2(0.5f, 0.5f);
            tutorialTeamDragGhost.pivot = new Vector2(0.5f, 0.5f);
            tutorialTeamDragGhost.sizeDelta = new Vector2(PlaneBattleUnitWidth, PlaneBattleUnitHeight);
            tutorialTeamDragGhost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var character = FindPlayerCharacterByModel(TutorialCharacterModelId(ResolveTutorialStep()));
            if (character != null)
            {
                var unit = BuildCharacterDisplayUnit(character);
                var pawn = CreateContainer(tutorialTeamDragGhost, "Pawn");
                pawn.anchorMin = new Vector2(0.05f, 0.02f);
                pawn.anchorMax = new Vector2(0.95f, 0.92f);
                pawn.offsetMin = Vector2.zero;
                pawn.offsetMax = Vector2.zero;
                if (!BuildSpriteBattlePawn(pawn, unit, PlaneBattleSpriteSize, CharacterRosterPawnBottomAnchorY, true))
                {
                    BuildPlanePawnShadow(pawn, unit);
                    BuildProceduralBattlePawn(pawn, unit);
                }
            }
            else
            {
                var fallback = CreatePanel(tutorialTeamDragGhost, "FallbackGrip", new Color(1f, 0.86f, 0.30f, 0.70f));
                fallback.anchorMin = new Vector2(0.34f, 0.34f);
                fallback.anchorMax = new Vector2(0.66f, 0.66f);
                fallback.offsetMin = Vector2.zero;
                fallback.offsetMax = Vector2.zero;
                var fallbackImage = fallback.GetComponent<Image>();
                fallbackImage.sprite = CreateCircleBorderSprite(72, 8);
                fallbackImage.raycastTarget = false;
            }

            tutorialTeamDragGhost.localScale = Vector3.one * 1.08f;
            MoveTutorialTeamDragGhost(eventData);
            tutorialTeamDragGhost.SetAsLastSibling();
        }

        private void MoveTutorialTeamDragGhost(PointerEventData eventData)
        {
            if (tutorialTeamDragGhost == null || tutorialLayer == null || eventData == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(tutorialLayer, eventData.position, eventData.pressEventCamera, out var localPoint))
            {
                tutorialTeamDragGhost.anchoredPosition = localPoint + new Vector2(0f, 28f);
            }
        }

        private void DestroyTutorialTeamDragGhost()
        {
            if (tutorialTeamDragGhost != null)
            {
                Destroy(tutorialTeamDragGhost.gameObject);
                tutorialTeamDragGhost = null;
            }
        }

        private static bool IsPointerInsideRect(PointerEventData eventData, RectTransform rectTransform)
        {
            return eventData != null
                && rectTransform != null
                && RectTransformUtility.RectangleContainsScreenPoint(rectTransform, eventData.position, eventData.pressEventCamera);
        }

        private static bool IsPointerPressInsideRect(PointerEventData eventData, RectTransform rectTransform)
        {
            return eventData != null
                && rectTransform != null
                && RectTransformUtility.RectangleContainsScreenPoint(rectTransform, eventData.pressPosition, eventData.pressEventCamera);
        }

        private void ReconnectTutorialAfterInterruption()
        {
            if (runtime == null || runtime.State == null || IsTutorialFullyUnlocked())
            {
                return;
            }

            var step = ResolveTutorialStep();
            runtime.State.TutorialStep = step <= 0 ? runtime.State.TutorialStep : step;
            if (step <= 0)
            {
                return;
            }

            ClearStaleHiddenTutorialStep(step);
            var panel = TutorialRequiredPanel(step);
            if (panel.HasValue && activePanel != panel.Value)
            {
                activePanel = panel.Value;
            }

            RestoreTutorialStepSelection(step);
        }

        private void ClearStaleHiddenTutorialStep(int step)
        {
            if (hiddenTutorialStep != step)
            {
                hiddenTutorialStep = 0;
                hiddenTutorialStage = 0;
                hiddenTutorialProgress = 0;
                return;
            }

            if (runtime == null || runtime.State == null)
            {
                hiddenTutorialStep = 0;
                hiddenTutorialStage = 0;
                hiddenTutorialProgress = 0;
                return;
            }

            if (runtime.State.CurrentStage != hiddenTutorialStage || runtime.State.StageProgress != hiddenTutorialProgress)
            {
                hiddenTutorialStep = 0;
                hiddenTutorialStage = 0;
                hiddenTutorialProgress = 0;
            }
        }

        private MainPanel? TutorialRequiredPanel(int step)
        {
            switch (GetTutorialAction(step).Kind)
            {
                case TutorialActionKind.OpenChapterVillageNode:
                case TutorialActionKind.OpenChapterNpcOptions:
                case TutorialActionKind.StartChapterVillageTask:
                case TutorialActionKind.OpenChapterWildNode:
                case TutorialActionKind.StartChapterWildBattle:
                case TutorialActionKind.OpenChapterDungeonNode:
                case TutorialActionKind.EnterChapterDungeon:
                    return MainPanel.Tower;
                case TutorialActionKind.OpenRolePanel:
                case TutorialActionKind.OpenTeamPanel:
                case TutorialActionKind.AdvanceNextStage:
                case TutorialActionKind.OpenBattleStats:
                case TutorialActionKind.UseBattleSpeed:
                case TutorialActionKind.OpenQuestPanel:
                case TutorialActionKind.SelectBattleCharacter:
                case TutorialActionKind.UpgradeCharacter:
                case TutorialActionKind.AutoEquipInscription:
                case TutorialActionKind.EquipInscription:
                case TutorialActionKind.OpenInscriptionSlotPicker:
                case TutorialActionKind.SelectInscriptionCandidate:
                case TutorialActionKind.ConfirmInscriptionEquip:
                    return MainPanel.Tower;
                case TutorialActionKind.SelectCharacter:
                    return MainPanel.Role;
                case TutorialActionKind.ReturnTower:
                    return TutorialReturnTowerSourcePanel(step);
                case TutorialActionKind.MoveCharacterToFrontMiddle:
                    return MainPanel.Team;
                default:
                    return null;
            }
        }

        private static MainPanel TutorialReturnTowerSourcePanel(int step)
        {
            return step == 25 ? MainPanel.Team : MainPanel.Tower;
        }

        private void RestoreTutorialStepSelection(int step)
        {
            switch (GetTutorialAction(step).Kind)
            {
                case TutorialActionKind.SelectCharacter:
                case TutorialActionKind.SelectBattleCharacter:
                    return;
                case TutorialActionKind.UpgradeCharacter:
                case TutorialActionKind.AutoEquipInscription:
                case TutorialActionKind.EquipInscription:
                case TutorialActionKind.OpenInscriptionSlotPicker:
                case TutorialActionKind.SelectInscriptionCandidate:
                case TutorialActionKind.ConfirmInscriptionEquip:
                    SelectTutorialBattleCharacter(TutorialCharacterModelId(step), false);
                    break;
                case TutorialActionKind.MoveCharacterToFrontMiddle:
                    SelectTutorialTeamCharacter(TutorialCharacterModelId(step));
                    break;
            }
        }

        private void BuildUnlockAllButton(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            if (runtime == null || runtime.State == null || IsTutorialFullyUnlocked())
            {
                return;
            }

            var button = CreateCompactTextButton(parent, "全解锁", TopStatusUnlockButtonWidth, TopStatusSettingsButtonSize, AccentColor, UnlockAllTutorialFeatures);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(TopStatusUnlockButtonWidth, TopStatusSettingsButtonSize);
            rect.anchoredPosition = new Vector2(-10f - TopStatusSettingsButtonSize - TopStatusButtonSpacing, 0f);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        private Button BuildTutorialUnlockAllHotZone(RectTransform overlay)
        {
            if (overlay == null || runtime == null || runtime.State == null || IsTutorialFullyUnlocked())
            {
                return null;
            }

            var hotZone = CreatePanel(overlay, "TutorialUnlockAllHotZone", TransparentColor);
            var image = hotZone.GetComponent<Image>();
            image.color = TransparentColor;
            image.raycastTarget = true;
            var button = hotZone.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            AddButtonClick(button, UnlockAllTutorialFeatures);
            var rect = hotZone.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(TopStatusUnlockButtonWidth, TopStatusSettingsButtonSize);
            rect.anchoredPosition = new Vector2(
                -ShellHorizontalInset - 10f - TopStatusSettingsButtonSize - TopStatusButtonSpacing,
                -ShellVerticalInset - 6f);
            hotZone.SetAsLastSibling();
            return button;
        }

        private bool IsTutorialFullyUnlocked()
        {
            if (DisableForcedTutorialForChapterMapPlaytest && HasChapterWorldMap())
            {
                return true;
            }

            return runtime != null && runtime.State != null && runtime.State.TutorialFullyUnlocked;
        }

        private void UnlockAllTutorialFeatures()
        {
            if (runtime == null || runtime.State == null || IsTutorialFullyUnlocked())
            {
                return;
            }

            StopTutorialHandAnimation();
            StopTutorialBubbleFloat();
            runtime.State.TutorialFullyUnlocked = true;
            runtime.State.TutorialStep = TutorialCompletionStep;
            hiddenTutorialStep = 0;
            hiddenTutorialStage = 0;
            hiddenTutorialProgress = 0;
            if (tutorialLayer != null)
            {
                ClearChildren(tutorialLayer);
            }

            battlePlaybackSpeed = NormalizeBattlePlaybackSpeed(runtime.State.BattlePlaybackSpeed);
            if (battlePlaybackSpeed < 2f)
            {
                battlePlaybackSpeed = 1f;
                runtime.State.BattlePlaybackSpeed = 1f;
            }

            SaveGameSilently();
            RequestRefreshAll();
        }

        private RectTransform BuildTutorialHandAnimationHost(RectTransform overlay, Vector2 anchorMin, Vector2 anchorMax)
        {
            var host = CreateContainer(overlay, "TutorialHandHost");
            host.anchorMin = anchorMin;
            host.anchorMax = anchorMax;
            host.offsetMin = Vector2.zero;
            host.offsetMax = Vector2.zero;
            return host;
        }

        private RectTransform BuildTutorialPointerImage(RectTransform parent)
        {
            var cursorObject = new GameObject("TutorialCursorArrow", typeof(RectTransform), typeof(Image));
            cursorObject.transform.SetParent(parent, false);
            var rect = cursorObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(TutorialHandSize, TutorialHandSize);
            rect.anchoredPosition = new Vector2(28f, -31f);

            var image = cursorObject.GetComponent<Image>();
            image.sprite = GetTutorialCursorSprite();
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = Color.white;
            return rect;
        }

        private RectTransform BuildTutorialTapRipple(RectTransform parent, string name, float alpha, int thickness)
        {
            var ripple = CreatePanel(parent, name, new Color(1f, 0.78f, 0.18f, alpha));
            ripple.anchorMin = new Vector2(0.5f, 0.5f);
            ripple.anchorMax = new Vector2(0.5f, 0.5f);
            ripple.pivot = new Vector2(0.5f, 0.5f);
            ripple.sizeDelta = new Vector2(TutorialTapRippleStartSize, TutorialTapRippleStartSize);
            ripple.anchoredPosition = Vector2.zero;
            var image = ripple.GetComponent<Image>();
            image.sprite = CreateCircleBorderSprite(96, thickness);
            image.color = new Color(1f, 0.86f, 0.25f, alpha);
            image.raycastTarget = false;
            return ripple;
        }

        private static Sprite GetTutorialCursorSprite()
        {
            var cursorTexture = Resources.Load<Texture2D>("UI/Tutorial/tutorial_cursor_arrow");
            if (cursorTexture != null)
            {
                cursorTexture.filterMode = FilterMode.Point;
                return Sprite.Create(cursorTexture, new Rect(0, 0, cursorTexture.width, cursorTexture.height), new Vector2(0.5f, 0.5f), 100f);
            }

            const int sourceSize = 32;
            const int scale = 3;
            var texture = new Texture2D(sourceSize * scale, sourceSize * scale, TextureFormat.RGBA32, false);
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            var outline = new Color(0.035f, 0.022f, 0.012f, 1f);
            var gold = new Color(0.92f, 0.58f, 0.15f, 1f);
            var bright = new Color(1f, 0.76f, 0.22f, 1f);
            var rows = new[]
            {
                "................................",
                "....OOO.........................",
                "....OGGO........................",
                "....OGHGO.......................",
                "....OGHHGO......................",
                "....OGHHHGO.....................",
                "....OGHHHHGO....................",
                "....OGHHHHHGO...................",
                "....OGHHHHHHGO..................",
                "....OGHHHHHHHGO.................",
                "....OGHHHHHHHHGO................",
                "....OGHHHHHHHHHGO...............",
                "....OGHHHHHHHHHHGO..............",
                "....OGHHHHHHHHHHHGO.............",
                "....OGHHHHOOOOOOOO..............",
                "....OGHHHGO.....................",
                "....OGHHGO......................",
                "....OGHGO.......................",
                "....OGGO........................",
                "....OOO.........................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
                "................................",
            };

            var colors = new Dictionary<char, Color>
            {
                { 'O', outline },
                { 'G', gold },
                { 'H', bright },
            };

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < rows[row].Length; column++)
                {
                    if (!colors.TryGetValue(rows[row][column], out var color))
                    {
                        continue;
                    }

                    for (var py = 0; py < scale; py++)
                    {
                        for (var px = 0; px < scale; px++)
                        {
                            texture.SetPixel(column * scale + px, (sourceSize - 1 - row) * scale + py, color);
                        }
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void BuildTutorialBubbleFrame(RectTransform panel)
        {
            if (panel == null)
            {
                return;
            }

            var border = CreatePanel(panel, "TutorialTipBorder", TutorialBubbleBorderColor);
            Stretch(border);
            var borderImage = border.GetComponent<Image>();
            borderImage.sprite = GetBattleCardBorderSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.raycastTarget = false;

            var warmEdge = CreatePanel(panel, "TutorialTipWarmInnerEdge", TutorialBubbleInnerEdgeColor);
            Stretch(warmEdge);
            SetOffset(warmEdge, 5f, 5f, -5f, -5f);
            var warmImage = warmEdge.GetComponent<Image>();
            warmImage.sprite = GetBattleCardInnerBorderSprite();
            warmImage.type = Image.Type.Sliced;
            warmImage.raycastTarget = false;

            var darkEdge = CreatePanel(panel, "TutorialTipDarkOuterEdge", TutorialBubbleOuterEdgeColor);
            Stretch(darkEdge);
            SetOffset(darkEdge, -3f, -3f, 3f, 3f);
            var darkImage = darkEdge.GetComponent<Image>();
            darkImage.sprite = GetBattleCardBorderSprite();
            darkImage.type = Image.Type.Sliced;
            darkImage.raycastTarget = false;
            darkEdge.SetAsFirstSibling();
        }

        private void BuildTutorialSpeechTail(RectTransform panel, bool npcOnRight)
        {
            if (panel == null)
            {
                return;
            }

            var border = CreatePanel(panel, "TutorialTipTail", TutorialBubbleBorderColor);
            var tailX = npcOnRight ? 1f : 0f;
            var borderOffsetX = npcOnRight ? 3f : -3f;
            var fillOffsetX = npcOnRight ? 2f : -2f;
            border.anchorMin = new Vector2(tailX, 0.5f);
            border.anchorMax = new Vector2(tailX, 0.5f);
            border.pivot = new Vector2(0.5f, 0.5f);
            border.sizeDelta = new Vector2(32f, 32f);
            border.anchoredPosition = new Vector2(borderOffsetX, 0f);
            border.localRotation = Quaternion.Euler(0f, 0f, 45f);
            border.SetAsFirstSibling();

            var fill = CreatePanel(panel, "TutorialTipTailFill", TutorialBubbleColor);
            fill.anchorMin = new Vector2(tailX, 0.5f);
            fill.anchorMax = new Vector2(tailX, 0.5f);
            fill.pivot = new Vector2(0.5f, 0.5f);
            fill.sizeDelta = new Vector2(26f, 26f);
            fill.anchoredPosition = new Vector2(fillOffsetX, 0f);
            fill.localRotation = Quaternion.Euler(0f, 0f, 45f);
            fill.SetSiblingIndex(1);

            var image = border.GetComponent<Image>();
            image.raycastTarget = false;
            image = fill.GetComponent<Image>();
            image.color = TutorialBubbleColor;
            image.raycastTarget = false;
        }

        private void BuildTutorialNpcPortrait(RectTransform overlay, Vector2 panelAnchor, Vector2 bubbleSize, bool npcOnRight)
        {
            if (overlay == null)
            {
                return;
            }

            var frame = CreateContainer(overlay, "TutorialNpcPortrait");
            var npcAnchor = ResolveTutorialNpcAnchor(panelAnchor, bubbleSize, npcOnRight);
            frame.anchorMin = npcAnchor;
            frame.anchorMax = npcAnchor;
            frame.pivot = new Vector2(npcOnRight ? 1f : 0f, 0.5f);
            frame.sizeDelta = new Vector2(TutorialNpcSpriteSize, TutorialNpcSpriteSize);
            frame.anchoredPosition = Vector2.zero;
            frame.SetAsLastSibling();

            var sprite = LoadTutorialNpcSprite();
            if (sprite != null)
            {
                var imageObject = new GameObject("WindPixiePortrait", typeof(RectTransform), typeof(Image));
                imageObject.transform.SetParent(frame, false);
                var imageRect = imageObject.GetComponent<RectTransform>();
                imageRect.anchorMin = Vector2.zero;
                imageRect.anchorMax = Vector2.one;
                imageRect.offsetMin = Vector2.zero;
                imageRect.offsetMax = Vector2.zero;
                var image = imageObject.GetComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                imageRect.localScale = new Vector3(npcOnRight ? -1f : 1f, 1f, 1f);
            }
            else
            {
                var fallback = AddText(frame, "风\n小\n仙\n子", 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
                fallback.rectTransform.anchorMin = Vector2.zero;
                fallback.rectTransform.anchorMax = Vector2.one;
                fallback.rectTransform.offsetMin = Vector2.zero;
                fallback.rectTransform.offsetMax = Vector2.zero;
                fallback.raycastTarget = false;
                AddTextOutline(fallback);
            }
        }

        private Sprite LoadTutorialNpcSprite()
        {
            var portrait = LoadCardPortrait("portrait_char_sw_wind_pixie");
            if (portrait != null)
            {
                return portrait;
            }

            var texture = Resources.Load<Texture2D>("UI/BattleSprites/char_sw_wind_pixie");
            return texture == null
                ? null
                : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private int ResolveTutorialStep()
        {
            var state = runtime.State;
            if (state.TutorialFullyUnlocked)
            {
                return 0;
            }

            var current = state.TutorialStep <= 0 ? 1 : state.TutorialStep;
            if (current >= TutorialCompletionStep)
            {
                return 0;
            }

            if (HasChapterWorldMap())
            {
                return ResolveChapterMapTutorialStep(current);
            }

            if (current == 1 && (state.CurrentStage > 1 || state.StageProgress > 0))
            {
                return 2;
            }

            if (current == 2 && IsFirstStageBossCleared())
            {
                return 3;
            }

            if (current == 5 && IsTutorialCharacterAtLeastLevel("char_sw_wind_vagabond", TutorialTargetLevel(current)))
            {
                return 6;
            }

            if (current == 6 && IsTutorialCharacterEquippedWithInscriptionType("char_sw_wind_vagabond", TutorialInscriptionType(current)))
            {
                return 7;
            }

            if (current == 7 && IsTutorialCharacterEquippedWithInscriptionType("char_sw_wind_vagabond", TutorialInscriptionType(current)))
            {
                return 8;
            }

            if (current == 8 && IsTutorialCharacterEquippedWithInscriptionType("char_sw_wind_vagabond", TutorialInscriptionType(current)))
            {
                return 9;
            }

            if (current == 9 && state.CurrentStage > 1)
            {
                return 10;
            }

            if (current == 11 && IsStageBossCleared(2))
            {
                return 12;
            }

            if (current == 13 && IsTutorialCharacterAtLeastLevel("char_sw_water_howl", TutorialTargetLevel(current)))
            {
                return 14;
            }

            if (current == 14 && IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_water_howl", 3))
            {
                return 15;
            }

            if (current == 15 && state.CurrentStage > 2)
            {
                return 16;
            }

            if (current == 17 && IsTutorialCharacterAtLeastLevel("char_sw_fire_hellhound", TutorialTargetLevel(current)))
            {
                return 18;
            }

            if (current == 18 && IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_fire_hellhound", 3))
            {
                return 19;
            }

            if (current == 19 && state.CurrentStage > 3)
            {
                return 20;
            }

            if (current == 21 && IsTutorialCharacterAtLeastLevel("char_sw_fire_warbear", TutorialTargetLevel(current)))
            {
                return 22;
            }

            if (current == 22 && IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_fire_warbear", 3))
            {
                return 23;
            }

            if (current == 26 && state.CurrentStage > 4)
            {
                return 27;
            }

            if (current == 30 && IsTutorialCharacterAtLeastLevel("char_sw_wind_vagabond", TutorialTargetLevel(current)))
            {
                return 31;
            }

            if (current == 31 && IsTutorialCharacterFullEquipmentTier("char_sw_wind_vagabond", 1))
            {
                return 32;
            }

            if (current == 32 && IsTutorialCharacterAtLeastLevel("char_sw_wind_vagabond", TutorialTargetLevel(current)))
            {
                return 33;
            }

            if (current == 33 && state.CurrentStage > 5)
            {
                return 34;
            }

            if (current == 35 && IsTutorialCharacterAtLeastLevel("char_sw_wind_imp", TutorialTargetLevel(current)))
            {
                return 36;
            }

            if (current == 36 && IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_wind_imp", 3))
            {
                return 37;
            }

            if (current == 37 && state.CurrentStage > 6)
            {
                return 38;
            }

            return current;
        }

        private int ResolveChapterMapTutorialStep(int current)
        {
            if (current >= 6)
            {
                return 0;
            }

            return Math.Max(1, current);
        }

        private void AdvanceTutorialStep()
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            var step = ResolveTutorialStep();
            var requiredPanel = TutorialRequiredPanel(step);
            if (requiredPanel.HasValue)
            {
                activePanel = requiredPanel.Value;
            }

            if (ShouldHideTutorialUntilTowerProgressChanges(step))
            {
                HideTutorialStepUntilTowerProgressChanges(step);
                SaveGameSilently();
                RequestRefreshAll();
                EnsureTowerAutomationRunning();
                return;
            }

            runtime.State.TutorialStep = step + 1;
            SaveGameSilently();
            RequestRefreshAll();
        }

        private void PerformTutorialAction(int step, TutorialAction action)
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            switch (action.Kind)
            {
                case TutorialActionKind.OpenChapterVillageNode:
                    if (TryOpenTutorialChapterVillage())
                    {
                        runtime.State.TutorialStep = step + 1;
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenChapterNpcOptions:
                    if (TryShowTutorialChapterNpcOptions())
                    {
                        runtime.State.TutorialStep = step + 1;
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.StartChapterVillageTask:
                    if (TryStartTutorialChapterVillageTask())
                    {
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenChapterWildNode:
                    if (TryOpenTutorialChapterWild("wild_forest_hellhound_weapon"))
                    {
                        runtime.State.TutorialStep = step + 1;
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.StartChapterWildBattle:
                    if (TryStartTutorialChapterWildBattle("wild_forest_hellhound_weapon"))
                    {
                        runtime.State.TutorialStep = TutorialCompletionStep;
                        runtime.State.TutorialFullyUnlocked = true;
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenChapterDungeonNode:
                    if (TryOpenTutorialChapterDungeon())
                    {
                        runtime.State.TutorialStep = step + 1;
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.EnterChapterDungeon:
                    if (TryEnterTutorialChapterDungeon())
                    {
                        runtime.State.TutorialStep = TutorialCompletionStep;
                        runtime.State.TutorialFullyUnlocked = true;
                        SaveGameSilently();
                    }

                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenRolePanel:
                    activePanel = MainPanel.Role;
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenTeamPanel:
                    activePanel = MainPanel.Team;
                    SelectTutorialTeamCharacter(TutorialCharacterModelId(step));
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.SelectCharacter:
                    activePanel = MainPanel.Role;
                    SelectTutorialCharacter(TutorialCharacterModelId(step));
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.SelectBattleCharacter:
                    activePanel = MainPanel.Tower;
                    SelectTutorialBattleCharacter(TutorialCharacterModelId(step));
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.UpgradeCharacter:
                    activePanel = MainPanel.Tower;
                    var upgradeModelId = TutorialCharacterModelId(step);
                    SelectTutorialBattleCharacter(upgradeModelId);
                    EnsureTutorialUpgradeGold(step);
                    TrainTutorialCharacterOnceTowardLevel(upgradeModelId, TutorialTargetLevel(step));
                    if (IsTutorialCharacterAtLeastLevel(upgradeModelId, TutorialTargetLevel(step)))
                    {
                        runtime.State.TutorialStep = step + 1;
                    }
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.EquipInscription:
                    activePanel = MainPanel.Tower;
                    SelectTutorialBattleCharacter(TutorialCharacterModelId(step), false);
                    EquipTutorialInscriptionToCharacter(TutorialCharacterModelId(step), TutorialInscriptionType(step));
                    if (IsTutorialCharacterEquippedWithInscriptionType(TutorialCharacterModelId(step), TutorialInscriptionType(step)))
                    {
                        runtime.State.TutorialStep = step + 1;
                    }
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.AutoEquipInscription:
                    activePanel = MainPanel.Tower;
                    var autoEquipModelId = TutorialCharacterModelId(step);
                    SelectTutorialBattleCharacter(autoEquipModelId, false);
                    AutoEquipBestInscriptions(FindPlayerCharacterByModel(autoEquipModelId));
                    if (IsTutorialAutoEquipComplete(step))
                    {
                        runtime.State.TutorialStep = step + 1;
                    }

                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenInscriptionSlotPicker:
                    activePanel = MainPanel.Tower;
                    SelectTutorialBattleCharacter(TutorialCharacterModelId(step), false);
                    OpenTutorialInscriptionSlotPicker(step);
                    return;
                case TutorialActionKind.SelectInscriptionCandidate:
                    activePanel = MainPanel.Tower;
                    SelectTutorialBattleCharacter(TutorialCharacterModelId(step), false);
                    SelectTutorialInscriptionCandidate(step);
                    return;
                case TutorialActionKind.ConfirmInscriptionEquip:
                    activePanel = MainPanel.Tower;
                    SelectTutorialBattleCharacter(TutorialCharacterModelId(step), false);
                    ConfirmTutorialInscriptionEquip(step);
                    return;
                case TutorialActionKind.MoveCharacterToFrontMiddle:
                    activePanel = MainPanel.Team;
                    SelectTutorialTeamCharacter(TutorialCharacterModelId(step));
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.ReturnTower:
                    activePanel = MainPanel.Tower;
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    EnsureTowerAutomationRunning();
                    return;
                case TutorialActionKind.AdvanceNextStage:
                    activePanel = MainPanel.Tower;
                    if (runtime.CanAdvanceTowerStage())
                    {
                        runtime.State.TutorialStep = step + 1;
                        AdvanceTowerStageFromButton();
                    }
                    else
                    {
                        runtime.State.TutorialStep = step + 1;
                        SaveGameSilently();
                        RequestRefreshAll();
                    }
                    return;
                case TutorialActionKind.OpenQuestPanel:
                    activePanel = MainPanel.Quest;
                    runtime.State.TutorialStep = step + 1;
                    hiddenTutorialStep = 0;
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenBattleStats:
                    activePanel = MainPanel.Tower;
                    battleStatsPanelVisible = true;
                    SaveBattleStatsTagPreference(true);
                    HideBattleCharacterDetailPanel();
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    UpdateBattleStatsTagVisual();
                    if (battleStatsPanelHost != null)
                    {
                        if (battleStatsPanel == null)
                        {
                            BuildBattleStatsPanel(battleStatsPanelHost);
                        }
                        else
                        {
                            RenderBattleStatsPanel();
                        }
                    }
                    else
                    {
                        RequestRefreshAll();
                    }

                    BuildTutorialOverlay();
                    EnsureTowerAutomationRunning();
                    return;
                case TutorialActionKind.UseBattleSpeed:
                    activePanel = MainPanel.Tower;
                    battlePlaybackSpeed = 2f;
                    SaveBattleSpeedTagPreference(battlePlaybackSpeed);
                    runtime.State.BattlePlaybackSpeed = battlePlaybackSpeed;
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    EnsureTowerAutomationRunning();
                    return;
                case TutorialActionKind.ContinueBattle:
                    if (step + 1 >= TutorialCompletionStep)
                    {
                        runtime.State.TutorialStep = TutorialCompletionStep;
                        SaveGameSilently();
                        RequestRefreshAll();
                        EnsureTowerAutomationRunning();
                        return;
                    }

                    break;
                case TutorialActionKind.WaitForBattle:
                    break;
                default:
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
            }

            if (action.HideUntilProgressChanges)
            {
                HideTutorialStepUntilTowerProgressChanges(step);
                SaveGameSilently();
                RequestRefreshAll();
                EnsureTowerAutomationRunning();
                return;
            }

            runtime.State.TutorialStep = step + 1;
            SaveGameSilently();
            RequestRefreshAll();
        }

        private void SelectTutorialCharacter(string modelId)
        {
            SelectTutorialCharacter(modelId, true);
        }

        private void SelectTutorialCharacter(string modelId, bool logMissing)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                if (logMissing)
                {
                    AddLog("未找到引导角色", false);
                }

                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            roleRosterScrollPosition = 1f;
            ClearSelectedCharacterDetailInfo();
        }

        private void SelectTutorialBattleCharacter(string modelId)
        {
            SelectTutorialBattleCharacter(modelId, true);
        }

        private void SelectTutorialBattleCharacter(string modelId, bool logMissing)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                if (logMissing)
                {
                    AddLog("未找到引导角色", false);
                }

                return;
            }

            selectedBattleDetailUnitId = "player:" + character.InstanceId;
            selectedRoleCharacterId = character.InstanceId;
            towerBottomDefaultContent = TowerBottomDefaultContent.Empty;
            if (battleStatsPanelVisible)
            {
                battleStatsPanelVisible = false;
                SaveBattleStatsTagPreference(false);
            }

            ClearSelectedCharacterDetailInfo();
        }

        private void UpgradeTutorialCharacterToLevel(string modelId, int targetLevel)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                AddLog("未找到引导角色", false);
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            selectedBattleDetailUnitId = "player:" + character.InstanceId;
            var guard = 0;
            while (character.Level < targetLevel && guard < 20)
            {
                var result = runtime.TrainCharacter(character.InstanceId);
                if (!result.Success)
                {
                    AddLog("升级失败：" + FormatTrainingReason(result.Reason), false);
                    break;
                }

                guard++;
            }

            AddLog(FullCharacterName(character) + " 已升到 Lv." + character.Level, false);
        }

        private void TrainTutorialCharacterOnceTowardLevel(string modelId, int targetLevel)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                AddLog("未找到引导角色", false);
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            selectedBattleDetailUnitId = "player:" + character.InstanceId;
            if (character.Level >= targetLevel)
            {
                return;
            }

            var beforeStats = CalculateDisplayedFinalStats(character);
            var result = runtime.TrainCharacter(character.InstanceId);
            if (result.Success)
            {
                var afterStats = CalculateDisplayedFinalStats(character);
                MarkRoleLevelFeedback(character.InstanceId, result.NewLevel, BuildCharacterStatDelta(beforeStats, afterStats), result.BreakthroughEquipmentTier > 0);
            }

            AddLog(result.Success ? FullCharacterName(character) + " 升级 Lv." + result.NewLevel : "升级失败：" + FormatTrainingReason(result.Reason), false);
        }

        private bool EnsureTutorialUpgradeGold(int step)
        {
            if (runtime == null || runtime.State == null || runtime.Training == null)
            {
                return false;
            }

            var character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var targetLevel = TutorialTargetLevel(step);
            if (character == null || targetLevel <= character.Level)
            {
                return false;
            }

            var requiredGold = 0;
            var requiredItems = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var level = character.Level; level < targetLevel; level++)
            {
                var materialCost = runtime.Training.GetUpgradeMaterialCost(level);
                if (materialCost > 0)
                {
                    var materialId = runtime.Training.GetElementMaterialItemId(character.Element);
                    if (!string.IsNullOrWhiteSpace(materialId))
                    {
                        requiredItems[materialId] = requiredItems.TryGetValue(materialId, out var existing) ? existing + materialCost : materialCost;
                    }

                    continue;
                }

                requiredGold += runtime.Training.GetUpgradeGoldCost(level);
            }

            var goldAfterCurrentSpend = runtime.State.Gold - requiredGold;
            if (goldAfterCurrentSpend >= 0)
            {
                var addedItem = false;
                foreach (var item in requiredItems)
                {
                    var missing = item.Value - GetStackableItemCount(item.Key);
                    if (missing <= 0)
                    {
                        continue;
                    }

                    AddStackableItem(item.Key, missing);
                    addedItem = true;
                }

                if (addedItem)
                {
                    SaveGameSilently();
                }

                return addedItem;
            }

            runtime.State.Gold += -goldAfterCurrentSpend;
            foreach (var item in requiredItems)
            {
                var missing = item.Value - GetStackableItemCount(item.Key);
                if (missing > 0)
                {
                    AddStackableItem(item.Key, missing);
                }
            }

            SaveGameSilently();
            return true;
        }

        private bool IsTutorialCharacterAtLeastLevel(string modelId, int level)
        {
            var character = FindPlayerCharacterByModel(modelId);
            return character != null && character.Level >= level;
        }

        private bool IsTutorialAutoEquipComplete(int step)
        {
            switch (step)
            {
                case 14:
                    return IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_water_howl", 3);
                case 18:
                    return IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_fire_hellhound", 3);
                case 22:
                    return IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_fire_warbear", 3);
                case 31:
                    return IsTutorialCharacterFullEquipmentTier("char_sw_wind_vagabond", 1);
                case 36:
                    return IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_wind_imp", 3);
                default:
                    return false;
            }
        }

        private bool IsTutorialCharacterEquippedSlotCountAtLeast(string modelId, int count)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                return false;
            }

            character.EnsureInscriptionSlots();
            var equipped = 0;
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null && !string.IsNullOrWhiteSpace(slot.TemplateId))
                {
                    equipped++;
                }
            }

            return equipped >= count;
        }

        private bool IsTutorialCharacterFullEquipmentTier(string modelId, int tier)
        {
            if (runtime == null || runtime.Inventory == null)
            {
                return false;
            }

            return runtime.Inventory.HasFullEquipmentTier(FindPlayerCharacterByModel(modelId), tier);
        }

        private bool IsTutorialCharacterAtPosition(string modelId, string row, int column)
        {
            var character = FindPlayerCharacterByModel(modelId);
            return character != null
                && string.Equals(character.Row, row, StringComparison.Ordinal)
                && character.Column == column;
        }

        private bool IsTutorialCharacterEquippedWithInscriptionType(string modelId, string inscriptionType)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null || character.InscriptionSlots == null)
            {
                return false;
            }

            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null
                    && !string.IsNullOrWhiteSpace(slot.InscriptionInstanceId)
                    && InventoryService.CanWriteToSlot(slot.InscriptionType, inscriptionType))
                {
                    return true;
                }
            }

            return false;
        }

        private void MoveTutorialCharacterToFrontMiddle(string modelId)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                AddLog("未找到引导角色", false);
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            selectedTeamStandbyCharacterId = character.InstanceId;
            var result = runtime.MoveCharacter(character.InstanceId, RuntimeGameRules.RowFront, 2);
            AddLog(result.Success ? FullCharacterName(character) + " 已移动到中路前排" : "调整阵型失败：" + FormatTeamReason(result.Reason), false);
        }

        private void CompleteTutorialTeamDragToFrontMiddle(int step, TutorialAction action)
        {
            if (runtime == null || runtime.State == null || action.Kind != TutorialActionKind.MoveCharacterToFrontMiddle)
            {
                return;
            }

            activePanel = MainPanel.Team;
            SelectTutorialTeamCharacter(TutorialCharacterModelId(step));
            MoveTutorialCharacterToFrontMiddle(TutorialCharacterModelId(step));
            if (IsTutorialCharacterAtPosition(TutorialCharacterModelId(step), RuntimeGameRules.RowFront, 2))
            {
                runtime.State.TutorialStep = step + 1;
            }

            SaveGameSilently();
            RequestRefreshAll();
        }

        private bool TryResolveTutorialTeamDragAnchors(int step, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            var resolved = false;
            var sourceMin = anchorMin;
            var sourceMax = anchorMax;
            if (tutorialTeamDragSourceRect != null)
            {
                resolved = TryResolveRectTransformAnchors(tutorialTeamDragSourceRect, ref sourceMin, ref sourceMax, 12f, 12f);
            }
            else
            {
                var character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
                if (character != null)
                {
                    resolved = TryResolveNamedRectAnchors("TutorialTeamDragSource", ref sourceMin, ref sourceMax, 12f, 12f);
                }
            }

            var targetMin = anchorMin;
            var targetMax = anchorMax;
            var targetResolved = tutorialTeamFrontMiddleTargetRect != null
                ? TryResolveRectTransformAnchors(tutorialTeamFrontMiddleTargetRect, ref targetMin, ref targetMax, 12f, 12f)
                : TryResolveNamedRectAnchors("TutorialTeamFrontMiddleTarget", ref targetMin, ref targetMax, 12f, 12f);

            if (!resolved && !targetResolved)
            {
                return false;
            }

            if (!resolved)
            {
                sourceMin = targetMin;
                sourceMax = targetMax;
            }

            if (!targetResolved)
            {
                targetMin = sourceMin;
                targetMax = sourceMax;
            }

            anchorMin = new Vector2(Mathf.Min(sourceMin.x, targetMin.x), Mathf.Min(sourceMin.y, targetMin.y));
            anchorMax = new Vector2(Mathf.Max(sourceMax.x, targetMax.x), Mathf.Max(sourceMax.y, targetMax.y));
            return anchorMax.x > anchorMin.x && anchorMax.y > anchorMin.y;
        }

        private void SelectTutorialTeamCharacter(string modelId)
        {
            var character = FindPlayerCharacterByModel(modelId);
            selectedTeamStandbyCharacterId = character == null ? string.Empty : character.InstanceId;
        }

        private void EquipTutorialInscriptionToCharacter(string modelId, string inscriptionType)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                AddLog("未找到引导角色", false);
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            selectedBattleDetailUnitId = "player:" + character.InstanceId;
            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);

            var slot = FindTutorialInscriptionSlot(character, inscriptionType);
            var inscription = FindTutorialBagInscription(inscriptionType);
            if (slot == null || inscription == null)
            {
                AddLog("引导装备穿戴条件不足", false);
                return;
            }

            var result = runtime.UseInscriptionInSlot(inscription.InstanceId, character.InstanceId, slot.SlotIndex);
            AddLog(result.Success ? FullCharacterName(character) + " 已穿戴" + FormatInscriptionType(inscriptionType) + "装备" : "装备穿戴失败：" + FormatInventoryReason(result.Reason), false);
        }

        private static InscriptionSlotState FindTutorialInscriptionSlot(CharacterInstance character, string inscriptionType)
        {
            if (character == null)
            {
                return null;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null || !slot.Unlocked)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
                if (InventoryService.CanWriteToSlot(inscriptionType, slot.SlotType))
                {
                    return slot;
                }
            }

            return null;
        }

        private InscriptionInstance FindTutorialBagInscription(string inscriptionType)
        {
            if (runtime == null || runtime.State == null || runtime.State.Inscriptions == null)
            {
                return null;
            }

            foreach (var inscription in runtime.State.Inscriptions)
            {
                if (inscription != null && InventoryService.CanWriteToSlot(inscription.InscriptionType, inscriptionType))
                {
                    return inscription;
                }
            }

            return null;
        }

        private bool TryFindTutorialInscriptionTarget(int step, out CharacterInstance character, out InscriptionSlotState slot, out InscriptionInstance inscription)
        {
            inscription = null;
            if (!TryFindTutorialInscriptionSlotTarget(step, out character, out slot))
            {
                return false;
            }

            var inscriptionType = TutorialInscriptionType(step);
            inscription = FindTutorialBagInscriptionForSlot(inscriptionType, slot);
            return inscription != null;
        }

        private bool TryFindTutorialInscriptionSlotTarget(int step, out CharacterInstance character, out InscriptionSlotState slot)
        {
            character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            slot = null;
            if (character == null)
            {
                return false;
            }

            selectedRoleCharacterId = character.InstanceId;
            selectedBattleDetailUnitId = "player:" + character.InstanceId;
            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);

            slot = FindTutorialInscriptionSlot(character, TutorialInscriptionType(step));
            return slot != null;
        }

        private InscriptionInstance FindTutorialBagInscriptionForSlot(string inscriptionType, InscriptionSlotState slot)
        {
            if (runtime == null || runtime.State == null || runtime.State.Inscriptions == null || slot == null)
            {
                return null;
            }

            foreach (var inscription in runtime.State.Inscriptions)
            {
                if (inscription != null
                    && InventoryService.CanWriteToSlot(inscription.InscriptionType, inscriptionType)
                    && InventoryService.CanWriteToSlot(inscription.InscriptionType, slot.SlotType))
                {
                    return inscription;
                }
            }

            return null;
        }

        private void OpenTutorialInscriptionSlotPicker(int step)
        {
            if (!TryFindTutorialInscriptionSlotTarget(step, out var character, out var slot))
            {
                RequestRefreshAll();
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            selectedBattleDetailUnitId = "player:" + character.InstanceId;
            SaveGameSilently();
            ShowInscriptionSlotPicker(character, slot.SlotIndex, false);
        }

        private void SelectTutorialInscriptionCandidate(int step)
        {
            if (!TryFindTutorialInscriptionTarget(step, out var character, out var slot, out var inscription))
            {
                RequestRefreshAll();
                return;
            }

            SaveGameSilently();
            ShowBagInscriptionDetailForSlot(character, slot.SlotIndex, inscription, false);
        }

        private void ConfirmTutorialInscriptionEquip(int step)
        {
            if (!TryFindTutorialInscriptionTarget(step, out var character, out var slot, out var inscription))
            {
                RequestRefreshAll();
                return;
            }

            EquipInscriptionToSlot(character, slot.SlotIndex, inscription.InstanceId, false);
            if (IsTutorialCharacterEquippedWithInscriptionType(TutorialCharacterModelId(step), TutorialInscriptionType(step)))
            {
                runtime.State.TutorialStep = step + 1;
                SaveGameSilently();
                RequestRefreshAll();
            }
        }

        private CharacterInstance FindPlayerCharacterByModel(string modelId)
        {
            if (runtime == null || runtime.State == null || string.IsNullOrWhiteSpace(modelId))
            {
                return null;
            }

            for (var i = 0; i < runtime.State.Characters.Count; i++)
            {
                var character = runtime.State.Characters[i];
                if (character != null && character.ModelId == modelId)
                {
                    return character;
                }
            }

            return null;
        }

        private TutorialAction GetTutorialAction(int step)
        {
            if (HasChapterWorldMap())
            {
                return GetChapterMapTutorialAction(step);
            }

            switch (step)
            {
                case 1:
                    return new TutorialAction(
                        TutorialActionKind.WaitForBattle,
                        new Vector2(0.43f, 0.37f),
                        new Vector2(0.57f, 0.47f),
                        "TXT_TUTORIAL_STEP_001",
                        true,
                        false);
                case 2:
                    return new TutorialAction(
                        TutorialActionKind.WaitForBattle,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_002",
                        true,
                        false);
                case 3:
                    return new TutorialAction(
                        TutorialActionKind.WaitForBattle,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_003",
                        false,
                        false);
                case 4:
                    return new TutorialAction(
                        TutorialActionKind.SelectBattleCharacter,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_004",
                        false,
                        true);
                case 5:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_005",
                        false,
                        true);
                case 6:
                    return GetInscriptionTutorialAction(step);
                case 7:
                    return GetInscriptionTutorialAction(step);
                case 8:
                    return GetInscriptionTutorialAction(step);
                case 9:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_009",
                        false,
                        true);
                case 10:
                    return new TutorialAction(
                        TutorialActionKind.ContinueBattle,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_010",
                        false,
                        true);
                case 11:
                    return new TutorialAction(
                        TutorialActionKind.ContinueBattle,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_011",
                        false,
                        true);
                case 12:
                    return new TutorialAction(
                        TutorialActionKind.SelectBattleCharacter,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_012",
                        false,
                        true);
                case 13:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_013",
                        false,
                        true);
                case 14:
                    return new TutorialAction(
                        TutorialActionKind.AutoEquipInscription,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_014",
                        false,
                        true);
                case 15:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_015",
                        false,
                        true);
                case 16:
                    return new TutorialAction(
                        TutorialActionKind.SelectBattleCharacter,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_016",
                        false,
                        true);
                case 17:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_017",
                        false,
                        true);
                case 18:
                    return new TutorialAction(
                        TutorialActionKind.AutoEquipInscription,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_018",
                        false,
                        true);
                case 19:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_019",
                        false,
                        true);
                case 20:
                    return new TutorialAction(
                        TutorialActionKind.SelectBattleCharacter,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_020",
                        false,
                        true);
                case 21:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_021",
                        false,
                        true);
                case 22:
                    return new TutorialAction(
                        TutorialActionKind.AutoEquipInscription,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_022",
                        false,
                        true);
                case 23:
                    return new TutorialAction(
                        TutorialActionKind.OpenTeamPanel,
                        TutorialTeamNavAnchorMin,
                        TutorialTeamNavAnchorMax,
                        "TXT_TUTORIAL_STEP_023",
                        false,
                        true);
                case 24:
                    return new TutorialAction(
                        TutorialActionKind.MoveCharacterToFrontMiddle,
                        TutorialTeamFrontMiddleAnchorMin,
                        TutorialTeamFrontMiddleAnchorMax,
                        "TXT_TUTORIAL_STEP_024",
                        false,
                        true);
                case 25:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialTeamNavAnchorMin,
                        TutorialTeamNavAnchorMax,
                        "TXT_TUTORIAL_STEP_025",
                        false,
                        true);
                case 26:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_026",
                        false,
                        true);
                case 27:
                    return new TutorialAction(
                        TutorialActionKind.UseBattleSpeed,
                        TutorialBattleSpeedAnchorMin,
                        TutorialBattleSpeedAnchorMax,
                        "TXT_TUTORIAL_STEP_027",
                        false,
                        true);
                case 28:
                    return new TutorialAction(
                        TutorialActionKind.OpenBattleStats,
                        TutorialBattleStatsAnchorMin,
                        TutorialBattleStatsAnchorMax,
                        "TXT_TUTORIAL_STEP_028",
                        false,
                        true);
                case 29:
                    return new TutorialAction(
                        TutorialActionKind.SelectBattleCharacter,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_029",
                        false,
                        true);
                case 30:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_030",
                        false,
                        true);
                case 31:
                    return new TutorialAction(
                        TutorialActionKind.AutoEquipInscription,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_031",
                        false,
                        true);
                case 32:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_032",
                        false,
                        true);
                case 33:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_033",
                        false,
                        true);
                case 34:
                    return new TutorialAction(
                        TutorialActionKind.SelectBattleCharacter,
                        TutorialBattleCharacterAnchorMin,
                        TutorialBattleCharacterAnchorMax,
                        "TXT_TUTORIAL_STEP_034",
                        false,
                        true);
                case 35:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_035",
                        false,
                        true);
                case 36:
                    return new TutorialAction(
                        TutorialActionKind.AutoEquipInscription,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_036",
                        false,
                        true);
                case 37:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_037",
                        false,
                        true);
                case 38:
                    return new TutorialAction(
                        TutorialActionKind.OpenQuestPanel,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_038",
                        false,
                        false);
                case 39:
                    return new TutorialAction(
                        TutorialActionKind.ContinueBattle,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_039",
                        false,
                        false);
                default:
                    return new TutorialAction(
                        TutorialActionKind.ContinueBattle,
                        TutorialHandAnchorMin(step),
                        TutorialHandAnchorMax(step),
                        "TXT_TUTORIAL_EMPTY",
                        ShouldHideTutorialUntilTowerProgressChanges(step),
                        false);
            }
        }

        private TutorialAction GetInscriptionTutorialAction(int step)
        {
            var kind = ResolveInscriptionTutorialActionKind();
            switch (kind)
            {
                case TutorialActionKind.SelectInscriptionCandidate:
                    return new TutorialAction(
                        TutorialActionKind.SelectInscriptionCandidate,
                        TutorialInscriptionCandidateAnchorMin,
                        TutorialInscriptionCandidateAnchorMax,
                        TutorialInscriptionSelectTextId(step),
                        false,
                        true);
                case TutorialActionKind.ConfirmInscriptionEquip:
                    return new TutorialAction(
                        TutorialActionKind.ConfirmInscriptionEquip,
                        TutorialInscriptionEquipButtonAnchorMin,
                        TutorialInscriptionEquipButtonAnchorMax,
                        TutorialInscriptionConfirmTextId(step),
                        false,
                        true);
                default:
                    return new TutorialAction(
                        TutorialActionKind.OpenInscriptionSlotPicker,
                        TutorialInscriptionSlotAnchorMin,
                        TutorialInscriptionSlotAnchorMax,
                        TutorialStepTextId(step),
                        false,
                        true);
            }
        }

        private TutorialActionKind ResolveInscriptionTutorialActionKind()
        {
            if (FindChildRect(modalLayer, "BagInscriptionDetailPanel") != null)
            {
                return TutorialActionKind.ConfirmInscriptionEquip;
            }

            if (FindChildRect(modalLayer, "InscriptionSlotPickerPanel") != null)
            {
                return TutorialActionKind.SelectInscriptionCandidate;
            }

            return TutorialActionKind.OpenInscriptionSlotPicker;
        }

        private static string TutorialInscriptionSelectTextId(int step)
        {
            return TutorialStepTextId(step) + "_SELECT";
        }

        private static string TutorialInscriptionConfirmTextId(int step)
        {
            return TutorialStepTextId(step) + "_CONFIRM";
        }

        private static string TutorialStepTextId(int step)
        {
            return "TXT_TUTORIAL_STEP_" + step.ToString("D3");
        }

        private static string TutorialCharacterModelId(int step)
        {
            switch (step)
            {
                case 4:
                case 5:
                case 6:
                case 7:
                case 8:
                case 29:
                case 30:
                case 31:
                case 32:
                    return "char_sw_wind_vagabond";
                case 12:
                case 13:
                case 14:
                    return "char_sw_water_howl";
                case 16:
                case 17:
                case 18:
                    return "char_sw_fire_hellhound";
                case 20:
                case 21:
                case 22:
                case 24:
                    return "char_sw_fire_warbear";
                case 34:
                case 35:
                case 36:
                    return "char_sw_wind_imp";
                default:
                    return string.Empty;
            }
        }

        private static int TutorialTargetLevel(int step)
        {
            switch (step)
            {
                case 5:
                case 13:
                case 17:
                case 21:
                case 35:
                    return 5;
                case 30:
                    return 9;
                case 32:
                    return 10;
                default:
                    return 1;
            }
        }

        private static string TutorialInscriptionType(int step)
        {
            switch (step)
            {
                case 6:
                    return "Weapon";
                case 7:
                    return "Top";
                case 8:
                    return "Bottom";
                default:
                    return string.Empty;
            }
        }

        private bool ShouldHideTutorialUntilTowerProgressChanges(int step)
        {
            return step == 1 || step == 2;
        }

        private bool ShouldWaitForTutorialGate(int step)
        {
            if (runtime == null || runtime.State == null)
            {
                return false;
            }

            switch (step)
            {
                case 2:
                    return runtime.State.CurrentStage != 1 || runtime.State.StageProgress <= 0 || runtime.State.TowerNextStageReady;
                case 3:
                case 4:
                    return !IsFirstStageBossCleared();
                case 5:
                case 6:
                case 7:
                case 8:
                    return !IsFirstStageBossCleared();
                case 10:
                case 11:
                    return runtime.State.CurrentStage < 2;
                case 12:
                    return !IsStageBossCleared(2) || FindPlayerCharacterByModel("char_sw_water_howl") == null;
                case 13:
                case 14:
                    return !IsStageBossCleared(2) || FindPlayerCharacterByModel("char_sw_water_howl") == null;
                case 16:
                    return !IsStageBossCleared(3);
                case 17:
                case 18:
                    return !IsStageBossCleared(3);
                case 19:
                    return !IsStageBossCleared(3) || !IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_fire_hellhound", 3);
                case 20:
                    return !IsStageBossCleared(4) || FindPlayerCharacterByModel("char_sw_fire_warbear") == null;
                case 21:
                case 22:
                    return !IsStageBossCleared(4) || FindPlayerCharacterByModel("char_sw_fire_warbear") == null;
                case 23:
                case 24:
                    return !IsStageBossCleared(4) || !IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_fire_warbear", 3);
                case 26:
                    return !IsStageBossCleared(4) || !IsTutorialCharacterAtPosition("char_sw_fire_warbear", RuntimeGameRules.RowFront, 2);
                case 27:
                case 28:
                    return runtime.State.CurrentStage != 5 || runtime.State.TowerNextStageReady;
                case 29:
                case 30:
                case 31:
                case 32:
                    return !IsStageBossCleared(5)
                        || (step == 32 && !IsTutorialCharacterFullEquipmentTier("char_sw_wind_vagabond", 1));
                case 33:
                    return !IsStageBossCleared(5) || !IsTutorialCharacterAtLeastLevel("char_sw_wind_vagabond", 10);
                case 34:
                    return !IsStageBossCleared(6) || FindPlayerCharacterByModel("char_sw_wind_imp") == null;
                case 35:
                case 36:
                    return !IsStageBossCleared(6) || FindPlayerCharacterByModel("char_sw_wind_imp") == null;
                case 37:
                    return !IsStageBossCleared(6) || !IsTutorialCharacterEquippedSlotCountAtLeast("char_sw_wind_imp", 3);
                case 38:
                    return runtime.State.CurrentStage < 7;
                default:
                    return false;
            }
        }

        private void ResumeTowerAutomationForTutorialGate(int step)
        {
            if (!ShouldRunTowerWhileWaitingForTutorialGate(step))
            {
                return;
            }

            EnsureTowerAutomationRunning();
        }

        private static bool ShouldRunTowerWhileWaitingForTutorialGate(int step)
        {
            switch (step)
            {
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                case 11:
                case 12:
                case 13:
                case 14:
                case 15:
                case 16:
                case 17:
                case 18:
                case 19:
                case 20:
                case 21:
                case 22:
                case 23:
                case 24:
                case 25:
                case 26:
                case 27:
                case 28:
                case 29:
                case 30:
                case 31:
                case 32:
                case 33:
                case 34:
                case 35:
                case 36:
                case 37:
                case 38:
                case 39:
                    return true;
                default:
                    return false;
            }
        }

        private bool IsFirstStageBossCleared()
        {
            return IsStageBossCleared(1);
        }

        private bool IsStageBossCleared(int stage)
        {
            return runtime != null
                && runtime.State != null
                && (runtime.State.CurrentStage > stage
                    || runtime.State.CurrentStage == stage && runtime.State.TowerNextStageReady);
        }

        private bool IsTutorialStepTemporarilyHidden(int step)
        {
            if (IsTutorialFullyUnlocked() || runtime == null || runtime.State == null || hiddenTutorialStep != step)
            {
                return false;
            }

            return runtime.State.CurrentStage == hiddenTutorialStage
                && runtime.State.StageProgress == hiddenTutorialProgress;
        }

        private void HideTutorialStepUntilTowerProgressChanges(int step)
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            hiddenTutorialStep = step;
            hiddenTutorialStage = runtime.State.CurrentStage;
            hiddenTutorialProgress = runtime.State.StageProgress;
            if (tutorialLayer != null)
            {
                StopTutorialHandAnimation();
                StopTutorialBubbleFloat();
                ClearChildren(tutorialLayer);
            }
        }

        private static Vector2 TutorialTapAnchorMin(TutorialAction action)
        {
            return action.TargetsGameArea ? action.AnchorMin : TutorialFreeTapAnchorMin;
        }

        private static Vector2 TutorialTapAnchorMax(TutorialAction action)
        {
            return action.TargetsGameArea ? action.AnchorMax : TutorialFreeTapAnchorMax;
        }

        private void ResolveTutorialDynamicTapAnchors(int step, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            var actionKind = GetTutorialAction(step).Kind;
            if (actionKind == TutorialActionKind.OpenChapterVillageNode)
            {
                TryResolveNamedRectAnchors("TutorialChapterNode_Village", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.OpenChapterNpcOptions)
            {
                TryResolveNamedRectAnchors("TutorialChapterNpc_Elder", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.StartChapterVillageTask)
            {
                TryResolveNamedRectAnchors("TutorialChapterNpc_Task", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.OpenChapterWildNode)
            {
                TryResolveNamedRectAnchors("TutorialChapterNode_Hellhound", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.StartChapterWildBattle)
            {
                TryResolveNamedRectAnchors("TutorialChapterAction_IdleBattle", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.OpenChapterDungeonNode)
            {
                TryResolveNamedRectAnchors("TutorialChapterNode_Dungeon", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.EnterChapterDungeon)
            {
                TryResolveNamedRectAnchors("TutorialChapterAction_EnterDungeon", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.OpenQuestPanel)
            {
                TryResolveBottomNavButtonAnchors(MainPanel.Quest, ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.AdvanceNextStage)
            {
                TryResolveNextStageButtonAnchors(ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.OpenRolePanel)
            {
                TryResolveBottomNavButtonAnchors(MainPanel.Role, ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.OpenTeamPanel)
            {
                TryResolveBottomNavButtonAnchors(MainPanel.Team, ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.ReturnTower)
            {
                TryResolveBottomNavButtonAnchors(TutorialReturnTowerSourcePanel(step), ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.OpenBattleStats)
            {
                TryResolveNamedRectAnchors("BattleStatsButton", ref anchorMin, ref anchorMax, 8f, 8f);
                return;
            }

            if (actionKind == TutorialActionKind.UseBattleSpeed)
            {
                TryResolveNamedRectAnchors("BattleSpeedButton", ref anchorMin, ref anchorMax, 8f, 8f);
                return;
            }

            if (actionKind == TutorialActionKind.UpgradeCharacter)
            {
                TryResolveNamedRectAnchors("CharacterDetailUpgradeButton", ref anchorMin, ref anchorMax, 8f, 8f);
                return;
            }

            if (actionKind == TutorialActionKind.AutoEquipInscription)
            {
                TryResolveNamedRectAnchors("CharacterDetailAutoEquipButton", ref anchorMin, ref anchorMax, 8f, 8f);
                return;
            }

            if (actionKind == TutorialActionKind.OpenInscriptionSlotPicker)
            {
                TryResolveTutorialInscriptionSlotAnchors(step, ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.SelectInscriptionCandidate)
            {
                if (tutorialInscriptionCandidateRect != null
                    && TryResolveRectTransformAnchors(tutorialInscriptionCandidateRect, ref anchorMin, ref anchorMax, 10f, 10f))
                {
                    return;
                }

                TryResolveNamedRectAnchors("TutorialInscriptionCandidate", ref anchorMin, ref anchorMax, 10f, 10f);
                return;
            }

            if (actionKind == TutorialActionKind.ConfirmInscriptionEquip)
            {
                if (tutorialInscriptionEquipButtonRect != null)
                {
                    TryResolveRectTransformAnchors(tutorialInscriptionEquipButtonRect, ref anchorMin, ref anchorMax, 10f, 8f);
                }

                return;
            }

            if (actionKind == TutorialActionKind.MoveCharacterToFrontMiddle)
            {
                TryResolveTutorialTeamDragAnchors(step, ref anchorMin, ref anchorMax);
                return;
            }

            if (TryResolveTutorialProfessionTagAnchors(step, ref anchorMin, ref anchorMax))
            {
                return;
            }

            if (actionKind == TutorialActionKind.SelectBattleCharacter)
            {
                TryResolveTutorialBattleCharacterAnchors(step, ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind != TutorialActionKind.SelectCharacter)
            {
                return;
            }

            TryResolveRoleRosterCardAnchors(TutorialCharacterModelId(step), ref anchorMin, ref anchorMax);
        }

        private bool TryResolveTutorialProfessionTagAnchors(int step, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            var modelId = TutorialProfessionTagModelId(step);
            return !string.IsNullOrWhiteSpace(modelId)
                && TryResolveNamedRectCenterAnchors(
                    "BattleOverheadProfessionTag_" + SanitizeRectName(modelId),
                    ref anchorMin,
                    ref anchorMax,
                    24f,
                    24f);
        }

        private static string TutorialProfessionTagModelId(int step)
        {
            switch (step)
            {
                case 10:
                    return "char_sw_wind_vagabond";
                case 11:
                    return "char_sw_fire_hellhound";
                case 12:
                    return "char_sw_water_howl";
                default:
                    return string.Empty;
            }
        }

        private bool TryResolveBottomNavButtonAnchors(MainPanel panel, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            return TryResolveNamedRectAnchors(GetBottomNavButtonRectName(panel), ref anchorMin, ref anchorMax, 8f, 8f);
        }

        private bool TryResolveNextStageButtonAnchors(ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            if (nextTowerStageButtonRect != null
                && TryResolveRectTransformAnchors(nextTowerStageButtonRect, ref anchorMin, ref anchorMax, 8f, 8f))
            {
                return true;
            }

            return TryResolveNamedRectAnchors("NextTowerStageButton", ref anchorMin, ref anchorMax, 8f, 8f);
        }

        private bool TryResolveTutorialInscriptionSlotAnchors(int step, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            if (!TryFindTutorialInscriptionSlotTarget(step, out var character, out var slot))
            {
                return false;
            }

            var key = TutorialInscriptionSlotKey(character.InstanceId, slot.SlotIndex);
            if (tutorialInscriptionSlotRectByKey.TryGetValue(key, out var rect)
                && TryResolveRectTransformAnchors(rect, ref anchorMin, ref anchorMax, 8f, 8f))
            {
                return true;
            }

            return TryResolveNamedRectAnchors("TutorialInscriptionSlot", ref anchorMin, ref anchorMax, 8f, 8f);
        }

        private static string TutorialInscriptionSlotKey(string characterInstanceId, int slotIndex)
        {
            return string.IsNullOrWhiteSpace(characterInstanceId)
                ? string.Empty
                : characterInstanceId + ":" + slotIndex;
        }

        private bool TryResolveNamedRectAnchors(string rectName, ref Vector2 anchorMin, ref Vector2 anchorMax, float horizontalPaddingPixels, float verticalPaddingPixels)
        {
            if (string.IsNullOrWhiteSpace(rectName))
            {
                return false;
            }

            var rect = FindTutorialAnchorRect(rectName);
            if (rect == null)
            {
                return false;
            }

            return TryResolveRectTransformAnchors(rect, ref anchorMin, ref anchorMax, horizontalPaddingPixels, verticalPaddingPixels);
        }

        private bool TryResolveNamedRectCenterAnchors(string rectName, ref Vector2 anchorMin, ref Vector2 anchorMax, float widthPixels, float heightPixels)
        {
            if (string.IsNullOrWhiteSpace(rectName))
            {
                return false;
            }

            var rect = FindTutorialAnchorRect(rectName);
            if (rect == null)
            {
                return false;
            }

            return TryResolveRectTransformCenterAnchors(rect, ref anchorMin, ref anchorMax, widthPixels, heightPixels);
        }

        private RectTransform FindTutorialAnchorRect(string rectName)
        {
            if (string.IsNullOrWhiteSpace(rectName))
            {
                return null;
            }

            var roots = new[]
            {
                contentRoot,
                navRoot,
                statusRoot,
                modalLayer,
                tutorialLayer,
            };

            for (var i = 0; i < roots.Length; i++)
            {
                var rect = FindChildRect(roots[i], rectName);
                if (rect != null)
                {
                    return rect;
                }
            }

            return null;
        }

        private TutorialAction GetChapterMapTutorialAction(int step)
        {
            switch (step)
            {
                case 1:
                    return new TutorialAction(
                        TutorialActionKind.OpenChapterVillageNode,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_CHAPTER_001",
                        false,
                        true);
                case 2:
                    return new TutorialAction(
                        TutorialActionKind.OpenChapterNpcOptions,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_CHAPTER_002",
                        false,
                        true);
                case 3:
                    return new TutorialAction(
                        TutorialActionKind.StartChapterVillageTask,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_CHAPTER_003",
                        false,
                        true);
                case 4:
                    return new TutorialAction(
                        TutorialActionKind.OpenChapterWildNode,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_CHAPTER_004",
                        false,
                        true);
                case 5:
                    return new TutorialAction(
                        TutorialActionKind.StartChapterWildBattle,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_CHAPTER_005",
                        false,
                        true);
                default:
                    return new TutorialAction(
                        TutorialActionKind.ContinueBattle,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_EMPTY",
                        false,
                        false);
            }
        }

        private bool TryResolveRoleRosterCardAnchors(string modelId, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            if (string.IsNullOrWhiteSpace(modelId)
                || tutorialLayer == null
                || !roleRosterCardByModelId.TryGetValue(modelId, out var card)
                || card == null)
            {
                return TryResolveNamedRectAnchors(GetRoleRosterCardRectName(modelId), ref anchorMin, ref anchorMax, 10f, 10f);
            }

            return TryResolveRectTransformAnchors(card, ref anchorMin, ref anchorMax, 10f, 10f)
                || TryResolveNamedRectAnchors(GetRoleRosterCardRectName(modelId), ref anchorMin, ref anchorMax, 10f, 10f);
        }

        private bool TryResolveTutorialBattleCharacterAnchors(int step, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            var modelId = TutorialCharacterModelId(step);
            if (!string.IsNullOrWhiteSpace(modelId)
                && tutorialBattleCharacterRectByModelId.TryGetValue(modelId, out var rect)
                && rect != null
                && TryResolveRectTransformAnchors(rect, ref anchorMin, ref anchorMax, 12f, 12f))
            {
                return true;
            }

            return TryResolveNamedRectAnchors("BattleCharacter_" + SanitizeRectName(modelId), ref anchorMin, ref anchorMax, 12f, 12f);
        }

        private static string GetRoleRosterCardRectName(string modelId)
        {
            return "RoleRosterCard_" + SanitizeRectName(modelId);
        }

        private static string SanitizeRectName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                builder.Append(char.IsLetterOrDigit(c) ? c : '_');
            }

            return builder.ToString();
        }

        private bool TryResolveRectTransformCenterAnchors(RectTransform rectTransform, ref Vector2 anchorMin, ref Vector2 anchorMax, float widthPixels, float heightPixels)
        {
            if (rectTransform == null || tutorialLayer == null)
            {
                return false;
            }

            Canvas.ForceUpdateCanvases();
            var worldCenter = rectTransform.TransformPoint(rectTransform.rect.center);
            if (!TryWorldPointToNormalizedTutorialAnchor(worldCenter, out var center))
            {
                return false;
            }

            var rootRect = tutorialLayer.rect;
            var halfWidth = widthPixels * 0.5f / Mathf.Max(1f, rootRect.width);
            var halfHeight = heightPixels * 0.5f / Mathf.Max(1f, rootRect.height);
            anchorMin = new Vector2(
                Mathf.Clamp01(center.x - halfWidth),
                Mathf.Clamp01(center.y - halfHeight));
            anchorMax = new Vector2(
                Mathf.Clamp01(center.x + halfWidth),
                Mathf.Clamp01(center.y + halfHeight));
            return anchorMax.x > anchorMin.x && anchorMax.y > anchorMin.y;
        }

        private bool TryResolveRectTransformAnchors(RectTransform rectTransform, ref Vector2 anchorMin, ref Vector2 anchorMax, float horizontalPaddingPixels, float verticalPaddingPixels)
        {
            if (rectTransform == null || tutorialLayer == null)
            {
                return false;
            }

            Canvas.ForceUpdateCanvases();
            var worldCorners = new Vector3[4];
            rectTransform.GetWorldCorners(worldCorners);
            if (!TryWorldPointToNormalizedTutorialAnchor(worldCorners[0], out var bottomLeft)
                || !TryWorldPointToNormalizedTutorialAnchor(worldCorners[2], out var topRight))
            {
                return false;
            }

            var rootRect = tutorialLayer.rect;
            var horizontalPadding = horizontalPaddingPixels / Mathf.Max(1f, rootRect.width);
            var verticalPadding = verticalPaddingPixels / Mathf.Max(1f, rootRect.height);
            anchorMin = new Vector2(
                Mathf.Clamp01(Mathf.Min(bottomLeft.x, topRight.x) - horizontalPadding),
                Mathf.Clamp01(Mathf.Min(bottomLeft.y, topRight.y) - verticalPadding));
            anchorMax = new Vector2(
                Mathf.Clamp01(Mathf.Max(bottomLeft.x, topRight.x) + horizontalPadding),
                Mathf.Clamp01(Mathf.Max(bottomLeft.y, topRight.y) + verticalPadding));
            return anchorMax.x > anchorMin.x && anchorMax.y > anchorMin.y;
        }

        private bool TryWorldPointToNormalizedTutorialAnchor(Vector3 worldPoint, out Vector2 anchor)
        {
            anchor = Vector2.zero;
            if (tutorialLayer == null)
            {
                return false;
            }

            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldPoint);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(tutorialLayer, screenPoint, null, out var localPoint))
            {
                return false;
            }

            var rect = tutorialLayer.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return false;
            }

            anchor = new Vector2(
                Mathf.Clamp01((localPoint.x - rect.xMin) / rect.width),
                Mathf.Clamp01((localPoint.y - rect.yMin) / rect.height));
            return true;
        }

        private void StartTutorialPointerAnimation(RectTransform pointer, RectTransform ripple, RectTransform pulse)
        {
            StopTutorialHandAnimation();
            if (pointer == null)
            {
                return;
            }

            tutorialHandTransform = pointer;
            tutorialHandAnimationCoroutine = StartCoroutine(AnimateTutorialPointer(pointer, ripple, pulse));
        }

        private void StartTutorialDragPathAnimation(RectTransform pointer, RectTransform ripple, RectTransform pulse, Vector2 anchorMin, Vector2 anchorMax)
        {
            StopTutorialHandAnimation();
            if (pointer == null)
            {
                return;
            }

            tutorialHandTransform = pointer;
            tutorialHandAnimationCoroutine = StartCoroutine(AnimateTutorialDragPath(pointer, ripple, pulse, anchorMin, anchorMax));
        }

        private void StopTutorialHandAnimation()
        {
            if (tutorialHandAnimationCoroutine != null)
            {
                StopCoroutine(tutorialHandAnimationCoroutine);
                tutorialHandAnimationCoroutine = null;
            }

            if (tutorialHandTransform != null)
            {
                tutorialHandTransform.localScale = Vector3.one;
                tutorialHandTransform.localRotation = Quaternion.identity;
                tutorialHandTransform = null;
            }
        }

        private void StartTutorialBubbleFloat(RectTransform bubble)
        {
            StopTutorialBubbleFloat();
            if (bubble == null)
            {
                return;
            }

            tutorialBubbleTransform = bubble;
            tutorialBubbleFloatCoroutine = StartCoroutine(AnimateTutorialBubbleFloat(bubble));
        }

        private void StopTutorialBubbleFloat()
        {
            if (tutorialBubbleFloatCoroutine != null)
            {
                StopCoroutine(tutorialBubbleFloatCoroutine);
                tutorialBubbleFloatCoroutine = null;
            }

            if (tutorialBubbleTransform != null)
            {
                tutorialBubbleTransform.anchoredPosition = Vector2.zero;
                tutorialBubbleTransform = null;
            }
        }

        private IEnumerator AnimateTutorialBubbleFloat(RectTransform bubble)
        {
            var frame = 0;
            while (bubble != null && bubble.gameObject != null)
            {
                var phase = (frame % 24) / 24f;
                var y = Mathf.Sin(phase * Mathf.PI * 2f) * TutorialBubbleFloatAmplitude;
                bubble.anchoredPosition = new Vector2(0f, y);
                frame++;
                yield return new WaitForSeconds(TutorialBubbleFloatFrameSeconds);
            }

            tutorialBubbleFloatCoroutine = null;
            if (tutorialBubbleTransform == bubble)
            {
                tutorialBubbleTransform = null;
            }
        }

        private IEnumerator AnimateTutorialPointer(RectTransform pointer, RectTransform ripple, RectTransform pulse)
        {
            var frame = 0;
            while (pointer != null && pointer.gameObject != null)
            {
                var cycle = frame % 8;
                switch (frame)
                {
                    case 0:
                        pointer.localScale = Vector3.one;
                        pointer.localRotation = Quaternion.identity;
                        break;
                    case 1:
                        pointer.localScale = new Vector3(0.94f, 0.94f, 1f);
                        pointer.localRotation = Quaternion.identity;
                        break;
                    case 2:
                        pointer.localScale = new Vector3(1.04f, 1.04f, 1f);
                        pointer.localRotation = Quaternion.identity;
                        break;
                    default:
                        pointer.localScale = Vector3.one;
                        pointer.localRotation = Quaternion.identity;
                        break;
                }

                ApplyTutorialTapRippleFrame(ripple, cycle);
                ApplyTutorialTapPulseFrame(pulse, cycle);
                frame = (frame + 1) % 8;
                yield return new WaitForSeconds(TutorialHandAnimationFrameSeconds);
            }

            tutorialHandAnimationCoroutine = null;
            if (tutorialHandTransform == pointer)
            {
                tutorialHandTransform = null;
            }
        }

        private IEnumerator AnimateTutorialDragPath(RectTransform pointer, RectTransform ripple, RectTransform pulse, Vector2 anchorMin, Vector2 anchorMax)
        {
            var frame = 0;
            const int dragLoopFrames = 20;
            const int dragRippleFrames = 10;
            while (pointer != null && pointer.gameObject != null)
            {
                var phase = (frame % dragLoopFrames) / (float)dragLoopFrames;
                var movePhase = Mathf.Clamp01(phase / 0.75f);
                var eased = Mathf.SmoothStep(0f, 1f, movePhase);
                var start = new Vector2(0.18f, 0.18f);
                var end = new Vector2(0.82f, 0.68f);
                var normalized = Vector2.Lerp(start, end, eased);
                pointer.anchorMin = normalized;
                pointer.anchorMax = normalized;
                pointer.anchoredPosition = new Vector2(28f, -31f);
                pointer.localScale = phase < 0.10f ? new Vector3(0.94f, 0.94f, 1f) : Vector3.one;
                pointer.localRotation = Quaternion.Euler(0f, 0f, -26f);

                var cycle = frame % dragRippleFrames;
                if (ripple != null)
                {
                    ripple.anchorMin = normalized;
                    ripple.anchorMax = normalized;
                    ripple.anchoredPosition = Vector2.zero;
                }

                if (pulse != null)
                {
                    pulse.anchorMin = normalized;
                    pulse.anchorMax = normalized;
                    pulse.anchoredPosition = Vector2.zero;
                }

                ApplyTutorialDragRippleFrame(ripple, cycle);
                ApplyTutorialDragPulseFrame(pulse, cycle);
                frame = (frame + 1) % dragLoopFrames;
                yield return new WaitForSeconds(TutorialHandAnimationFrameSeconds);
            }

            tutorialHandAnimationCoroutine = null;
            if (tutorialHandTransform == pointer)
            {
                tutorialHandTransform = null;
            }
        }

        private static void ApplyTutorialTapRippleFrame(RectTransform ripple, int frame)
        {
            if (ripple == null)
            {
                return;
            }

            var image = ripple.GetComponent<Image>();
            var active = frame >= 2 && frame <= 6;
            if (!active)
            {
                if (image != null)
                {
                    image.color = TransparentColor;
                }

                return;
            }

            var t = (frame - 2) / 4f;
            var size = Mathf.Lerp(TutorialTapRippleStartSize, TutorialTapRippleEndSize, t);
            ripple.sizeDelta = new Vector2(size, size);
            if (image != null)
            {
                image.color = new Color(1f, 0.90f, 0.22f, Mathf.Lerp(0.90f, 0f, t));
            }
        }

        private static void ApplyTutorialTapPulseFrame(RectTransform pulse, int frame)
        {
            if (pulse == null)
            {
                return;
            }

            var image = pulse.GetComponent<Image>();
            var active = frame >= 1 && frame <= 3;
            if (!active)
            {
                if (image != null)
                {
                    image.color = TransparentColor;
                }

                return;
            }

            var t = (frame - 1) / 2f;
            var size = Mathf.Lerp(TutorialTapPulseStartSize, TutorialTapPulseEndSize, t);
            pulse.sizeDelta = new Vector2(size, size);
            if (image != null)
            {
                image.color = new Color(1f, 0.98f, 0.68f, Mathf.Lerp(1f, 0f, t));
            }
        }

        private static void ApplyTutorialDragRippleFrame(RectTransform ripple, int frame)
        {
            if (ripple == null)
            {
                return;
            }

            var image = ripple.GetComponent<Image>();
            var t = (frame % 10) / 9f;
            ripple.sizeDelta = new Vector2(Mathf.Lerp(52f, 96f, t), Mathf.Lerp(52f, 96f, t));
            if (image != null)
            {
                image.color = new Color(1f, 0.86f, 0.25f, Mathf.Lerp(0.86f, 0.16f, t));
            }
        }

        private static void ApplyTutorialDragPulseFrame(RectTransform pulse, int frame)
        {
            if (pulse == null)
            {
                return;
            }

            var image = pulse.GetComponent<Image>();
            var t = (frame % 10) / 9f;
            pulse.sizeDelta = new Vector2(Mathf.Lerp(30f, 58f, t), Mathf.Lerp(30f, 58f, t));
            if (image != null)
            {
                image.color = new Color(1f, 0.98f, 0.68f, Mathf.Lerp(0.92f, 0.08f, t));
            }
        }

        private static Vector2 TutorialPanelAnchorMin(int step)
        {
            switch (step)
            {
                case 1:
                case 2:
                    return new Vector2(0.30f, 0.16f);
                case 3:
                    return new Vector2(0.30f, 0.16f);
                case 4:
                    return new Vector2(0.30f, 0.08f);
                default:
                    return new Vector2(0.30f, 0.58f);
            }
        }

        private static Vector2 TutorialPanelAnchorMax(int step)
        {
            switch (step)
            {
                case 1:
                case 2:
                    return new Vector2(0.88f, 0.31f);
                case 3:
                    return new Vector2(0.88f, 0.31f);
                case 4:
                    return new Vector2(0.88f, 0.23f);
                default:
                    return new Vector2(0.88f, 0.73f);
            }
        }

        private static Vector2 TutorialPanelAnchor(int step)
        {
            var min = TutorialPanelAnchorMin(step);
            var max = TutorialPanelAnchorMax(step);
            return new Vector2((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f);
        }

        private static Vector2 ResolveTutorialPanelAnchor(TutorialActionKind actionKind, int step, Vector2 targetMin, Vector2 targetMax, Vector2 bubbleSize)
        {
            var targetCenter = new Vector2((targetMin.x + targetMax.x) * 0.5f, (targetMin.y + targetMax.y) * 0.5f);
            var targetWidth = Math.Max(0.01f, targetMax.x - targetMin.x);
            var targetHeight = Math.Max(0.01f, targetMax.y - targetMin.y);
            var halfWidth = TutorialBubbleAnchorWidth(bubbleSize) * 0.5f;
            var halfHeight = TutorialBubbleAnchorHeight(bubbleSize) * 0.5f;
            var gapX = Math.Max(0.08f, targetWidth * 0.5f + 0.06f);
            var gapY = Math.Max(0.08f, targetHeight * 0.5f + 0.055f);
            var hasExtraAvoidance = TryResolveTutorialExtraAvoidanceRect(actionKind, out var extraAvoidMin, out var extraAvoidMax);

            if (actionKind == TutorialActionKind.ConfirmInscriptionEquip)
            {
                var detailSafeCandidates = new[]
                {
                    new Vector2(targetMax.x + halfWidth + gapX, targetCenter.y),
                    new Vector2(targetMin.x - halfWidth - gapX, targetCenter.y),
                    new Vector2(targetCenter.x, targetMin.y - halfHeight - gapY),
                };

                for (var i = 0; i < detailSafeCandidates.Length; i++)
                {
                    var detailSafeAnchor = ReserveTutorialNpcSpace(detailSafeCandidates[i], targetMin, targetMax, halfWidth);
                    if (!TutorialBubbleOverlapsBlockedArea(detailSafeAnchor, halfWidth, halfHeight, targetMin, targetMax, hasExtraAvoidance, extraAvoidMin, extraAvoidMax))
                    {
                        return ClampTutorialBubbleAnchor(detailSafeAnchor, halfWidth, halfHeight);
                    }
                }
            }

            var anchor = TutorialPanelAnchor(step);
            if (targetCenter.y < 0.22f)
            {
                anchor = new Vector2(targetCenter.x, targetMax.y + halfHeight + gapY);
            }
            else if (targetCenter.y > 0.76f)
            {
                anchor = new Vector2(targetCenter.x, targetMin.y - halfHeight - gapY);
            }
            else if (targetCenter.x > 0.64f)
            {
                anchor = new Vector2(targetMin.x - halfWidth - gapX, targetCenter.y);
            }
            else if (targetCenter.x < 0.36f)
            {
                anchor = new Vector2(targetMax.x + halfWidth + gapX, targetCenter.y);
            }
            else
            {
                anchor = new Vector2(targetCenter.x, targetMax.y + halfHeight + gapY);
            }

            var preferredAnchor = ReserveTutorialNpcSpace(anchor, targetMin, targetMax, halfWidth);
            if (!TutorialBubbleOverlapsBlockedArea(preferredAnchor, halfWidth, halfHeight, targetMin, targetMax, hasExtraAvoidance, extraAvoidMin, extraAvoidMax))
            {
                return ClampTutorialBubbleAnchor(preferredAnchor, halfWidth, halfHeight);
            }

            var candidates = new[]
            {
                ResolveTutorialBubbleCandidateAboveTarget(targetMin, targetMax, halfWidth, halfHeight, gapY),
                ResolveTutorialBubbleCandidateBesideTarget(targetMin, targetMax, targetCenter, halfWidth, gapX),
                new Vector2(targetCenter.x, targetMin.y - halfHeight - gapY),
                ResolveTutorialBubbleCandidateOppositeSide(targetMin, targetMax, targetCenter, halfWidth, gapX),
                ResolveTutorialBubbleFallbackAnchor(step, targetMin, targetMax, halfWidth, halfHeight),
            };

            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = ReserveTutorialNpcSpace(candidates[i], targetMin, targetMax, halfWidth);
                if (!TutorialBubbleOverlapsBlockedArea(candidate, halfWidth, halfHeight, targetMin, targetMax, hasExtraAvoidance, extraAvoidMin, extraAvoidMax))
                {
                    return ClampTutorialBubbleAnchor(candidate, halfWidth, halfHeight);
                }
            }

            return ClampTutorialBubbleAnchor(ReserveTutorialNpcSpace(candidates[0], targetMin, targetMax, halfWidth), halfWidth, halfHeight);
        }

        private static bool TryResolveTutorialExtraAvoidanceRect(TutorialActionKind actionKind, out Vector2 avoidMin, out Vector2 avoidMax)
        {
            if (actionKind == TutorialActionKind.UpgradeCharacter
                || actionKind == TutorialActionKind.AutoEquipInscription)
            {
                avoidMin = new Vector2(0.50f, 0.30f);
                avoidMax = new Vector2(0.98f, 0.67f);
                return true;
            }

            avoidMin = Vector2.zero;
            avoidMax = Vector2.zero;
            return false;
        }

        private static Vector2 ResolveTutorialBubbleCandidateAboveTarget(Vector2 targetMin, Vector2 targetMax, float halfWidth, float halfHeight, float gapY)
        {
            var x = (targetMin.x + targetMax.x) * 0.5f;
            if (x > 0.58f)
            {
                x = Math.Max(halfWidth + 0.02f, targetMin.x - halfWidth * 0.72f);
            }

            return new Vector2(x, targetMax.y + halfHeight + gapY);
        }

        private static Vector2 ResolveTutorialBubbleCandidateBesideTarget(Vector2 targetMin, Vector2 targetMax, Vector2 targetCenter, float halfWidth, float gapX)
        {
            return targetCenter.x > 0.5f
                ? new Vector2(targetMin.x - halfWidth - gapX, targetCenter.y)
                : new Vector2(targetMax.x + halfWidth + gapX, targetCenter.y);
        }

        private static Vector2 ResolveTutorialBubbleCandidateOppositeSide(Vector2 targetMin, Vector2 targetMax, Vector2 targetCenter, float halfWidth, float gapX)
        {
            return targetCenter.x > 0.5f
                ? new Vector2(targetMax.x + halfWidth + gapX, targetCenter.y)
                : new Vector2(targetMin.x - halfWidth - gapX, targetCenter.y);
        }

        private static Vector2 ResolveTutorialBubbleFallbackAnchor(int step, Vector2 targetMin, Vector2 targetMax, float halfWidth, float halfHeight)
        {
            var anchor = TutorialPanelAnchor(step);
            var targetCenter = new Vector2((targetMin.x + targetMax.x) * 0.5f, (targetMin.y + targetMax.y) * 0.5f);
            if (targetCenter.x > 0.58f && targetCenter.y < 0.62f)
            {
                anchor = new Vector2(0.38f, Math.Max(anchor.y, 0.54f + halfHeight * 0.25f));
            }

            return anchor;
        }

        private static bool ShouldPlaceTutorialNpcOnRight(Vector2 targetMin, Vector2 targetMax)
        {
            var targetCenterX = (targetMin.x + targetMax.x) * 0.5f;
            return targetCenterX < 0.5f;
        }

        private static Vector2 ResolveTutorialNpcAnchor(Vector2 panelAnchor, Vector2 bubbleSize, bool npcOnRight)
        {
            var halfWidth = TutorialBubbleAnchorWidth(bubbleSize) * 0.5f;
            var npcWidth = TutorialNpcSpriteSize / TutorialReferenceScreenWidth;
            var npcHalfHeight = TutorialNpcSpriteSize / TutorialReferenceScreenHeight * 0.5f;
            var anchor = npcOnRight
                ? new Vector2(panelAnchor.x + halfWidth + npcWidth * 0.86f, panelAnchor.y)
                : new Vector2(panelAnchor.x - halfWidth - npcWidth * 0.86f, panelAnchor.y);

            anchor.x = npcOnRight
                ? Mathf.Clamp(anchor.x, npcWidth + 0.02f, 0.98f)
                : Mathf.Clamp(anchor.x, 0.02f, 1f - npcWidth - 0.02f);
            anchor.y = Mathf.Clamp(anchor.y, npcHalfHeight + 0.02f, 1f - npcHalfHeight - 0.02f);
            return anchor;
        }

        private static Vector2 ReserveTutorialNpcSpace(Vector2 anchor, Vector2 targetMin, Vector2 targetMax, float halfWidth)
        {
            var npcOnRight = ShouldPlaceTutorialNpcOnRight(targetMin, targetMax);
            var npcWidth = TutorialNpcSpriteSize / TutorialReferenceScreenWidth;
            if (npcOnRight)
            {
                anchor.x = Mathf.Min(anchor.x, 1f - halfWidth - npcWidth - 0.02f);
            }
            else
            {
                anchor.x = Mathf.Max(anchor.x, halfWidth + npcWidth + 0.02f);
            }

            return anchor;
        }

        private static bool TutorialBubbleOverlapsTarget(Vector2 anchor, float halfWidth, float halfHeight, Vector2 targetMin, Vector2 targetMax)
        {
            var clamped = ClampTutorialBubbleAnchor(anchor, halfWidth, halfHeight);
            const float safety = 0.012f;
            var bubbleMin = new Vector2(clamped.x - halfWidth - safety, clamped.y - halfHeight - safety);
            var bubbleMax = new Vector2(clamped.x + halfWidth + safety, clamped.y + halfHeight + safety);
            var expandedTargetMin = new Vector2(targetMin.x - safety, targetMin.y - safety);
            var expandedTargetMax = new Vector2(targetMax.x + safety, targetMax.y + safety);
            return bubbleMin.x < expandedTargetMax.x
                && bubbleMax.x > expandedTargetMin.x
                && bubbleMin.y < expandedTargetMax.y
                && bubbleMax.y > expandedTargetMin.y;
        }

        private static bool TutorialBubbleOverlapsBlockedArea(
            Vector2 anchor,
            float halfWidth,
            float halfHeight,
            Vector2 targetMin,
            Vector2 targetMax,
            bool hasExtraAvoidance,
            Vector2 extraAvoidMin,
            Vector2 extraAvoidMax)
        {
            return TutorialBubbleOverlapsTarget(anchor, halfWidth, halfHeight, targetMin, targetMax)
                || (hasExtraAvoidance
                    && TutorialBubbleOverlapsTarget(anchor, halfWidth, halfHeight, extraAvoidMin, extraAvoidMax));
        }

        private static Vector2 ClampTutorialBubbleAnchor(Vector2 anchor, float halfWidth, float halfHeight)
        {
            return new Vector2(
                Mathf.Clamp(anchor.x, halfWidth + 0.02f, 1f - halfWidth - 0.02f),
                Mathf.Clamp(anchor.y, halfHeight + 0.02f, 1f - halfHeight - 0.02f));
        }

        private static float TutorialBubbleAnchorWidth(Vector2 bubbleSize)
        {
            return Math.Max(0.01f, bubbleSize.x / TutorialReferenceScreenWidth);
        }

        private static float TutorialBubbleAnchorHeight(Vector2 bubbleSize)
        {
            return Math.Max(0.01f, bubbleSize.y / TutorialReferenceScreenHeight);
        }

        private static float EstimateTutorialBubbleHeight(string text)
        {
            var content = string.IsNullOrWhiteSpace(text) ? string.Empty : text;
            var explicitLines = content.Split('\n');
            var lineCount = 0;
            for (var i = 0; i < explicitLines.Length; i++)
            {
                lineCount += string.IsNullOrEmpty(explicitLines[i]) ? 1 : 1;
            }

            lineCount = Math.Max(2, lineCount);
            var lineSpacingPadding = Math.Max(0, lineCount - 1) * TutorialBubbleTextLineHeight * (TutorialTipTextLineSpacing - 1f);
            return Math.Max(TutorialBubbleMinHeight, TutorialBubbleTopPadding + TutorialBubbleBottomPadding + lineCount * TutorialBubbleTextLineHeight + lineSpacingPadding);
        }

        private static string WrapTutorialText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            const float maxLineUnits = 18.5f;
            var normalized = text
                .Replace("第 1 小关", "第1小关")
                .Replace("第 2 层", "第2层")
                .Replace("第 1 个", "第1个")
                .Replace(" 级", "级");
            var sourceLines = normalized.Split('\n');
            var builder = new StringBuilder();
            for (var i = 0; i < sourceLines.Length; i++)
            {
                AppendWrappedTutorialLine(builder, sourceLines[i], maxLineUnits);
                if (i < sourceLines.Length - 1)
                {
                    builder.Append('\n');
                }
            }

            return builder.ToString();
        }

        private static string HighlightTutorialText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var highlighted = text;
            var terms = new[]
            {
                "升级",
                "突破",
                "下一层",
                "一键装备",
                "穿齐",
                "装备",
                "返回主界面",
                "角色",
                "技能",
                "战斗统计",
                "2倍速",
                "3级",
                "5级",
                "首领",
                "金币",
                "钻石"
            };

            for (var i = 0; i < terms.Length; i++)
            {
                highlighted = highlighted.Replace(terms[i], "<color=#FFD85A>" + terms[i] + "</color>");
            }

            return highlighted;
        }

        private static void AppendWrappedTutorialLine(StringBuilder builder, string line, float maxLineUnits)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            var lineUnits = 0f;
            for (var i = 0; i < line.Length; i++)
            {
                var current = line[i];
                var nextUnits = TutorialTextCharUnits(current);
                if (lineUnits > 0f && lineUnits + nextUnits > maxLineUnits)
                {
                    builder.Append('\n');
                    lineUnits = 0f;
                }

                builder.Append(current);
                lineUnits += nextUnits;
            }
        }

        private static float TutorialTextCharUnits(char value)
        {
            if (value <= 0x007f)
            {
                return char.IsWhiteSpace(value) ? 0.5f : 0.6f;
            }

            return 1f;
        }

        private static Vector2 TutorialHandAnchorMin(int step)
        {
            switch (step)
            {
                case 1:
                case 2:
                    return new Vector2(0.43f, 0.37f);
                case 3:
                    return new Vector2(0.05f, 0.01f);
                case 4:
                    return new Vector2(0.58f, 0.40f);
                default:
                    return new Vector2(0.57f, 0.62f);
            }
        }

        private static Vector2 TutorialHandAnchorMax(int step)
        {
            switch (step)
            {
                case 1:
                case 2:
                    return new Vector2(0.57f, 0.47f);
                case 3:
                    return new Vector2(0.19f, 0.11f);
                case 4:
                    return new Vector2(0.72f, 0.50f);
                default:
                    return new Vector2(0.71f, 0.72f);
            }
        }

    }
}


