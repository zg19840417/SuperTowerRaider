using System;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Recruit;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildRecruitPanel(RectTransform parent)
        {
            var wishName = GetRecruitWishCharacterName();
            BuildRecruitSummonStage(parent, wishName);
            BuildRecruitActionsPanel(parent);
        }

        private void BuildRecruitSummonStage(RectTransform parent, string wishName)
        {
            var panelColor = new Color(0.114f, 0.102f, 0.090f, 1f);
            var panel = CreatePanel(parent, "RecruitSummonStage", panelColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            SetRecruitGraphicRaycastTarget(panel, false);
            ApplyBattleCardShape(panel, panelColor);
            BuildRecruitStageBackdrop(panel);
            BuildRecruitStageHeader(panel);
            BuildRecruitWishDock(panel, wishName);
            BuildRecruitPortal(panel);
        }

        private void BuildRecruitStageBackdrop(RectTransform parent)
        {
            var sky = CreatePanel(parent, "RecruitHallSky", new Color(0.082f, 0.071f, 0.060f, 1f));
            Stretch(sky);
            SetRecruitGraphicRaycastTarget(sky, false);

            for (var i = 0; i < 4; i++)
            {
                var x = 0.16f + i * 0.21f;
                var pillar = CreatePanel(parent, "RecruitWindow" + i, new Color(0.245f, 0.204f, 0.168f, 0.18f));
                SetRecruitGraphicRaycastTarget(pillar, false);
                pillar.anchorMin = new Vector2(x, 0.34f);
                pillar.anchorMax = new Vector2(x + 0.045f, 0.90f);
                pillar.offsetMin = Vector2.zero;
                pillar.offsetMax = Vector2.zero;
                var light = CreatePanel(pillar, "WindowLight", new Color(0.835f, 0.604f, 0.208f, 0.055f));
                Stretch(light);
                SetOffset(light, 7f, 10f, -7f, -10f);
                SetRecruitGraphicRaycastTarget(light, false);
            }

            BuildCharacterRosterSoftEllipse(parent, "RecruitUpperAura", new Vector2(0.5f, 0.63f), new Vector2(760f, 360f), new Color(0.720f, 0.338f, 0.245f, 0.08f));
            BuildCharacterRosterSoftEllipse(parent, "RecruitFloorAura", new Vector2(0.5f, 0.22f), new Vector2(780f, 210f), new Color(0.835f, 0.604f, 0.208f, 0.14f));
            BuildCharacterRosterSoftEllipse(parent, "RecruitPortalGlow", new Vector2(0.5f, 0.42f), new Vector2(420f, 360f), new Color(0.835f, 0.604f, 0.208f, 0.18f));
            BuildRecruitStageRule(parent, "RecruitStageTopRule", 0.78f, 0.34f);
            BuildRecruitStageRule(parent, "RecruitStageBottomRule", 0.12f, 0.20f);
        }

        private void BuildRecruitStageRule(RectTransform parent, string name, float y, float alpha)
        {
            var rule = CreatePanel(parent, name, new Color(0.545f, 0.398f, 0.212f, alpha));
            SetRecruitGraphicRaycastTarget(rule, false);
            rule.anchorMin = new Vector2(0.10f, y);
            rule.anchorMax = new Vector2(0.90f, y);
            rule.pivot = new Vector2(0.5f, 0.5f);
            rule.offsetMin = new Vector2(0f, -1f);
            rule.offsetMax = new Vector2(0f, 1f);
        }

        private void BuildRecruitStageHeader(RectTransform parent)
        {
            var header = CreatePanel(parent, "RecruitStageHeader", new Color(0.025f, 0.020f, 0.014f, 0.68f));
            SetRecruitGraphicRaycastTarget(header, false);
            header.anchorMin = new Vector2(0f, 0.82f);
            header.anchorMax = new Vector2(1f, 1f);
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;

            var title = AddText(header, "常规召唤", 40, FontStyle.Bold, new Color(1f, 0.89f, 0.56f, 1f), TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.2f, 0.36f);
            title.rectTransform.anchorMax = new Vector2(0.8f, 0.86f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var help = CreateCompactTextButton(header, "!", 54f, 54f, new Color(0.190f, 0.158f, 0.130f, 0.96f), ShowRecruitHelpModal);
            var helpRect = help.GetComponent<RectTransform>();
            helpRect.anchorMin = new Vector2(0.90f, 0.48f);
            helpRect.anchorMax = new Vector2(0.90f, 0.48f);
            helpRect.pivot = new Vector2(0.5f, 0.5f);
            helpRect.anchoredPosition = Vector2.zero;
        }

        private void BuildRecruitWishDock(RectTransform parent, string wishName)
        {
            var current = Mathf.Clamp(runtime.State.RecruitWishProgress, 0, runtime.Recruit.WishTargetDraws);
            var target = Math.Max(1, runtime.Recruit.WishTargetDraws);
            var canClaim = current >= target && !string.IsNullOrWhiteSpace(wishName);
            var wishModelId = runtime.State.RecruitWishCharacterModelId;
            CharacterModelRecord wishModel = null;
            var hasWishModel = !string.IsNullOrWhiteSpace(wishModelId)
                && runtime.Store.CharacterModelById.TryGetValue(wishModelId, out wishModel);
            var codexCardSpec = GetCharacterCardSpec(CharacterCardProfile.Codex);
            const float dockPadding = 8f;
            const float dockTitleHeight = 28f;
            const float dockProgressHeight = 24f;
            const float dockGap = 4f;

            var dockColor = new Color(0.145f, 0.125f, 0.106f, 0.92f);
            var dock = CreatePanel(parent, "RecruitWishDock", dockColor);
            SetRecruitGraphicRaycastTarget(dock, false);
            dock.anchorMin = new Vector2(0.86f, 0.64f);
            dock.anchorMax = new Vector2(0.86f, 0.64f);
            dock.pivot = new Vector2(0.5f, 0.5f);
            dock.sizeDelta = new Vector2(
                codexCardSpec.Width + dockPadding * 2f,
                codexCardSpec.Height + dockTitleHeight + dockProgressHeight + dockGap * 2f + dockPadding * 2f);
            dock.anchoredPosition = Vector2.zero;
            ApplyBattleCardShape(dock, dockColor);
            BuildRecruitWishDockAccent(dock);

            var title = AddText(dock, "心愿单", 20, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.sizeDelta = new Vector2(0f, dockTitleHeight);
            title.rectTransform.anchoredPosition = new Vector2(0f, -dockPadding);
            AddTextOutline(title);

            if (hasWishModel)
            {
                BuildRecruitWishDockCard(dock, wishModel, codexCardSpec, dockTitleHeight, dockProgressHeight, dockGap);
            }
            else
            {
                var plus = AddText(dock, "+", 54, FontStyle.Bold, new Color(0.835f, 0.604f, 0.208f, 1f), TextAnchor.MiddleCenter);
                plus.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                plus.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                plus.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                plus.rectTransform.sizeDelta = new Vector2(codexCardSpec.Width, codexCardSpec.Height);
                plus.rectTransform.anchoredPosition = new Vector2(0f, (dockProgressHeight - dockTitleHeight) * 0.5f);
                AddTextOutline(plus);
            }

            var progressTrackColor = new Color(0.025f, 0.020f, 0.014f, 0.76f);
            var bar = CreatePanel(dock, "RecruitWishProgressBar", progressTrackColor);
            SetRecruitGraphicRaycastTarget(bar, false);
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(codexCardSpec.Width, dockProgressHeight);
            bar.anchoredPosition = new Vector2(0f, dockPadding);
            ApplyBattleCardShape(bar, progressTrackColor);
            var fill = CreatePanel(bar, "Fill", new Color(0.560f, 0.247f, 0.184f, 0.96f));
            SetRecruitGraphicRaycastTarget(fill, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(current / (float)target), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var progressLabel = AddText(bar, current + "/" + target, 16, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(progressLabel.rectTransform);
            progressLabel.resizeTextForBestFit = true;
            progressLabel.resizeTextMinSize = 10;
            progressLabel.resizeTextMaxSize = 16;
            AddTextOutline(progressLabel);

            if (canClaim)
            {
                var claim = CreateCompactTextButton(parent, "领取心愿", 140f, 46f, AccentColor, ClaimRecruitWishReward);
                var claimRect = claim.GetComponent<RectTransform>();
                claimRect.anchorMin = new Vector2(0.87f, 0.50f);
                claimRect.anchorMax = new Vector2(0.87f, 0.50f);
                claimRect.pivot = new Vector2(0.5f, 0.5f);
                claimRect.anchoredPosition = Vector2.zero;
            }

            var clickArea = CreatePanel(dock, "RecruitWishDockClickArea", TransparentColor);
            Stretch(clickArea);
            AddCardButton(clickArea, ShowRecruitWishModal);
        }

        private void BuildRecruitWishDockAccent(RectTransform dock)
        {
            var left = CreatePanel(dock, "RecruitWishDockRustLeft", new Color(0.560f, 0.247f, 0.184f, 0.82f));
            SetRecruitGraphicRaycastTarget(left, false);
            left.anchorMin = new Vector2(0f, 0.08f);
            left.anchorMax = new Vector2(0f, 0.92f);
            left.pivot = new Vector2(0f, 0.5f);
            left.offsetMin = new Vector2(0f, 0f);
            left.offsetMax = new Vector2(3f, 0f);

            var top = CreatePanel(dock, "RecruitWishDockTopLight", new Color(0.835f, 0.604f, 0.208f, 0.22f));
            SetRecruitGraphicRaycastTarget(top, false);
            top.anchorMin = new Vector2(0.10f, 1f);
            top.anchorMax = new Vector2(0.90f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(0f, -3f);
            top.offsetMax = new Vector2(0f, 0f);
        }

        private void BuildRecruitWishDockCard(
            RectTransform parent,
            CharacterModelRecord model,
            CharacterCardSpec spec,
            float titleHeight,
            float progressHeight,
            float gap)
        {
            var unit = CreateCodexDisplayUnit(model);
            if (unit == null)
            {
                return;
            }

            var cardHost = CreateContainer(parent, "RecruitWishSelectedCardHost");
            cardHost.anchorMin = new Vector2(0.5f, 0.5f);
            cardHost.anchorMax = new Vector2(0.5f, 0.5f);
            cardHost.pivot = new Vector2(0.5f, 0.5f);
            cardHost.sizeDelta = new Vector2(spec.Width, spec.Height);
            cardHost.anchoredPosition = new Vector2(0f, (progressHeight - titleHeight) * 0.5f);
            var card = BuildCharacterDisplayCard(cardHost, unit, null, false, CharacterCardProfile.Codex);
            Stretch(card);
        }

        private void BuildRecruitPortal(RectTransform parent)
        {
            var bookColor = new Color(0.245f, 0.204f, 0.168f, 0.98f);
            var book = CreatePanel(parent, "RecruitFloatingBook", bookColor);
            SetRecruitGraphicRaycastTarget(book, false);
            book.anchorMin = new Vector2(0.29f, 0.53f);
            book.anchorMax = new Vector2(0.71f, 0.70f);
            book.offsetMin = Vector2.zero;
            book.offsetMax = Vector2.zero;
            ApplyBattleCardShape(book, bookColor);
            BuildRecruitPlateTrim(book, "RecruitBookTopTrim", 0.86f, 0.20f);

            var bookSheen = CreatePanel(book, "RecruitFloatingBookSheen", new Color(0.835f, 0.604f, 0.208f, 0.20f));
            SetRecruitGraphicRaycastTarget(bookSheen, false);
            bookSheen.anchorMin = new Vector2(0.06f, 0.58f);
            bookSheen.anchorMax = new Vector2(0.94f, 0.88f);
            bookSheen.offsetMin = Vector2.zero;
            bookSheen.offsetMax = Vector2.zero;

            var bookBandColor = new Color(0.560f, 0.247f, 0.184f, 0.94f);
            var bookBand = CreatePanel(book, "RecruitFloatingBookBand", bookBandColor);
            SetRecruitGraphicRaycastTarget(bookBand, false);
            bookBand.anchorMin = new Vector2(0.08f, 0.34f);
            bookBand.anchorMax = new Vector2(0.92f, 0.66f);
            bookBand.offsetMin = Vector2.zero;
            bookBand.offsetMax = Vector2.zero;
            ApplyBattleCardShape(bookBand, bookBandColor);

            var bookTitle = AddText(bookBand, "契约之书", 36, FontStyle.Bold, new Color(1f, 0.92f, 0.62f, 1f), TextAnchor.MiddleCenter);
            Stretch(bookTitle.rectTransform);
            AddTextOutline(bookTitle);

            var pedestalColor = new Color(0.190f, 0.158f, 0.130f, 1f);
            var pedestal = CreatePanel(parent, "RecruitPedestal", pedestalColor);
            SetRecruitGraphicRaycastTarget(pedestal, false);
            pedestal.anchorMin = new Vector2(0.18f, 0.12f);
            pedestal.anchorMax = new Vector2(0.82f, 0.31f);
            pedestal.offsetMin = Vector2.zero;
            pedestal.offsetMax = Vector2.zero;
            ApplyBattleCardShape(pedestal, pedestalColor);
            BuildCharacterRosterSoftEllipse(pedestal, "PedestalLight", new Vector2(0.5f, 0.60f), new Vector2(380f, 88f), new Color(0.835f, 0.604f, 0.208f, 0.24f));
            BuildRecruitPlateTrim(pedestal, "RecruitPedestalFrontTrim", 0.18f, 0.28f);
            AddText(pedestal, "召唤法阵", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
        }

        private void BuildRecruitPlateTrim(RectTransform parent, string name, float y, float alpha)
        {
            var trim = CreatePanel(parent, name, new Color(0.835f, 0.604f, 0.208f, alpha));
            SetRecruitGraphicRaycastTarget(trim, false);
            trim.anchorMin = new Vector2(0.08f, y);
            trim.anchorMax = new Vector2(0.92f, y);
            trim.pivot = new Vector2(0.5f, 0.5f);
            trim.offsetMin = new Vector2(0f, -1f);
            trim.offsetMax = new Vector2(0f, 1f);
        }

        private void BuildRecruitActionsPanel(RectTransform parent)
        {
            var actionsColor = new Color(0.145f, 0.125f, 0.106f, 1f);
            var actions = CreatePanel(parent, "RecruitActions", actionsColor);
            SetLayout(actions, -1f, RecruitActionHeight, 1f, 0f);
            ApplyBattleCardShape(actions, actionsColor);
            var layout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 12);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var guarantee = AddText(actions, "十连必出 1 张 SR+", 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            SetLayout(guarantee.rectTransform, -1f, 30f, 1f, 0f);
            AddTextOutline(guarantee);

            var buttons = CreateContainer(actions, "RecruitActionButtons");
            SetLayout(buttons, -1f, -1f, 1f, 1f);
            var buttonLayout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            buttonLayout.spacing = 12f;
            buttonLayout.childControlHeight = true;
            buttonLayout.childControlWidth = true;
            buttonLayout.childForceExpandWidth = true;
            CreateRecruitDrawButton(buttons, "单抽", runtime.Recruit.SingleDrawCost, runtime.State.Diamond >= runtime.Recruit.SingleDrawCost, delegate { RecruitDraw(false); });
            CreateRecruitDrawButton(buttons, "十连", runtime.Recruit.TenDrawCost, runtime.State.Diamond >= runtime.Recruit.TenDrawCost, delegate { RecruitDraw(true); });
        }

        private Button CreateRecruitDrawButton(RectTransform parent, string actionLabel, int diamondCost, bool canAfford, UnityEngine.Events.UnityAction onClick)
        {
            var bodyColor = canAfford
                ? new Color(0.190f, 0.158f, 0.130f, 0.98f)
                : new Color(0.145f, 0.125f, 0.106f, 0.70f);
            var buttonObject = new GameObject(actionLabel + "RecruitDrawButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, -1f, 88f, 1f, 0f);
            var image = AddImage(buttonObject, bodyColor);
            ApplyBattleCardShape(buttonRect, bodyColor);
            BuildRecruitResourceButtonFrame(buttonRect, canAfford);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 10);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var costRow = CreateContainer(buttonRect, "RecruitDrawCostRow");
            SetLayout(costRow, 126f, 30f, 0f, 0f);
            var ticketColor = canAfford
                ? new Color(0.045f, 0.034f, 0.024f, 0.88f)
                : new Color(0.050f, 0.045f, 0.040f, 0.54f);
            var costTicket = AddImage(costRow.gameObject, ticketColor);
            costTicket.raycastTarget = false;
            ApplyBattleCardShape(costRow, ticketColor);
            var costLayout = costRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            costLayout.spacing = 6f;
            costLayout.childAlignment = TextAnchor.MiddleCenter;
            costLayout.childControlWidth = false;
            costLayout.childControlHeight = false;
            costLayout.childForceExpandWidth = false;
            AddIconImage(costRow, "diamond", 24f);
            var costText = AddStyledText(costRow, diamondCost.ToString(), 24, FontStyle.Bold, canAfford ? TextColor : MutedTextColor, TextAnchor.MiddleLeft, UiTextStyle.Button, UiTextSurface.Dark);
            costText.resizeTextForBestFit = true;
            costText.resizeTextMinSize = 18;
            costText.resizeTextMaxSize = 24;
            SetLayout(costText.rectTransform, 78f, 28f, 0f, 0f);

            var actionText = AddStyledText(buttonRect, actionLabel, 30, FontStyle.Bold, canAfford ? AccentColor : MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
            actionText.resizeTextForBestFit = true;
            actionText.resizeTextMinSize = 22;
            actionText.resizeTextMaxSize = 30;
            SetLayout(actionText.rectTransform, -1f, 34f, 1f, 0f);
            return button;
        }

        private void BuildRecruitResourceButtonFrame(RectTransform buttonRect, bool canAfford)
        {
            var top = CreatePanel(buttonRect, "RecruitResourceButtonTopLight", new Color(0.835f, 0.604f, 0.208f, canAfford ? 0.24f : 0.08f));
            SetRecruitGraphicRaycastTarget(top, false);
            SetRecruitIgnoreLayout(top);
            top.anchorMin = new Vector2(0.05f, 1f);
            top.anchorMax = new Vector2(0.95f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(0f, -4f);
            top.offsetMax = new Vector2(0f, -1f);

            var bottom = CreatePanel(buttonRect, "RecruitResourceButtonBottomShade", new Color(0.025f, 0.020f, 0.014f, 0.32f));
            SetRecruitGraphicRaycastTarget(bottom, false);
            SetRecruitIgnoreLayout(bottom);
            bottom.anchorMin = new Vector2(0.05f, 0f);
            bottom.anchorMax = new Vector2(0.95f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.offsetMin = new Vector2(0f, 1f);
            bottom.offsetMax = new Vector2(0f, 5f);

            var side = CreatePanel(buttonRect, "RecruitResourceButtonRustSide", new Color(0.560f, 0.247f, 0.184f, canAfford ? 0.78f : 0.24f));
            SetRecruitGraphicRaycastTarget(side, false);
            SetRecruitIgnoreLayout(side);
            side.anchorMin = new Vector2(0f, 0.18f);
            side.anchorMax = new Vector2(0f, 0.82f);
            side.pivot = new Vector2(0f, 0.5f);
            side.offsetMin = new Vector2(1f, 0f);
            side.offsetMax = new Vector2(5f, 0f);

            bottom.SetAsFirstSibling();
            top.SetAsFirstSibling();
            side.SetAsFirstSibling();
        }

        private static void SetRecruitIgnoreLayout(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            var layout = rect.gameObject.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = rect.gameObject.AddComponent<LayoutElement>();
            }

            layout.ignoreLayout = true;
        }

        private void RecruitDraw(bool tenDraw)
        {
            var result = tenDraw ? runtime.RecruitTen() : runtime.RecruitSingle();
            lastRecruitResult = result;
            if (!result.Success)
            {
                AddLog("招募失败：" + FormatRecruitReason(result.Reason));
                return;
            }

            var best = GetBestRecruitQuality(result);
            AddLog((tenDraw ? "十连" : "单抽") + " -" + result.DiamondCost + "钻石 最高" + best, false);
            SaveGameSilently();
            ShowRecruitResultReveal(result);
        }

        private void ClaimRecruitWishReward()
        {
            var result = runtime.ClaimRecruitWishReward();
            lastRecruitResult = result;
            if (!result.Success)
            {
                AddLog("心愿领取失败：" + FormatRecruitReason(result.Reason));
                RefreshAll();
                return;
            }

            AddLog("已领取心愿角色", false);
            SaveGameSilently();
            ShowRecruitResultReveal(result);
        }

        private void BuildRecruitResultPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "RecruitResultPanel", new Color(0.114f, 0.102f, 0.090f, 1f));
            SetLayout(panel, -1f, -1f, 1f, 1f);
            SetRecruitGraphicRaycastTarget(panel, false);
            ApplyBattleCardShape(panel, new Color(0.114f, 0.102f, 0.090f, 1f));
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(
                (int)RecruitResultPanelPaddingHorizontal,
                (int)RecruitResultPanelPaddingHorizontal,
                10,
                10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var titleRow = CreateContainer(panel, "RecruitResultTitleRow");
            SetLayout(titleRow, -1f, 44f, 1f, 0f);
            var titleLayout = titleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            titleLayout.spacing = 8f;
            titleLayout.childControlHeight = true;
            titleLayout.childControlWidth = true;
            titleLayout.childForceExpandWidth = false;
            AddIconImage(titleRow, "role_fire_attack", 38f);
            var title = AddText(titleRow, "本次结果", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 40f, 1f, 0f);

            if (lastRecruitResult == null || lastRecruitResult.Rewards.Count == 0)
            {
                var empty = CreatePanel(panel, "RecruitResultEmpty", new Color(0.082f, 0.071f, 0.060f, 0.96f));
                SetRecruitGraphicRaycastTarget(empty, false);
                SetLayout(empty, -1f, -1f, 1f, 1f);
                var emptyLayout = empty.gameObject.AddComponent<VerticalLayoutGroup>();
                emptyLayout.padding = new RectOffset(18, 18, 38, 18);
                emptyLayout.spacing = 10f;
                emptyLayout.childAlignment = TextAnchor.MiddleCenter;
                emptyLayout.childControlWidth = true;
                emptyLayout.childControlHeight = false;
                AddIconImage(empty, "diamond", 52f);
                var titleText = lastRecruitResult != null && !lastRecruitResult.Success ? "招募未完成" : "尚未进行本次招募";
                var hintText = lastRecruitResult != null && !lastRecruitResult.Success
                    ? "原因：" + FormatRecruitReason(lastRecruitResult.Reason)
                    : "选择单抽或十连后，获得角色会显示在这里";
                AddText(empty, titleText, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                AddText(empty, hintText, 22, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleCenter);
                return;
            }

            var summary = AddText(panel, BuildRecruitResultSummary(lastRecruitResult), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(summary.rectTransform, -1f, 34f, 1f, 0f);

            var resultHost = CreatePanel(panel, "RecruitResultListHost", new Color(0.082f, 0.071f, 0.060f, 0.96f));
            SetRecruitGraphicRaycastTarget(resultHost, false);
            SetLayout(resultHost, -1f, -1f, 1f, 1f);
            var content = CreateRecruitResultLadder(resultHost, "RecruitResultList");
            foreach (var reward in lastRecruitResult.Rewards)
            {
                BuildRecruitRewardCard(content, reward);
            }
        }

        private string BuildRecruitResultSummary(RecruitResult result)
        {
            if (result == null)
            {
                return string.Empty;
            }

            var newCount = 0;
            var prestige = 0;
            var bonusDiamond = 0;
            var wish = 0;
            foreach (var reward in result.Rewards)
            {
                if (reward == null)
                {
                    continue;
                }

                if (reward.IsNewCharacter)
                {
                    newCount++;
                }

                if (reward.IsWishReward)
                {
                    wish++;
                }

                prestige += reward.FamilyPrestige;
                bonusDiamond += reward.BonusDiamond;
            }

            var text = result.DrawCount > 0
                ? result.DrawCount + " 抽  消耗 " + result.DiamondCost + " 钻石  最高 " + GetBestRecruitQuality(result)
                : "心愿奖励  最高 " + GetBestRecruitQuality(result);
            if (newCount > 0)
            {
                text += "  新角色 " + newCount;
            }

            if (prestige > 0)
            {
                text += "  家族之力 +" + prestige;
            }

            if (bonusDiamond > 0)
            {
                text += "  钻石 +" + bonusDiamond;
            }

            if (wish > 0)
            {
                text += "  心愿 +" + wish;
            }

            return text;
        }

        private void BuildRecruitRewardCard(RectTransform parent, RecruitReward reward)
        {
            BuildRecruitRewardCard(parent, reward, CharacterCardProfile.RecruitResult);
        }

        private void BuildRecruitRewardCard(RectTransform parent, RecruitReward reward, CharacterCardProfile profile)
        {
            if (reward == null || !runtime.Store.CharacterModelById.TryGetValue(reward.ModelId, out var model))
            {
                return;
            }

            var unit = CreateRecruitRewardDisplayUnit(reward, model);
            if (unit == null)
            {
                return;
            }

            var cell = CreateContainer(parent, "RecruitRewardCell");
            SetLayout(cell, -1f, -1f, 1f, 1f);
            if (profile == CharacterCardProfile.RecruitReveal)
            {
                Stretch(cell);
            }

            var card = CreateContainer(cell, "RecruitRewardCard");
            card.anchorMin = Vector2.zero;
            card.anchorMax = Vector2.one;
            card.pivot = new Vector2(0.5f, 0.5f);
            SetOffset(card, 0f, RecruitResultTagHeight + RecruitResultTagGap, 0f, 0f);
            var onClick = profile == CharacterCardProfile.RecruitReveal
                ? null
                : new UnityEngine.Events.UnityAction(delegate { ShowCodexCharacterDetailModal(model); });
            BuildCharacterRosterCardVisual(card, unit, onClick, profile);

            var rewardText = GetRecruitRewardTag(reward);
            if (!string.IsNullOrWhiteSpace(rewardText))
            {
                BuildRecruitRewardTag(cell, rewardText, reward.IsNewCharacter ? AccentColor : TextColor);
            }
        }

        private BattleDisplayUnit CreateRecruitRewardDisplayUnit(RecruitReward reward, CharacterModelRecord model)
        {
            if (reward == null || model == null)
            {
                return null;
            }

            if (reward.Character != null)
            {
                return BuildCharacterDisplayUnit(reward.Character);
            }

            var character = CreateRecruitRewardPreviewCharacter(model);
            return character == null ? null : BuildCharacterDisplayUnit(character);
        }

        private CharacterInstance CreateRecruitRewardPreviewCharacter(CharacterModelRecord model)
        {
            if (model == null || runtime == null || runtime.Store == null)
            {
                return null;
            }

            var factory = new CharacterInstanceFactory(runtime.Store);
            return factory.CreateFromModel(model.Id, 1);
        }

        private static string GetRecruitRewardTag(RecruitReward reward)
        {
            if (reward == null)
            {
                return "";
            }

            if (reward.IsNewCharacter)
            {
                return "NEW!";
            }

            if (reward.BonusDiamond > 0)
            {
                return "钻石+" + reward.BonusDiamond;
            }

            if (reward.FamilyPrestige > 0)
            {
                return "家族之力+" + reward.FamilyPrestige;
            }

            return "";
        }

        private void BuildRecruitRewardTag(RectTransform parent, string text, Color color)
        {
            var tag = CreatePanel(parent, "RecruitRewardTag", new Color(0.055f, 0.038f, 0.026f, 0.90f));
            SetRecruitGraphicRaycastTarget(tag, false);
            tag.anchorMin = new Vector2(0.12f, 0f);
            tag.anchorMax = new Vector2(0.88f, 0f);
            tag.pivot = new Vector2(0.5f, 0f);
            tag.offsetMin = new Vector2(0f, 0f);
            tag.offsetMax = new Vector2(0f, RecruitResultTagHeight);
            ApplyBattleCardShape(tag, new Color(0.055f, 0.038f, 0.026f, 0.90f));
            var label = AddText(tag, text, 20, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 20;
            AddTextOutline(label);
        }

        private void ShowRecruitHelpModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "RecruitHelpMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "RecruitHelpPanel", PanelColor);
            panel.anchorMin = new Vector2(0.10f, 0.20f);
            panel.anchorMax = new Vector2(0.90f, 0.80f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(panel, "RecruitHelpHeader");
            SetLayout(header, -1f, 58f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            var title = AddText(header, "招募说明", 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.raycastTarget = false;
            SetLayout(title.rectTransform, -1f, 54f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            BuildRecruitHelpRow(panel, "单抽", runtime.Recruit.SingleDrawCost + " 钻石");
            BuildRecruitHelpRow(panel, "十连", runtime.Recruit.TenDrawCost + " 钻石，至少获得 1 名 SR 或以上角色");
            BuildRecruitHelpRow(panel, "心愿", "选择水 / 火 / 风 SSR，累计 " + runtime.Recruit.WishTargetDraws + " 抽额外获得当前心愿 SSR");
            BuildRecruitHelpRow(panel, "重复角色", "家族之力未满级时转化为家族之力");
            BuildRecruitHelpRow(panel, "R", "75.5%");
            BuildRecruitHelpRow(panel, "SR", "20.0%");
            BuildRecruitHelpRow(panel, "SSR", "4.0%");
            BuildRecruitHelpRow(panel, "UR", "0.5%");
        }

        private void BuildRecruitHelpRow(RectTransform parent, string label, string value)
        {
            var row = CreatePanel(parent, "RecruitHelpRow", EmptyCardColor);
            SetRecruitGraphicRaycastTarget(row, false);
            SetLayout(row, -1f, 38f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 3, 3);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            var labelText = AddText(row, label, 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            labelText.raycastTarget = false;
            SetLayout(labelText.rectTransform, 150f, 32f, 0f, 0f);
            var valueText = AddText(row, value, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            valueText.raycastTarget = false;
            SetLayout(valueText.rectTransform, -1f, 32f, 1f, 0f);
        }

        private void ShowRecruitWishModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "RecruitWishMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "RecruitWishPanel", PanelColor);
            panel.anchorMin = new Vector2(0.04f, 0.08f);
            panel.anchorMax = new Vector2(0.96f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 14);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "RecruitWishHeader");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, "team", 50f);
            var title = AddText(header, "选择心愿 SSR", 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            title.raycastTarget = false;
            SetLayout(title.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            var content = CreateCharacterCardGrid(panel, "RecruitWishList", CharacterCardProfile.Codex);
            foreach (var model in runtime.Recruit.GetWishCandidates())
            {
                BuildRecruitWishCard(content, model);
            }
        }

        private void BuildRecruitWishCard(RectTransform parent, CharacterModelRecord model)
        {
            var unit = CreateCodexDisplayUnit(model);
            if (unit == null)
            {
                return;
            }

            var selected = runtime.State.RecruitWishCharacterModelId == model.Id;
            var card = BuildCharacterDisplayCard(
                parent,
                unit,
                delegate
                {
                    if (runtime.SetRecruitWishCharacter(model.Id))
                    {
                        AddLog("心愿单：" + GetModelFullDisplayName(model), false);
                        SaveGameSilently();
                    }

                    HideDetailModal();
                    RefreshAll();
                },
                selected,
                CharacterCardProfile.Codex);
            if (!IsCodexModelOwned(model.Id))
            {
                BuildCodexUnownedMask(card);
            }
        }

        private string GetRecruitWishCharacterName()
        {
            var modelId = runtime.State.RecruitWishCharacterModelId;
            return !string.IsNullOrWhiteSpace(modelId) && runtime.Store.CharacterModelById.TryGetValue(modelId, out var model)
                ? GetModelFullDisplayName(model)
                : "";
        }

        private static string GetBestRecruitQuality(RecruitResult result)
        {
            var best = CharacterQuality.N;
            foreach (var reward in result.Rewards)
            {
                if (reward == null || !Enum.TryParse(reward.QualityId, out CharacterQuality quality))
                {
                    continue;
                }

                if (QualityRank(quality) > QualityRank(best))
                {
                    best = quality;
                }
            }

            return best.ToString();
        }

        private RectTransform CreateRecruitResultLadder(RectTransform parent, string name)
        {
            var content = CreateContainer(parent, name);
            Stretch(content);
            SetOffset(content, 8f, 8f, -8f, -8f);
            var layout = content.gameObject.AddComponent<RecruitResultLadderLayout>();
            layout.CardAspect = CodexRosterCardAspect;
            layout.TagHeight = RecruitResultTagHeight;
            layout.TagGap = RecruitResultTagGap;
            layout.ColumnGap = 36f;
            layout.TwoColumnCenterOffsetRatio = 0.34f;
            layout.RowGap = 18f;
            layout.CardWidth = CalculateCodexRosterCardWidth();
            layout.OverlapRows = true;
            layout.padding = new RectOffset(
                (int)RecruitResultGridPaddingHorizontal,
                (int)RecruitResultGridPaddingHorizontal,
                (int)RecruitResultGridPaddingVertical,
                (int)RecruitResultGridPaddingVertical);
            return content;
        }

        private static void SetRecruitGraphicRaycastTarget(RectTransform rect, bool enabled)
        {
            if (rect == null)
            {
                return;
            }

            var image = rect.GetComponent<Image>();
            if (image != null)
            {
                image.raycastTarget = enabled;
            }
        }

    }
}
