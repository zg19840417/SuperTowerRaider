using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SuperTower.Runtime;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using UnityEngine;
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
                return;
            }

            if (ShouldWaitForTutorialGate(step))
            {
                return;
            }

            runtime.State.TutorialStep = step;
            if (IsTutorialStepTemporarilyHidden(step))
            {
                return;
            }

            var action = GetTutorialAction(step);
            var displayText = WrapTutorialText(Tr(action.TextId));
            var tapAnchorMin = TutorialTapAnchorMin(action);
            var tapAnchorMax = TutorialTapAnchorMax(action);
            ResolveTutorialDynamicTapAnchors(step, ref tapAnchorMin, ref tapAnchorMax);
            var overlay = CreatePanel(tutorialLayer, "TutorialOverlay", new Color(0f, 0f, 0f, 0.30f));
            Stretch(overlay);
            var button = overlay.gameObject.AddComponent<Button>();
            button.targetGraphic = overlay.GetComponent<Image>();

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

            var panelHost = CreateContainer(overlay, "TutorialTipHost");
            panelHost.anchorMin = TutorialPanelAnchor(step);
            panelHost.anchorMax = TutorialPanelAnchor(step);
            panelHost.pivot = new Vector2(0.5f, 0.5f);
            panelHost.sizeDelta = new Vector2(TutorialBubbleWidth, EstimateTutorialBubbleHeight(displayText));
            panelHost.anchoredPosition = Vector2.zero;
            StartTutorialBubbleFloat(panelHost);

            var panel = CreatePanel(panelHost, "TutorialTipPanel", new Color(0f, 0f, 0f, 0.70f));
            Stretch(panel);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = GetBattleCardShapeSprite();
            panelImage.type = Image.Type.Sliced;
            BuildTutorialBubbleFrame(panel);
            BuildTutorialSpeechTail(panel);

            BuildTutorialNpcPortrait(overlay, step);
            target.SetAsLastSibling();
            handHost.SetAsLastSibling();

            var text = AddText(panel, displayText, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(TutorialBubbleHorizontalPadding, TutorialBubbleVerticalPadding);
            text.rectTransform.offsetMax = new Vector2(-TutorialBubbleHorizontalPadding, -TutorialBubbleVerticalPadding);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = TutorialTipTextLineSpacing;
            text.resizeTextForBestFit = false;
            text.raycastTarget = false;
            AddTextOutline(text);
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
                case TutorialActionKind.OpenRolePanel:
                case TutorialActionKind.AdvanceNextStage:
                case TutorialActionKind.OpenBattleStats:
                case TutorialActionKind.UseBattleSpeed:
                    return MainPanel.Tower;
                case TutorialActionKind.SelectCharacter:
                case TutorialActionKind.UpgradeCharacter:
                case TutorialActionKind.EquipInscription:
                case TutorialActionKind.OpenInscriptionSlotPicker:
                case TutorialActionKind.SelectInscriptionCandidate:
                case TutorialActionKind.ConfirmInscriptionEquip:
                case TutorialActionKind.MoveCharacterToFrontMiddle:
                case TutorialActionKind.ReturnTower:
                    return MainPanel.Role;
                default:
                    return null;
            }
        }

        private void RestoreTutorialStepSelection(int step)
        {
            switch (GetTutorialAction(step).Kind)
            {
                case TutorialActionKind.SelectCharacter:
                case TutorialActionKind.UpgradeCharacter:
                case TutorialActionKind.EquipInscription:
                case TutorialActionKind.OpenInscriptionSlotPicker:
                case TutorialActionKind.SelectInscriptionCandidate:
                case TutorialActionKind.ConfirmInscriptionEquip:
                case TutorialActionKind.MoveCharacterToFrontMiddle:
                    SelectTutorialCharacter(TutorialCharacterModelId(step), false);
                    break;
            }
        }

        private void BuildUnlockAllButtonOverlay()
        {
            if (unlockAllButtonRoot == null)
            {
                return;
            }

            ClearChildren(unlockAllButtonRoot);
            if (runtime == null || runtime.State == null || runtime.State.TutorialFullyUnlocked || loginScreenVisible)
            {
                return;
            }

            unlockAllButtonRoot.SetAsLastSibling();
            var button = CreateCompactTextButton(unlockAllButtonRoot, "全解锁", TopStatusUnlockButtonWidth, 58f, AccentColor, UnlockAllTutorialFeatures);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-84f, -18f);
            rect.sizeDelta = new Vector2(TopStatusUnlockButtonWidth, 58f);
        }

        private bool IsTutorialFullyUnlocked()
        {
            return runtime != null && runtime.State != null && runtime.State.TutorialFullyUnlocked;
        }

        private void UnlockAllTutorialFeatures()
        {
            if (runtime == null || runtime.State == null || runtime.State.TutorialFullyUnlocked)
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

            var panelImage = panel.GetComponent<Image>();
            var bubbleSprite = GetTutorialBubbleFrameSprite();
            if (panelImage != null && bubbleSprite != null)
            {
                panelImage.sprite = bubbleSprite;
                panelImage.type = Image.Type.Sliced;
                panelImage.color = Color.white;
                return;
            }

            var border = CreatePanel(panel, "TutorialTipBorder", new Color(0.86f, 0.62f, 0.22f, 0.95f));
            Stretch(border);
            var borderImage = border.GetComponent<Image>();
            borderImage.sprite = GetBattleCardBorderSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.raycastTarget = false;

            var warmEdge = CreatePanel(panel, "TutorialTipWarmInnerEdge", new Color(1f, 0.80f, 0.36f, 0.10f));
            Stretch(warmEdge);
            SetOffset(warmEdge, 4f, 4f, -4f, -4f);
            var warmImage = warmEdge.GetComponent<Image>();
            warmImage.sprite = GetBattleCardInnerBorderSprite();
            warmImage.type = Image.Type.Sliced;
            warmImage.raycastTarget = false;
        }

        private void BuildTutorialSpeechTail(RectTransform panel)
        {
            if (panel == null)
            {
                return;
            }

            var border = CreatePanel(panel, "TutorialTipTail", new Color(0.86f, 0.62f, 0.22f, 0.95f));
            border.anchorMin = new Vector2(0f, 0.5f);
            border.anchorMax = new Vector2(0f, 0.5f);
            border.pivot = new Vector2(0.5f, 0.5f);
            border.sizeDelta = new Vector2(32f, 32f);
            border.anchoredPosition = new Vector2(-3f, 0f);
            border.localRotation = Quaternion.Euler(0f, 0f, 45f);
            border.SetAsFirstSibling();

            var fill = CreatePanel(panel, "TutorialTipTailFill", new Color(0f, 0f, 0f, 0.70f));
            fill.anchorMin = new Vector2(0f, 0.5f);
            fill.anchorMax = new Vector2(0f, 0.5f);
            fill.pivot = new Vector2(0.5f, 0.5f);
            fill.sizeDelta = new Vector2(26f, 26f);
            fill.anchoredPosition = new Vector2(-2f, 0f);
            fill.localRotation = Quaternion.Euler(0f, 0f, 45f);
            fill.SetSiblingIndex(1);

            var image = border.GetComponent<Image>();
            image.raycastTarget = false;
            image = fill.GetComponent<Image>();
            image.raycastTarget = false;
        }

        private void BuildTutorialNpcPortrait(RectTransform overlay, int step)
        {
            if (overlay == null)
            {
                return;
            }

            var frame = CreateContainer(overlay, "TutorialNpcPortrait");
            frame.anchorMin = TutorialNpcAnchor(step);
            frame.anchorMax = TutorialNpcAnchor(step);
            frame.pivot = new Vector2(0f, 0.5f);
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

            if (current == 1 && (state.CurrentStage > 1 || state.StageProgress > 0))
            {
                return 2;
            }

            if (current == 2 && IsFirstStageBossCleared())
            {
                return 3;
            }

            if (current == 6 && IsTutorialCharacterAtLeastLevel("char_sw_wind_vagabond", 3))
            {
                return 7;
            }

            if (current == 8 && state.CurrentStage > 1)
            {
                return 9;
            }

            if (current == 13 && state.CurrentStage > 2)
            {
                return 14;
            }

            if (current == 17 && IsTutorialCharacterEquippedWithInscriptionType("char_sw_wind_vagabond", "Defense"))
            {
                return 18;
            }

            if (current == 19 && state.CurrentStage > 3)
            {
                return 20;
            }

            if (current == 25 && state.CurrentStage > 4)
            {
                return 26;
            }

            if (current == 29 && state.CurrentStage > 5)
            {
                return 30;
            }

            if (current == 35 && state.CurrentStage > 6)
            {
                return 36;
            }

            if (current == 37 && state.CurrentStage > 7)
            {
                return 38;
            }

            if (current == 43 && state.CurrentStage > 8)
            {
                return 44;
            }

            if (current == 45 && state.CurrentStage > 9)
            {
                return 46;
            }

            if (current == 50 && state.CurrentStage > 10)
            {
                return 51;
            }

            return current;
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
                case TutorialActionKind.OpenRolePanel:
                    activePanel = MainPanel.Role;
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
                case TutorialActionKind.UpgradeCharacter:
                    activePanel = MainPanel.Role;
                    var upgradeModelId = TutorialCharacterModelId(step);
                    SelectTutorialCharacter(upgradeModelId);
                    TrainTutorialCharacterOnceTowardLevel(upgradeModelId, TutorialTargetLevel(step));
                    if (IsTutorialCharacterAtLeastLevel(upgradeModelId, TutorialTargetLevel(step)))
                    {
                        runtime.State.TutorialStep = step + 1;
                    }
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.EquipInscription:
                    activePanel = MainPanel.Role;
                    EquipTutorialInscriptionToCharacter(TutorialCharacterModelId(step), TutorialInscriptionType(step));
                    if (IsTutorialCharacterEquippedWithInscriptionType(TutorialCharacterModelId(step), TutorialInscriptionType(step)))
                    {
                        runtime.State.TutorialStep = step + 1;
                    }
                    SaveGameSilently();
                    RequestRefreshAll();
                    return;
                case TutorialActionKind.OpenInscriptionSlotPicker:
                    activePanel = MainPanel.Role;
                    OpenTutorialInscriptionSlotPicker(step);
                    return;
                case TutorialActionKind.SelectInscriptionCandidate:
                    activePanel = MainPanel.Role;
                    SelectTutorialInscriptionCandidate(step);
                    return;
                case TutorialActionKind.ConfirmInscriptionEquip:
                    activePanel = MainPanel.Role;
                    ConfirmTutorialInscriptionEquip(step);
                    return;
                case TutorialActionKind.MoveCharacterToFrontMiddle:
                    activePanel = MainPanel.Role;
                    MoveTutorialCharacterToFrontMiddle(TutorialCharacterModelId(step));
                    if (IsTutorialCharacterAtPosition(TutorialCharacterModelId(step), RuntimeGameRules.RowFront, 2))
                    {
                        runtime.State.TutorialStep = step + 1;
                    }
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
                case TutorialActionKind.OpenBattleStats:
                    activePanel = MainPanel.Tower;
                    battleStatsPanelVisible = true;
                    SaveBattleStatsTagPreference(true);
                    HideBattleCharacterDetailPanel();
                    runtime.State.TutorialStep = step + 1;
                    SaveGameSilently();
                    RequestRefreshAll();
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

        private void UpgradeTutorialCharacterToLevel(string modelId, int targetLevel)
        {
            var character = FindPlayerCharacterByModel(modelId);
            if (character == null)
            {
                AddLog("未找到引导角色", false);
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            var guard = 0;
            while (character.Level < targetLevel && guard < 20)
            {
                var result = runtime.TrainCharacter(character.InstanceId);
                if (!result.Success)
                {
                    AddLog("升级失败：" + result.Reason, false);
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
            if (character.Level >= targetLevel)
            {
                return;
            }

            var result = runtime.TrainCharacter(character.InstanceId);
            if (result.Success)
            {
                MarkRoleLevelFeedback(character.InstanceId, result.NewLevel);
            }

            AddLog(result.Success ? FullCharacterName(character) + " 升级 Lv." + result.NewLevel : "升级失败：" + result.Reason, false);
        }

        private bool IsTutorialCharacterAtLeastLevel(string modelId, int level)
        {
            var character = FindPlayerCharacterByModel(modelId);
            return character != null && character.Level >= level;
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
            AddLog(result.Success ? FullCharacterName(character) + " 已移动到中路前排" : "调整阵型失败：" + result.Reason, false);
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
            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);

            var slot = FindTutorialInscriptionSlot(character, inscriptionType);
            var inscription = FindTutorialBagInscription(inscriptionType);
            if (slot == null || inscription == null)
            {
                AddLog("引导印记穿戴条件不足", false);
                return;
            }

            var result = runtime.UseInscriptionInSlot(inscription.InstanceId, character.InstanceId, slot.SlotIndex);
            AddLog(result.Success ? FullCharacterName(character) + " 已穿戴" + FormatInscriptionType(inscriptionType) + "型印记" : "印记穿戴失败：" + result.Reason, false);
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

        private void OpenTutorialInscriptionSlotPicker(int step)
        {
            var character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            if (character == null)
            {
                RequestRefreshAll();
                return;
            }

            selectedRoleCharacterId = character.InstanceId;
            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);
            var slot = FindTutorialInscriptionSlot(character, TutorialInscriptionType(step));
            if (slot == null)
            {
                RequestRefreshAll();
                return;
            }

            SaveGameSilently();
            ShowInscriptionSlotPicker(character, slot.SlotIndex, false);
        }

        private void SelectTutorialInscriptionCandidate(int step)
        {
            var character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var inscription = FindTutorialBagInscription(TutorialInscriptionType(step));
            var slot = FindTutorialInscriptionSlot(character, TutorialInscriptionType(step));
            if (character == null || inscription == null || slot == null)
            {
                RequestRefreshAll();
                return;
            }

            SaveGameSilently();
            ShowBagInscriptionDetailForSlot(character, slot.SlotIndex, inscription, false);
        }

        private void ConfirmTutorialInscriptionEquip(int step)
        {
            var character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var inscription = FindTutorialBagInscription(TutorialInscriptionType(step));
            var slot = FindTutorialInscriptionSlot(character, TutorialInscriptionType(step));
            if (character == null || inscription == null || slot == null)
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
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_004",
                        false,
                        true);
                case 5:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_005",
                        false,
                        true);
                case 6:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_006",
                        false,
                        true);
                case 7:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_007",
                        false,
                        true);
                case 8:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_008",
                        false,
                        true);
                case 9:
                    return new TutorialAction(
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_009",
                        false,
                        true);
                case 10:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_010",
                        false,
                        true);
                case 11:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_011",
                        false,
                        true);
                case 12:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_012",
                        false,
                        true);
                case 13:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_013",
                        false,
                        true);
                case 14:
                    return new TutorialAction(
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_014",
                        false,
                        true);
                case 15:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_015",
                        false,
                        true);
                case 16:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_016",
                        false,
                        true);
                case 17:
                    return GetWindVagabondInscriptionTutorialAction();
                case 18:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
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
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_020",
                        false,
                        true);
                case 21:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_021",
                        false,
                        true);
                case 22:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_022",
                        false,
                        true);
                case 23:
                    return new TutorialAction(
                        TutorialActionKind.EquipInscription,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_023",
                        false,
                        false);
                case 24:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_024",
                        false,
                        true);
                case 25:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_025",
                        false,
                        true);
                case 26:
                    return new TutorialAction(
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_026",
                        false,
                        true);
                case 27:
                    return new TutorialAction(
                        TutorialActionKind.MoveCharacterToFrontMiddle,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_027",
                        false,
                        false);
                case 28:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_028",
                        false,
                        true);
                case 29:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_029",
                        false,
                        true);
                case 30:
                    return new TutorialAction(
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_030",
                        false,
                        true);
                case 31:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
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
                        TutorialActionKind.EquipInscription,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_033",
                        false,
                        false);
                case 34:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_034",
                        false,
                        true);
                case 35:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_035",
                        false,
                        true);
                case 36:
                    return new TutorialAction(
                        TutorialActionKind.OpenBattleStats,
                        TutorialBattleStatsAnchorMin,
                        TutorialBattleStatsAnchorMax,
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
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_038",
                        false,
                        true);
                case 39:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_039",
                        false,
                        true);
                case 40:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_040",
                        false,
                        true);
                case 41:
                    return new TutorialAction(
                        TutorialActionKind.EquipInscription,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_041",
                        false,
                        false);
                case 42:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_042",
                        false,
                        true);
                case 43:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_043",
                        false,
                        true);
                case 44:
                    return new TutorialAction(
                        TutorialActionKind.UseBattleSpeed,
                        TutorialBattleSpeedAnchorMin,
                        TutorialBattleSpeedAnchorMax,
                        "TXT_TUTORIAL_STEP_044",
                        false,
                        true);
                case 45:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_045",
                        false,
                        true);
                case 46:
                    return new TutorialAction(
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_046",
                        false,
                        true);
                case 47:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_047",
                        false,
                        true);
                case 48:
                    return new TutorialAction(
                        TutorialActionKind.UpgradeCharacter,
                        TutorialRoleUpgradeButtonAnchorMin,
                        TutorialRoleUpgradeButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_048",
                        false,
                        true);
                case 49:
                    return new TutorialAction(
                        TutorialActionKind.ReturnTower,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_049",
                        false,
                        true);
                case 50:
                    return new TutorialAction(
                        TutorialActionKind.AdvanceNextStage,
                        TutorialNextStageButtonAnchorMin,
                        TutorialNextStageButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_050",
                        false,
                        true);
                case 51:
                    return new TutorialAction(
                        TutorialActionKind.OpenRolePanel,
                        TutorialRoleNavAnchorMin,
                        TutorialRoleNavAnchorMax,
                        "TXT_TUTORIAL_STEP_051",
                        false,
                        true);
                case 52:
                    return new TutorialAction(
                        TutorialActionKind.SelectCharacter,
                        TutorialWindVagabondCardAnchorMin,
                        TutorialWindVagabondCardAnchorMax,
                        "TXT_TUTORIAL_STEP_052",
                        false,
                        true);
                case 53:
                    return new TutorialAction(
                        TutorialActionKind.EquipInscription,
                        TutorialFreeTapAnchorMin,
                        TutorialFreeTapAnchorMax,
                        "TXT_TUTORIAL_STEP_053",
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

        private TutorialAction GetWindVagabondInscriptionTutorialAction()
        {
            var kind = ResolveWindVagabondInscriptionTutorialActionKind();
            switch (kind)
            {
                case TutorialActionKind.SelectInscriptionCandidate:
                    return new TutorialAction(
                        TutorialActionKind.SelectInscriptionCandidate,
                        TutorialInscriptionCandidateAnchorMin,
                        TutorialInscriptionCandidateAnchorMax,
                        "TXT_TUTORIAL_STEP_017_SELECT",
                        false,
                        true);
                case TutorialActionKind.ConfirmInscriptionEquip:
                    return new TutorialAction(
                        TutorialActionKind.ConfirmInscriptionEquip,
                        TutorialInscriptionEquipButtonAnchorMin,
                        TutorialInscriptionEquipButtonAnchorMax,
                        "TXT_TUTORIAL_STEP_017_CONFIRM",
                        false,
                        true);
                default:
                    return new TutorialAction(
                        TutorialActionKind.OpenInscriptionSlotPicker,
                        TutorialInscriptionSlotAnchorMin,
                        TutorialInscriptionSlotAnchorMax,
                        "TXT_TUTORIAL_STEP_017",
                        false,
                        true);
            }
        }

        private TutorialActionKind ResolveWindVagabondInscriptionTutorialActionKind()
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

        private static string TutorialCharacterModelId(int step)
        {
            switch (step)
            {
                case 5:
                case 6:
                case 15:
                case 16:
                case 17:
                    return "char_sw_wind_vagabond";
                case 10:
                case 11:
                case 21:
                case 22:
                case 23:
                    return "char_sw_wind_pixie";
                case 27:
                case 39:
                case 40:
                case 41:
                    return "char_sw_fire_warbear";
                case 31:
                case 32:
                case 33:
                    return "char_sw_fire_hellhound";
                case 47:
                case 48:
                case 52:
                case 53:
                    return "char_sw_wind_imp";
                default:
                    return string.Empty;
            }
        }

        private static int TutorialTargetLevel(int step)
        {
            switch (step)
            {
                case 6:
                case 11:
                    return 3;
                case 16:
                case 22:
                case 32:
                case 40:
                case 48:
                    return 5;
                default:
                    return 1;
            }
        }

        private static string TutorialInscriptionType(int step)
        {
            switch (step)
            {
                case 17:
                case 41:
                    return "Defense";
                case 23:
                    return "Support";
                case 33:
                case 53:
                    return "Attack";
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
                case 9:
                case 10:
                case 11:
                    return !IsStageBossCleared(2) || FindPlayerCharacterByModel("char_sw_wind_pixie") == null;
                case 13:
                    return !IsStageBossCleared(2) || !IsTutorialCharacterAtLeastLevel("char_sw_wind_pixie", 3);
                case 14:
                case 15:
                case 16:
                case 17:
                    return !IsStageBossCleared(3);
                case 19:
                    return !IsStageBossCleared(3) || !IsTutorialCharacterAtLeastLevel("char_sw_wind_vagabond", 5) || !IsTutorialCharacterEquippedWithInscriptionType("char_sw_wind_vagabond", "Defense");
                case 20:
                case 21:
                case 22:
                case 23:
                    return !IsStageBossCleared(4);
                case 25:
                    return !IsStageBossCleared(4) || !IsTutorialCharacterAtLeastLevel("char_sw_wind_pixie", 5) || !IsTutorialCharacterEquippedWithInscriptionType("char_sw_wind_pixie", "Support");
                case 26:
                case 27:
                    return !IsStageBossCleared(5) || FindPlayerCharacterByModel("char_sw_fire_warbear") == null;
                case 29:
                    return !IsStageBossCleared(5) || !IsTutorialCharacterAtPosition("char_sw_fire_warbear", RuntimeGameRules.RowFront, 2);
                case 30:
                case 31:
                case 32:
                case 33:
                    return !IsStageBossCleared(6);
                case 35:
                    return !IsStageBossCleared(6) || !IsTutorialCharacterAtLeastLevel("char_sw_fire_hellhound", 5) || !IsTutorialCharacterEquippedWithInscriptionType("char_sw_fire_hellhound", "Attack");
                case 36:
                    return !IsStageBossCleared(7);
                case 37:
                    return !IsStageBossCleared(7);
                case 38:
                case 39:
                case 40:
                case 41:
                    return !IsStageBossCleared(8);
                case 43:
                    return !IsStageBossCleared(8) || !IsTutorialCharacterAtLeastLevel("char_sw_fire_warbear", 5) || !IsTutorialCharacterEquippedWithInscriptionType("char_sw_fire_warbear", "Defense");
                case 44:
                    return !IsStageBossCleared(9);
                case 45:
                    return !IsStageBossCleared(9);
                case 46:
                case 47:
                case 48:
                    return !IsStageBossCleared(10) || FindPlayerCharacterByModel("char_sw_wind_imp") == null;
                case 50:
                    return !IsStageBossCleared(10) || !IsTutorialCharacterAtLeastLevel("char_sw_wind_imp", 5);
                case 51:
                case 52:
                case 53:
                    return !IsStageBossCleared(11);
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
                && runtime.State.CurrentStage == stage
                && runtime.State.TowerNextStageReady;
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
            if (actionKind == TutorialActionKind.AdvanceNextStage)
            {
                if (nextTowerStageButtonRect != null)
                {
                    TryResolveRectTransformAnchors(nextTowerStageButtonRect, ref anchorMin, ref anchorMax, 8f, 8f);
                    return;
                }

                TryResolveNamedRectAnchors("NextTowerStageButton", ref anchorMin, ref anchorMax, 8f, 8f);
                return;
            }

            if (actionKind == TutorialActionKind.OpenInscriptionSlotPicker)
            {
                TryResolveTutorialInscriptionSlotAnchors(step, ref anchorMin, ref anchorMax);
                return;
            }

            if (actionKind == TutorialActionKind.SelectInscriptionCandidate)
            {
                if (tutorialInscriptionCandidateRect != null)
                {
                    TryResolveRectTransformAnchors(tutorialInscriptionCandidateRect, ref anchorMin, ref anchorMax, 10f, 10f);
                }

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

            if (actionKind != TutorialActionKind.SelectCharacter)
            {
                return;
            }

            TryResolveRoleRosterCardAnchors(TutorialCharacterModelId(step), ref anchorMin, ref anchorMax);
        }

        private bool TryResolveTutorialInscriptionSlotAnchors(int step, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            var character = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var slot = FindTutorialInscriptionSlot(character, TutorialInscriptionType(step));
            if (character == null || slot == null)
            {
                return false;
            }

            var key = TutorialInscriptionSlotKey(character.InstanceId, slot.SlotIndex);
            return tutorialInscriptionSlotRectByKey.TryGetValue(key, out var rect)
                && TryResolveRectTransformAnchors(rect, ref anchorMin, ref anchorMax, 8f, 8f);
        }

        private static string TutorialInscriptionSlotKey(string characterInstanceId, int slotIndex)
        {
            return string.IsNullOrWhiteSpace(characterInstanceId)
                ? string.Empty
                : characterInstanceId + ":" + slotIndex;
        }

        private bool TryResolveNamedRectAnchors(string rectName, ref Vector2 anchorMin, ref Vector2 anchorMax, float horizontalPaddingPixels, float verticalPaddingPixels)
        {
            if (string.IsNullOrWhiteSpace(rectName) || contentRoot == null)
            {
                return false;
            }

            var rect = FindChildRect(contentRoot, rectName);
            if (rect == null)
            {
                return false;
            }

            return TryResolveRectTransformAnchors(rect, ref anchorMin, ref anchorMax, horizontalPaddingPixels, verticalPaddingPixels);
        }

        private bool TryResolveRoleRosterCardAnchors(string modelId, ref Vector2 anchorMin, ref Vector2 anchorMax)
        {
            if (string.IsNullOrWhiteSpace(modelId)
                || tutorialLayer == null
                || !roleRosterCardByModelId.TryGetValue(modelId, out var card)
                || card == null)
            {
                return false;
            }

            return TryResolveRectTransformAnchors(card, ref anchorMin, ref anchorMax, 10f, 10f);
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
            return Math.Max(TutorialBubbleMinHeight, TutorialBubbleVerticalPadding * 2f + lineCount * TutorialBubbleTextLineHeight + lineSpacingPadding);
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

        private static Vector2 TutorialNpcAnchor(int step)
        {
            switch (step)
            {
                case 1:
                case 2:
                case 3:
                    return new Vector2(0.02f, 0.235f);
                case 4:
                    return new Vector2(0.02f, 0.155f);
                default:
                    return new Vector2(0.02f, 0.65f);
            }
        }

    }
}


