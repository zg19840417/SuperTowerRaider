using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Chapters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildBattleModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "BattleModule", new Color(0.24f, 0.17f, 0.09f, 0.52f));
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var layout = module.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            BuildBattleStage(module, stage);
        }

        private void BuildBattleStage(RectTransform parent, TowerStageRecord stage)
        {
            battleStatsPanel = null;
            battleCharacterDetailPanel = null;
            var stagePanel = CreatePanel(parent, "BattleStage", new Color(0.24f, 0.17f, 0.09f, 0.46f));
            SetLayout(stagePanel, -1f, -1f, 1f, 1f);
            var layout = stagePanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            if (activeBattle != null && activeBattle.Battle != null)
            {
                var battlefield = CreatePanel(stagePanel, "PlaneBattlefield", TransparentColor);
                SetLayout(battlefield, -1f, -1f, 1f, PlaneBattlefieldFlex);
                towerPerspectiveArea = battlefield;
                BuildPlaneBattlefield(battlefield);
            }
            else
            {
                var field = CreatePanel(stagePanel, "PlaneClimbField", TransparentColor);
                SetLayout(field, -1f, -1f, 1f, PlaneBattlefieldFlex);
                towerPerspectiveArea = field;
                BuildPlaneClimbField(field, stage);
            }

            battleAnimationLayer = CreateContainer(stagePanel, "BattleAnimationLayer");
            Stretch(battleAnimationLayer);
            var layerLayout = battleAnimationLayer.gameObject.AddComponent<LayoutElement>();
            layerLayout.ignoreLayout = true;
            battleAnimationLayer.SetAsLastSibling();
            if (chapterDialoguePresentation == null && (activeBattle != null || !HasChapterWorldMap()))
            {
                BuildBattleBottomHud(stagePanel, stage);
            }
        }

        private void BuildBattleBottomHud(RectTransform parent, TowerStageRecord stage)
        {
            BuildBattleStageFooterShade(parent);
            BuildBattleRouteLabel(parent, stage);
            BuildBattleProgressChain(parent, stage);
            BuildBattleTimerLabel(parent);
            BuildBattleCornerTags(parent);
        }

        private void BuildBattleStageFooterShade(RectTransform parent)
        {
            var shade = CreatePanel(parent, "BattleStageFooterShade", new Color(0.070f, 0.045f, 0.024f, 0.34f));
            shade.GetComponent<Image>().raycastTarget = false;
            shade.anchorMin = new Vector2(0f, 0f);
            shade.anchorMax = new Vector2(1f, 0.105f);
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = Vector2.zero;
            var layoutElement = shade.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var trim = CreatePanel(shade, "BattleStageFooterTrim", new Color(0.88f, 0.60f, 0.25f, 0.20f));
            trim.GetComponent<Image>().raycastTarget = false;
            trim.anchorMin = new Vector2(0f, 1f);
            trim.anchorMax = new Vector2(1f, 1f);
            trim.pivot = new Vector2(0.5f, 1f);
            trim.anchoredPosition = Vector2.zero;
            trim.sizeDelta = new Vector2(0f, 2f);
        }

        private void UpdateNextTowerStageHintTimer()
        {
            if (ShouldCountNextTowerStageHintTime())
            {
                nextTowerStageHintVisibleSeconds += Time.deltaTime;
                TryBuildNextTowerStageHintArrow(nextTowerStageButtonRect);
                return;
            }

            ResetNextTowerStageHint();
        }

        private IEnumerator ShowBattleHudNotice(string message, RewardResult rewards, float seconds)
        {
            var noticeParent = planeBattleHudRoot != null ? planeBattleHudRoot : statusRoot;
            if (noticeParent == null)
            {
                yield return ShowTowerPerspectiveText(message, seconds);
                yield break;
            }

            ClearTopBattleNotice();

            var notice = CreatePanel(noticeParent, "TopBattleNotice", new Color(0.37f, 0.25f, 0.13f, 0.84f));
            topBattleNotice = notice;
            ApplyBattleCardShape(notice, new Color(0.52f, 0.37f, 0.18f, 0.82f));
            var noticeImage = notice.GetComponent<Image>();
            noticeImage.raycastTarget = false;
            notice.anchorMin = planeBattleHudRoot != null ? new Vector2(0f, 0.04f) : new Vector2(0.18f, 0.12f);
            notice.anchorMax = planeBattleHudRoot != null ? new Vector2(1f, 0.96f) : new Vector2(0.82f, 0.88f);
            notice.offsetMin = planeBattleHudRoot != null ? new Vector2(20f, 2f) : Vector2.zero;
            notice.offsetMax = planeBattleHudRoot != null ? new Vector2(-20f, -2f) : Vector2.zero;
            notice.SetAsLastSibling();
            var layoutElement = notice.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            var canvasGroup = notice.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            if (planeBattleHudRoot != null)
            {
                var hasRewards = HasHudRewards(rewards);
                var paperTint = CreatePanel(notice, "TopBattleNoticePaperTint", new Color(0.90f, 0.66f, 0.34f, 0.14f));
                Stretch(paperTint);
                paperTint.GetComponent<Image>().raycastTarget = false;

                var text = AddCompactText(notice, message, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                text.raycastTarget = false;
                text.rectTransform.anchorMin = new Vector2(0.045f, 0.12f);
                text.rectTransform.anchorMax = hasRewards ? new Vector2(0.64f, 0.88f) : new Vector2(0.955f, 0.88f);
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 20;
                text.resizeTextMaxSize = 25;
                AddTextOutline(text);

                if (hasRewards)
                {
                    var rewardRoot = CreatePanel(notice, "TopBattleNoticeRewards", new Color(0.12f, 0.075f, 0.04f, 0.30f));
                    rewardRoot.anchorMin = new Vector2(0.66f, 0.16f);
                    rewardRoot.anchorMax = new Vector2(0.955f, 0.84f);
                    rewardRoot.offsetMin = Vector2.zero;
                    rewardRoot.offsetMax = Vector2.zero;
                    ApplyBattleCardShape(rewardRoot, new Color(0.24f, 0.15f, 0.07f, 0.34f));
                    rewardRoot.GetComponent<Image>().raycastTarget = false;
                    var rewardLayout = rewardRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
                    rewardLayout.padding = new RectOffset(8, 8, 3, 3);
                    rewardLayout.spacing = 10f;
                    rewardLayout.childAlignment = TextAnchor.MiddleRight;
                    rewardLayout.childControlHeight = true;
                    rewardLayout.childControlWidth = false;
                    rewardLayout.childForceExpandHeight = true;
                    rewardLayout.childForceExpandWidth = false;
                    BuildHudRewardIcons(rewardRoot, rewards);
                }
            }
            else
            {
                var layout = notice.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(18, 18, 8, 8);
                layout.spacing = 12f;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlHeight = true;
                layout.childControlWidth = false;
                layout.childForceExpandHeight = true;
                layout.childForceExpandWidth = false;

                var text = AddCompactText(notice, message, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                SetLayout(text.rectTransform, 360f, -1f, 0f, 1f);
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 18;
                text.resizeTextMaxSize = 25;
                text.raycastTarget = false;
                AddTextOutline(text);

                BuildHudRewardIcons(notice, rewards);
            }

            yield return AnimatePlaneBattleNotice(notice, canvasGroup, Mathf.Max(0.8f, seconds));

            if (notice != null)
            {
                Destroy(notice.gameObject);
            }

            if (topBattleNotice == notice)
            {
                topBattleNotice = null;
            }
        }

        private IEnumerator AnimatePlaneBattleNotice(RectTransform notice, CanvasGroup canvasGroup, float seconds)
        {
            if (notice == null || canvasGroup == null)
            {
                yield break;
            }

            var start = new Vector2(0f, -32f);
            var middle = Vector2.zero;
            var end = new Vector2(0f, 22f);
            var enterSeconds = PlaneBattleNoticeEnterSeconds;
            var exitSeconds = PlaneBattleNoticeExitSeconds;

            notice.anchoredPosition = start;
            canvasGroup.alpha = 0f;
            for (var elapsed = 0f; elapsed < enterSeconds; elapsed += GetTowerPlaybackDelta(Time.deltaTime))
            {
                if (notice == null)
                {
                    yield break;
                }

                var t = Mathf.Clamp01(elapsed / enterSeconds);
                var k = EaseOutCubic(t);
                notice.anchoredPosition = Vector2.Lerp(start, middle, k);
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, k);
                yield return null;
            }

            if (notice == null)
            {
                yield break;
            }

            notice.anchoredPosition = middle;
            canvasGroup.alpha = 1f;
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(Mathf.Max(0.05f, seconds)));

            for (var elapsed = 0f; elapsed < exitSeconds; elapsed += GetTowerPlaybackDelta(Time.deltaTime))
            {
                if (notice == null)
                {
                    yield break;
                }

                var t = Mathf.Clamp01(elapsed / exitSeconds);
                var k = EaseInCubic(t);
                notice.anchoredPosition = Vector2.Lerp(middle, end, k);
                canvasGroup.alpha = 1f - k;
                yield return null;
            }
        }

        private void BuildHudRewardIcons(RectTransform parent, RewardResult rewards)
        {
            if (parent == null || rewards == null)
            {
                return;
            }

            if (rewards.Gold > 0)
            {
                BuildHudRewardIcon(parent, "gold", AccentColor, GameUiDisplayRules.FormatLargeNumber(rewards.Gold));
            }

            if (rewards.Diamond > 0)
            {
                BuildHudRewardIcon(parent, "diamond", new Color(0.36f, 0.88f, 1f, 1f), GameUiDisplayRules.FormatLargeNumber(rewards.Diamond));
            }

            if (rewards.PermanentReputation > 0)
            {
                BuildHudRewardIcon(parent, "fusion", PurpleColor, GameUiDisplayRules.FormatLargeNumber(rewards.PermanentReputation));
            }

            foreach (var character in rewards.Characters)
            {
                BuildHudRewardIcon(parent, "team", ElementIconColor(character.Element), "1");
            }

            foreach (var prestige in rewards.FamilyPrestiges)
            {
                if (prestige != null && prestige.Amount > 0)
                {
                    BuildHudRewardIcon(parent, "fusion", PurpleColor, prestige.Amount.ToString());
                }
            }

            foreach (var reward in rewards.Inscriptions)
            {
                if (reward != null && reward.Inscription != null)
                {
                    BuildHudRewardIcon(parent, ResolveInscriptionBookIconKey(reward.Inscription), QualityColor(reward.Inscription.QualityId), "1");
                }
            }
        }

        private static bool HasHudRewards(RewardResult rewards)
        {
            if (rewards == null)
            {
                return false;
            }

            return rewards.Gold > 0
                || rewards.Diamond > 0
                || rewards.PermanentReputation > 0
                || rewards.Characters.Count > 0
                || rewards.FamilyPrestiges.Count > 0
                || rewards.Inscriptions.Count > 0;
        }

        private void BuildHudRewardIcon(RectTransform parent, string iconKey, Color color, string count)
        {
            var item = CreateContainer(parent, "HudRewardIcon");
            SetFixedLayout(item, 74f, 48f);
            var icon = CreatePanel(item, "Icon", color);
            icon.GetComponent<Image>().raycastTarget = false;
            icon.anchorMin = new Vector2(0f, 0.08f);
            icon.anchorMax = new Vector2(0.58f, 0.92f);
            icon.offsetMin = Vector2.zero;
            icon.offsetMax = Vector2.zero;
            var image = icon.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }

            var amount = AddCompactText(item, count, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            amount.raycastTarget = false;
            amount.rectTransform.anchorMin = new Vector2(0.55f, 0f);
            amount.rectTransform.anchorMax = new Vector2(1f, 1f);
            amount.rectTransform.offsetMin = Vector2.zero;
            amount.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(amount);
        }

        private void ClearTopBattleNotice()
        {
            if (topBattleNotice != null)
            {
                Destroy(topBattleNotice.gameObject);
                topBattleNotice = null;
            }
        }

        private void AddInlineRewardSource(
            List<RewardFlightSource> rewardSources,
            string iconKey,
            Color color,
            RectTransform target,
            int index,
            RectTransform parentLayer = null)
        {
            if (target == null)
            {
                return;
            }

            parentLayer = parentLayer != null ? parentLayer : modalLayer;
            if (parentLayer == null)
            {
                return;
            }

            var source = CreateContainer(parentLayer, "InlineRewardSource");
            source.anchorMin = new Vector2(0.5f, 0.5f);
            source.anchorMax = new Vector2(0.5f, 0.5f);
            source.pivot = new Vector2(0.5f, 0.5f);
            source.sizeDelta = new Vector2(72f, 72f);
            source.anchoredPosition = new Vector2((index - 1) * 58f, -40f);

            rewardSources.Add(new RewardFlightSource
            {
                Source = source,
                IconKey = iconKey,
                Color = color,
                Target = target,
            });
        }

        private IEnumerator AnimateSettlementRewards(List<RewardFlightSource> rewardSources, RectTransform parentLayer = null)
        {
            parentLayer = parentLayer != null ? parentLayer : modalLayer;
            if (rewardSources == null || rewardSources.Count == 0 || parentLayer == null)
            {
                yield break;
            }

            var running = new List<Coroutine>();
            foreach (var source in rewardSources)
            {
                if (source == null || !TryRectCenterInLayer(source.Source, parentLayer, out var start) || !TryRectCenterInLayer(source.Target, parentLayer, out var end))
                {
                    continue;
                }

                running.Add(StartCoroutine(FlyRewardIcon(source, start, end, parentLayer)));
                yield return new WaitForSeconds(0.05f);
            }

            foreach (var coroutine in running)
            {
                if (coroutine != null)
                {
                    yield return coroutine;
                }
            }
        }

        private IEnumerator AnimateReputationRewardIntoHud()
        {
            if (rewardFlightLayer == null || statusText == null)
            {
                yield break;
            }

            ClearChildren(rewardFlightLayer);
            SetRewardFlightLayerVisible(true);
            var source = CreateContainer(rewardFlightLayer, "ReputationRewardSource");
            source.anchorMin = new Vector2(0.5f, 0.5f);
            source.anchorMax = new Vector2(0.5f, 0.5f);
            source.pivot = new Vector2(0.5f, 0.5f);
            source.sizeDelta = new Vector2(72f, 72f);
            source.anchoredPosition = new Vector2(0f, -40f);

            var flight = new RewardFlightSource
            {
                Source = source,
                Target = statusText.rectTransform,
                IconKey = "fusion",
                Color = PurpleColor,
            };

            yield return AnimateSettlementRewards(new List<RewardFlightSource> { flight }, rewardFlightLayer);
            yield return PulseLegionReputationText();
            ClearChildren(rewardFlightLayer);
            SetRewardFlightLayerVisible(false);
        }

        private IEnumerator FlyRewardIcon(RewardFlightSource source, Vector2 start, Vector2 end, RectTransform parentLayer)
        {
            if (parentLayer == null)
            {
                yield break;
            }

            var flyer = CreateContainer(parentLayer, "RewardFlyer");
            flyer.anchorMin = new Vector2(0.5f, 0.5f);
            flyer.anchorMax = new Vector2(0.5f, 0.5f);
            flyer.pivot = new Vector2(0.5f, 0.5f);
            flyer.sizeDelta = new Vector2(92f, 92f);
            flyer.anchoredPosition = start;
            AddIconImage(flyer, source.IconKey, 76f);

            var pixels = new List<EffectParticle>();
            for (var i = 0; i < 10; i++)
            {
                var offset = new Vector2((i % 5 - 2) * 12f, (i / 5 == 0 ? -1f : 1f) * 18f);
                pixels.Add(CreateEffectParticle(flyer, "RewardPixel" + i, Vector2.zero, offset, 9f, source.Color, i * 0.015f, 1f, 0.35f));
            }

            var duration = 0.72f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (flyer == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseOut(t);
                var arc = Mathf.Sin(t * Mathf.PI) * 120f;
                flyer.anchoredPosition = Vector2.Lerp(start, end, eased) + new Vector2(0f, arc);
                flyer.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.42f, EaseIn(t));
                foreach (var pixel in pixels)
                {
                    if (pixel.Rect == null || pixel.Image == null)
                    {
                        continue;
                    }

                    var localT = Mathf.Clamp01((t - pixel.Delay) / 0.8f);
                    pixel.Rect.anchoredPosition = Vector2.Lerp(pixel.Start, pixel.End, EaseOut(localT));
                    var c = pixel.Color;
                    pixel.Image.color = new Color(c.r, c.g, c.b, 1f - localT);
                }

                yield return null;
            }

            if (flyer != null)
            {
                Destroy(flyer.gameObject);
            }
        }

        private bool TryRectCenterInLayer(RectTransform rect, RectTransform parentLayer, out Vector2 local)
        {
            local = Vector2.zero;
            if (rect == null || parentLayer == null)
            {
                return false;
            }

            try
            {
                var world = rect.TransformPoint(rect.rect.center);
                var screen = RectTransformUtility.WorldToScreenPoint(null, world);
                return RectTransformUtility.ScreenPointToLocalPointInRectangle(parentLayer, screen, null, out local);
            }
            catch (MissingReferenceException)
            {
                local = Vector2.zero;
                return false;
            }
        }

        private RectTransform GetRewardTarget(RewardFlightTarget target)
        {
            if (target == RewardFlightTarget.Gold && resourceText != null)
            {
                return resourceText.rectTransform;
            }

            if (target == RewardFlightTarget.Diamond && diamondText != null)
            {
                return diamondText.rectTransform;
            }

            if (target == RewardFlightTarget.LegionReputation && statusText != null)
            {
                return statusText.rectTransform;
            }

            return navRoot;
        }

        private IEnumerator PulseLegionReputationText()
        {
            if (statusText == null)
            {
                yield break;
            }

            var target = statusText.rectTransform;
            var startScale = target.localScale;
            var startColor = statusText.color;
            var duration = 0.46f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pulse = Mathf.Sin(t * Mathf.PI);
                target.localScale = startScale * (1f + pulse * 0.22f);
                statusText.color = Color.Lerp(startColor, AccentColor, pulse);
                yield return null;
            }

            target.localScale = startScale;
            statusText.color = startColor;
        }

        private enum RewardFlightTarget
        {
            Gold,
            Diamond,
            LegionReputation
        }

        private sealed class RewardFlightSource
        {
            public RectTransform Source;
            public RectTransform Target;
            public string IconKey;
            public Color Color;
        }

        private bool ShouldCountNextTowerStageHintTime()
        {
            return activePanel == MainPanel.Tower
                && runtime != null
                && runtime.State != null
                && runtime.CanAdvanceTowerStage()
                && activeBattle == null
                && !battlePlaying
                && !autoMonsterRunning
                && towerAdvanceCoroutine == null
                && !loginScreenVisible
                && (modalLayer == null || !modalLayer.gameObject.activeSelf);
        }

        private void ResetNextTowerStageHint()
        {
            nextTowerStageHintVisibleSeconds = 0f;
            StopNextTowerStageHintAnimation();
        }

        private void BuildBattleRouteLabel(RectTransform parent, TowerStageRecord stage)
        {
            var labelRoot = CreatePanel(parent, "BattleRouteLabel", Color.white);
            ApplyBattleHudChipStyle(labelRoot, false);
            labelRoot.anchorMin = new Vector2(0f, BattleHudBottomAnchorY);
            labelRoot.anchorMax = new Vector2(0f, BattleHudBottomAnchorY);
            labelRoot.pivot = new Vector2(0f, 0f);
            labelRoot.anchoredPosition = new Vector2(18f, BattleHudBottomOffsetY);
            labelRoot.sizeDelta = new Vector2(BattleHudRouteLabelWidth, BattleHudTagButtonSize);
            var layoutElement = labelRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var text = AddCompactText(labelRoot, ResolveBattleRouteLabelText(stage), UiFontSizeHudLabel, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(14f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = UiFontSizeCompactMin;
            text.resizeTextMaxSize = UiFontSizeHudLabel;
            AddTextOutline(text);
        }

        private string ResolveBattleRouteLabelText(TowerStageRecord stage)
        {
            if (activeChapterWildBattleNode != null && runtime != null && runtime.Store != null)
            {
                var chapterName = string.Empty;
                if (!string.IsNullOrWhiteSpace(activeChapterWildBattleNode.ChapterId)
                    && runtime.Store.ChapterDefinitionById.TryGetValue(activeChapterWildBattleNode.ChapterId, out var chapter))
                {
                    chapterName = runtime.Language.Get(chapter.NameTextId);
                }

                var nodeName = runtime.Language.Get(activeChapterWildBattleNode.NameTextId);
                return string.IsNullOrWhiteSpace(chapterName) ? nodeName : chapterName + "-" + nodeName;
            }

            return GetStageDisplayTitle(stage);
        }

        private void BuildBattleProgressChain(RectTransform parent, TowerStageRecord stage)
        {
            var count = activeChapterWildBattleNode != null && activeChapterWildSubStageCount > 0
                ? activeChapterWildSubStageCount
                : TowerStageRoute.GetSubStageCount(runtime.State.CurrentStage);
            var currentIndex = ResolveCurrentSubStageIndex(stage);
            var chainWidth = Mathf.Max(128f, count * 34f + Mathf.Max(0, count - 1) * 10f);
            var chainRoot = CreatePanel(parent, "BattleProgressChain", Color.white);
            ApplyBattleHudChipStyle(chainRoot, true);
            chainRoot.anchorMin = new Vector2(0.5f, BattleHudBottomAnchorY);
            chainRoot.anchorMax = new Vector2(0.5f, BattleHudBottomAnchorY);
            chainRoot.pivot = new Vector2(0.5f, 0f);
            chainRoot.anchoredPosition = new Vector2(0f, BattleHudBottomOffsetY);
            chainRoot.sizeDelta = new Vector2(chainWidth, 48f);
            var layoutElement = chainRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var layout = chainRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 5, 5);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            for (var i = 1; i <= count; i++)
            {
                BuildBattleProgressNode(chainRoot, i, currentIndex, i == count);
            }
        }

        private void BuildBattleProgressNode(RectTransform parent, int index, int currentIndex, bool boss)
        {
            var completed = index < currentIndex;
            var current = index == currentIndex;
            var fill = current ? AccentColor : completed ? new Color(0.56f, 0.40f, 0.18f, 0.90f) : new Color(0.16f, 0.12f, 0.08f, 0.78f);
            var border = current ? new Color(1f, 0.88f, 0.38f, 0.70f) : new Color(0.31f, 0.23f, 0.14f, 0.28f);
            var node = CreatePanel(parent, "BattleProgressNode" + index, Color.white);
            SetFixedLayout(node, 30f, 30f);
            var image = node.GetComponent<Image>();
            image.sprite = CreateCircleSprite(fill, border);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;

            var mark = boss ? "◆" : "●";
            var text = AddCompactText(node, mark, boss ? 18 : 13, FontStyle.Bold, current ? TextColor : MutedTextColor, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            AddTextOutline(text);
        }

        private int ResolveCurrentSubStageIndex(TowerStageRecord stage)
        {
            if (activeChapterWildBattleNode != null && activeChapterWildSubStageCount > 0)
            {
                return Mathf.Clamp(activeChapterWildSubStageIndex, 1, activeChapterWildSubStageCount);
            }

            if (activeBattle != null && activeBattle.Setup != null && activeBattle.Setup.SubStageIndex > 0)
            {
                return activeBattle.Setup.SubStageIndex;
            }

            var stageId = stage == null ? runtime.State.CurrentStage : stage.StageId;
            var count = TowerStageRoute.GetSubStageCount(stageId);
            return Mathf.Clamp(runtime.State.StageProgress + 1, 1, count);
        }

        private void BuildBattleTimerLabel(RectTransform parent)
        {
            var timerRoot = CreatePanel(parent, "BattleTimerLabel", Color.white);
            ApplyBattleHudChipStyle(timerRoot, false);
            timerRoot.anchorMin = new Vector2(1f, BattleHudBottomAnchorY);
            timerRoot.anchorMax = new Vector2(1f, BattleHudBottomAnchorY);
            timerRoot.pivot = new Vector2(1f, 0f);
            timerRoot.anchoredPosition = new Vector2(-(BattleHudRightInset + BattleHudCornerReservedWidth + BattleHudTagSpacing), BattleHudBottomOffsetY);
            timerRoot.sizeDelta = new Vector2(104f, 58f);
            var layoutElement = timerRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var icon = AddIconImage(timerRoot, "stat_spd", 28f);
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = new Vector2(0f, 0f);
            icon.rectTransform.anchorMax = new Vector2(0f, 1f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(28f, 28f);

            battleRoundText = AddCompactText(timerRoot, GetBattleRoundLabel(), UiFontSizeHudLabel, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            battleRoundText.raycastTarget = false;
            battleRoundText.rectTransform.anchorMin = new Vector2(0f, 0f);
            battleRoundText.rectTransform.anchorMax = new Vector2(1f, 1f);
            battleRoundText.rectTransform.offsetMin = new Vector2(40f, 0f);
            battleRoundText.rectTransform.offsetMax = new Vector2(-12f, 0f);
            battleRoundText.horizontalOverflow = HorizontalWrapMode.Wrap;
            battleRoundText.verticalOverflow = VerticalWrapMode.Truncate;
            battleRoundText.resizeTextForBestFit = true;
            battleRoundText.resizeTextMinSize = UiFontSizeCompactMin;
            battleRoundText.resizeTextMaxSize = UiFontSizeHudLabel;
            AddTextOutline(battleRoundText);
        }

        private void ApplyBattleHudChipStyle(RectTransform chip, bool compact)
        {
            if (chip == null)
            {
                return;
            }

            var image = chip.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
                image.color = TransparentColor;
                image.raycastTarget = false;
            }

            var outline = chip.gameObject.GetComponent<Outline>();
            if (outline != null)
            {
                Destroy(outline);
            }
        }

        private void BuildBattleCornerTags(RectTransform parent)
        {
            ApplyBattleTagUnlockState();
            var tagRoot = CreateContainer(parent, "BattleCornerTags");
            tagRoot.anchorMin = new Vector2(1f, BattleHudBottomAnchorY);
            tagRoot.anchorMax = new Vector2(1f, BattleHudBottomAnchorY);
            tagRoot.pivot = new Vector2(1f, 0f);
            tagRoot.anchoredPosition = new Vector2(-BattleHudRightInset, BattleHudBottomOffsetY);
            tagRoot.sizeDelta = new Vector2(BattleHudCornerReservedWidth, BattleHudTagButtonSize);
            var layoutElement = tagRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            var layout = tagRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = BattleHudTagSpacing;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            battleSpeedText = null;
            battleStatsTagImage = null;
            nextTowerStageButtonRect = null;
            if (IsBattleSpeedUnlocked())
            {
                var speedButton = CreateBattleTagButton(tagRoot, GetBattleSpeedLabel(), CardColor, ToggleBattlePlaybackSpeed);
                speedButton.GetComponent<RectTransform>().name = "BattleSpeedButton";
                ApplyBattleHudTagButtonStyle(speedButton.GetComponent<Image>(), false);
                battleSpeedText = speedButton.GetComponentInChildren<Text>();
            }

            if (IsBattleStatsUnlocked())
            {
                var statsButton = CreateBattleTagButton(tagRoot, Tr("TXT_BATTLE_STATS"), battleStatsPanelVisible ? AccentColor : CardColor, ToggleBattleStatsPanel);
                statsButton.GetComponent<RectTransform>().name = "BattleStatsButton";
                battleStatsTagImage = statsButton.GetComponent<Image>();
                ApplyBattleHudTagButtonStyle(battleStatsTagImage, battleStatsPanelVisible);
            }

            if (runtime.CanAdvanceTowerStage())
            {
                CreateNextTowerStageButton(tagRoot);
            }
            else
            {
                CreateNextTowerStagePlaceholder(tagRoot);
            }
        }

        private void CreateNextTowerStageButton(RectTransform parent)
        {
            var buttonObject = new GameObject("NextTowerStageButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            nextTowerStageButtonRect = buttonRect;
            SetFixedLayout(buttonRect, BattleHudNextStageButtonWidth, BattleHudTagButtonSize);
            var image = AddImage(buttonObject, AccentColor);
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(0.78f, 0.45f, 0.14f, 0.95f);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, AdvanceTowerStageFromButton);

            var text = AddCompactText(buttonRect, "下一层", UiFontSizeHudLabel, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            ApplyUiTextStyle(text, UiTextStyle.Button, UiTextSurface.Button);
            ApplyButtonTextFit(text, UiFontSizeHudLabel, UiFontSizeBadgeMin);
            TryBuildNextTowerStageHintArrow(buttonRect);
        }

        private void TryBuildNextTowerStageHintArrow(RectTransform buttonRect)
        {
            if (buttonRect == null
                || nextTowerStageHintArrow != null
                || nextTowerStageHintCoroutine != null
                || nextTowerStageHintVisibleSeconds < NextTowerStageHintDelaySeconds)
            {
                return;
            }

            var arrow = CreateNextTowerStageHintArrow(buttonRect);
            nextTowerStageHintArrow = arrow;
            nextTowerStageHintCoroutine = StartCoroutine(AnimateNextTowerStageHintArrow(arrow));
        }

        private RectTransform CreateNextTowerStageHintArrow(RectTransform parent)
        {
            var arrow = CreateContainer(parent, "NextTowerStageHintArrow");
            arrow.anchorMin = new Vector2(0.5f, 1f);
            arrow.anchorMax = new Vector2(0.5f, 1f);
            arrow.pivot = new Vector2(0.5f, 0f);
            arrow.sizeDelta = new Vector2(NextTowerStageHintArrowSize, NextTowerStageHintArrowSize);
            arrow.anchoredPosition = new Vector2(0f, 7f);
            arrow.SetAsLastSibling();
            arrow.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var image = arrow.gameObject.AddComponent<Image>();
            image.sprite = GameUiSpriteFactory.CreateDownArrowSprite(
                new Color(1f, 0.73f, 0.18f, 1f),
                new Color(0.10f, 0.055f, 0.02f, 1f),
                new Color(1f, 0.96f, 0.58f, 1f));
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return arrow;
        }

        private IEnumerator AnimateNextTowerStageHintArrow(RectTransform arrow)
        {
            var basePosition = arrow == null ? Vector2.zero : arrow.anchoredPosition;
            var elapsed = 0f;
            while (arrow != null
                && ShouldCountNextTowerStageHintTime())
            {
                elapsed += Time.deltaTime;
                var bob = Mathf.Sin(elapsed * Mathf.PI * 2.4f) * 7f;
                arrow.anchoredPosition = basePosition + new Vector2(0f, bob);
                yield return null;
            }

            nextTowerStageHintCoroutine = null;
            if (nextTowerStageHintArrow == arrow)
            {
                Destroy(arrow.gameObject);
                nextTowerStageHintArrow = null;
            }
        }

        private void StopNextTowerStageHintAnimation()
        {
            if (nextTowerStageHintCoroutine != null)
            {
                StopCoroutine(nextTowerStageHintCoroutine);
                nextTowerStageHintCoroutine = null;
            }

            if (nextTowerStageHintArrow != null)
            {
                Destroy(nextTowerStageHintArrow.gameObject);
                nextTowerStageHintArrow = null;
            }
        }

        private void CreateNextTowerStagePlaceholder(RectTransform parent)
        {
            var placeholder = CreatePanel(parent, "NextTowerStageButtonPlaceholder", new Color(0.11f, 0.07f, 0.04f, 0.42f));
            SetFixedLayout(placeholder, BattleHudNextStageButtonWidth, BattleHudTagButtonSize);
            ApplyBattleHudChipStyle(placeholder, false);
        }

        private void AdvanceTowerStageFromButton()
        {
            if (runtime == null || runtime.State == null || !runtime.CanAdvanceTowerStage() || towerAdvanceCoroutine != null)
            {
                return;
            }

            StopBattlePlayback();
            ResetNextTowerStageHint();
            towerAdvanceCoroutine = StartCoroutine(AdvanceTowerStageWithSearchAnimation());
        }

        private IEnumerator AdvanceTowerStageWithSearchAnimation()
        {
            if (!runtime.AdvanceTowerStage())
            {
                RefreshAutoTowerUi();
                towerAdvanceCoroutine = null;
                yield break;
            }

            activePanel = MainPanel.Tower;
            SaveGameSilently();
            RefreshAutoTowerUi();
            EnsureTowerAutomationRunning();
            towerAdvanceCoroutine = null;
        }

        private IEnumerator AnimateTowerSearchBeforeBattle()
        {
            var canShowTowerTravel = activePanel == MainPanel.Tower
                && runtime != null
                && runtime.State != null
                && (modalLayer == null || !modalLayer.gameObject.activeSelf);
            if (canShowTowerTravel)
            {
                yield return AnimateTowerForwardStepWithChatter(TowerTravelSeconds);
            }
            else
            {
                yield return new WaitForSeconds(GetScaledTowerWaitSeconds(TowerTravelSeconds));
            }
        }

        private void UpdateBattleStatsTagVisual()
        {
            if (battleStatsTagImage == null)
            {
                return;
            }

            ApplyBattleHudTagButtonStyle(battleStatsTagImage, battleStatsPanelVisible);
        }

        private void ApplyBattleHudTagButtonStyle(Image image, bool active)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = active
                ? new Color(0.92f, 0.62f, 0.24f, 0.34f)
                : TransparentColor;
        }

        private void BuildPlaneClimbField(RectTransform parent, TowerStageRecord stage)
        {
            var field = CreatePanel(parent, "PlaneClimbFrame", new Color(0.09f, 0.065f, 0.04f, 1f));
            Stretch(field);

            if (chapterDialoguePresentation != null)
            {
                BuildPlaneChapterDialogueField(field);
                return;
            }

            if (HasChapterWorldMap())
            {
                BuildPlaneChapterStatusField(field);
                return;
            }

            BuildPlaneBattleBackdrop(field);
            BuildPlaneTeamStatusBackdrop(field);
            var hudRoot = BuildPlaneBattleHud(field, false);
            BuildPlaneClimbHud(hudRoot, stage);
            BuildPlaneClimbRoute(field, stage);

            var units = GetDisplayUnits(BattleSide.Player);
            units.Sort(delegate (BattleDisplayUnit left, BattleDisplayUnit right)
            {
                return PlaneBattleUnitAnchor(right).y.CompareTo(PlaneBattleUnitAnchor(left).y);
            });

            foreach (var unit in units)
            {
                if (unit.Empty || unit.CurrentHp <= 0)
                {
                    continue;
                }

                BuildPlaneBattleUnit(field, unit);
            }
        }

        private void BuildPlaneChapterStatusField(RectTransform parent)
        {
            var overview = runtime.GetCurrentChapterOverview();
            if (overview == null || overview.Chapter == null)
            {
                BuildPlaneBattleBackdrop(parent);
                return;
            }

            var node = ResolveChapterStatusNode(overview);
            BuildPlaneChapterStatusBackdrop(parent, overview, node);
            BuildPlaneChapterStatusActors(parent, node);
            BuildPlaneChapterStatusHud(parent, overview, node);
        }

        private ChapterMapNodeRecord ResolveChapterStatusNode(ChapterOverview overview)
        {
            if (activeChapterLocationNode != null && IsChapterInlineLocationNodeValid(overview, activeChapterLocationNode))
            {
                return activeChapterLocationNode;
            }

            if (activeChapterWildBattleNode != null)
            {
                foreach (var nodeView in overview.Nodes)
                {
                    var node = nodeView?.Record;
                    if (node != null && node.NodeType == "Wild" && node.RefId == activeChapterWildBattleNode.WildNodeId)
                    {
                        return node;
                    }
                }
            }

            return ResolveChapterPartyNode(overview);
        }

        private void BuildPlaneChapterStatusBackdrop(RectTransform parent, ChapterOverview overview, ChapterMapNodeRecord node)
        {
            var color = ResolveChapterLocationSceneColor(node);
            var backdrop = CreatePanel(parent, "ChapterStatusBackdrop", color);
            Stretch(backdrop);
            backdrop.GetComponent<Image>().raycastTarget = false;

            var sky = CreatePanel(backdrop, "ChapterStatusSky", ResolveChapterStatusSkyColor(node));
            sky.anchorMin = new Vector2(0f, 0.46f);
            sky.anchorMax = new Vector2(1f, 1f);
            sky.offsetMin = Vector2.zero;
            sky.offsetMax = Vector2.zero;
            sky.GetComponent<Image>().raycastTarget = false;

            var ground = CreatePanel(backdrop, "ChapterStatusGround", ResolveChapterStatusGroundColor(node));
            ground.anchorMin = new Vector2(0f, 0f);
            ground.anchorMax = new Vector2(1f, 0.48f);
            ground.offsetMin = Vector2.zero;
            ground.offsetMax = Vector2.zero;
            ground.GetComponent<Image>().raycastTarget = false;

            BuildChapterStatusScenery(backdrop, node);

            var shade = CreatePanel(parent, "ChapterStatusShade", new Color(0.035f, 0.022f, 0.014f, 0.20f));
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildChapterStatusScenery(RectTransform parent, ChapterMapNodeRecord node)
        {
            var type = node?.NodeType;
            if (type == "Village")
            {
                AddVillageBackdropBlock(parent, "ChapterStatusHouse", new Vector2(0.12f, 0.34f), new Vector2(0.36f, 0.70f), new Color(0.36f, 0.22f, 0.10f, 1f));
                AddVillageBackdropBlock(parent, "ChapterStatusRoof", new Vector2(0.09f, 0.68f), new Vector2(0.39f, 0.78f), new Color(0.58f, 0.36f, 0.14f, 1f));
                AddVillageBackdropBlock(parent, "ChapterStatusTable", new Vector2(0.58f, 0.24f), new Vector2(0.82f, 0.34f), new Color(0.46f, 0.28f, 0.10f, 1f));
                return;
            }

            if (type == "Dungeon")
            {
                AddVillageBackdropBlock(parent, "ChapterStatusTower", new Vector2(0.42f, 0.30f), new Vector2(0.62f, 0.78f), new Color(0.24f, 0.20f, 0.28f, 1f));
                AddVillageBackdropBlock(parent, "ChapterStatusGate", new Vector2(0.46f, 0.30f), new Vector2(0.58f, 0.54f), new Color(0.08f, 0.055f, 0.08f, 1f));
                AddVillageBackdropBlock(parent, "ChapterStatusTowerTop", new Vector2(0.38f, 0.74f), new Vector2(0.66f, 0.84f), new Color(0.44f, 0.34f, 0.18f, 1f));
                return;
            }

            AddVillageBackdropBlock(parent, "ChapterStatusTreesLeft", new Vector2(0.07f, 0.32f), new Vector2(0.18f, 0.72f), new Color(0.10f, 0.28f, 0.11f, 1f));
            AddVillageBackdropBlock(parent, "ChapterStatusTreesRight", new Vector2(0.78f, 0.30f), new Vector2(0.91f, 0.68f), new Color(0.09f, 0.24f, 0.10f, 1f));
            AddVillageBackdropBlock(parent, "ChapterStatusCampfire", new Vector2(0.47f, 0.20f), new Vector2(0.53f, 0.32f), AccentColor);
        }

        private void BuildPlaneChapterStatusActors(RectTransform parent, ChapterMapNodeRecord node)
        {
            BuildChapterDialogueStageAvatar(parent, "ChapterStatusPartyAvatar", Tr("TXT_UI_CHAPTER_PLAYER"), "summoner", AccentColor, new Vector2(0.24f, 0.34f), false);

            if (node != null && node.NodeType == "Village")
            {
                BuildChapterDialogueStageAvatar(parent, "ChapterStatusNpcAvatar", Tr("TXT_UI_CHAPTER_ELDER"), "team", new Color(0.76f, 0.54f, 0.24f, 1f), new Vector2(0.72f, 0.35f), true);
                return;
            }

            if (node != null && node.NodeType == "Wild")
            {
                BuildChapterStatusWildEnemies(parent, node);
                return;
            }

            if (node != null && node.NodeType == "Dungeon")
            {
                BuildChapterStatusIcon(parent, "tower_gate", new Vector2(0.72f, 0.38f), 96f, new Color(0.14f, 0.10f, 0.18f, 0.92f));
            }
        }

        private void BuildChapterStatusWildEnemies(RectTransform parent, ChapterMapNodeRecord node)
        {
            if (node == null || !runtime.Store.ChapterWildNodeById.TryGetValue(node.RefId, out var wildNode))
            {
                BuildChapterStatusIcon(parent, "battle", new Vector2(0.72f, 0.38f), 88f, new Color(0.18f, 0.09f, 0.055f, 0.92f));
                return;
            }

            var root = CreateContainer(parent, "ChapterStatusWildEnemies");
            root.anchorMin = new Vector2(0.58f, 0.24f);
            root.anchorMax = new Vector2(0.92f, 0.52f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var count = 0;
            if (runtime.Store.ChapterWildEnemyPoolsByPoolId.TryGetValue(wildNode.EnemyPoolId, out var pool))
            {
                foreach (var enemy in pool)
                {
                    if (enemy == null || count >= 3)
                    {
                        continue;
                    }

                    BuildChapterStatusEnemyIcon(root, wildNode);
                    count++;
                }
            }

            if (count <= 0)
            {
                BuildChapterStatusEnemyIcon(root, wildNode);
            }
        }

        private void BuildChapterStatusEnemyIcon(RectTransform parent, ChapterWildNodeRecord wildNode)
        {
            var icon = CreatePanel(parent, "ChapterStatusEnemyIcon", new Color(0.18f, 0.09f, 0.055f, 0.92f));
            SetLayout(icon, 86f, 86f, 0f, 0f);
            var image = icon.GetComponent<Image>();
            image.sprite = CreateCircleBorderSprite(64, 5);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            AddIconImage(icon, "battle", 52f);

            var level = AddOverlayText(icon, FormatChapterNodeLevelText(wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax), 18, FontStyle.Bold, AccentColor, TextAnchor.LowerCenter);
            level.rectTransform.anchorMin = new Vector2(0f, -0.02f);
            level.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            level.rectTransform.offsetMin = Vector2.zero;
            level.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(level);
        }

        private void BuildChapterStatusIcon(RectTransform parent, string iconKey, Vector2 anchor, float size, Color color)
        {
            var icon = CreatePanel(parent, "ChapterStatusIcon", color);
            icon.anchorMin = anchor;
            icon.anchorMax = anchor;
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.sizeDelta = new Vector2(size, size);
            var image = icon.GetComponent<Image>();
            image.sprite = CreateCircleBorderSprite(64, 5);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            AddIconImage(icon, iconKey, size * 0.62f);
        }

        private void BuildPlaneChapterStatusHud(RectTransform parent, ChapterOverview overview, ChapterMapNodeRecord node)
        {
            var banner = CreatePanel(parent, "ChapterStatusBanner", new Color(0.075f, 0.052f, 0.030f, 0.76f));
            banner.anchorMin = new Vector2(0.035f, 0.79f);
            banner.anchorMax = new Vector2(0.55f, 0.95f);
            banner.offsetMin = Vector2.zero;
            banner.offsetMax = Vector2.zero;
            ApplyBattleCardShape(banner, new Color(0.075f, 0.052f, 0.030f, 0.76f));

            var chapterName = runtime.Language.Get(overview.Chapter.NameTextId);
            var nodeName = node == null ? chapterName : runtime.Language.Get(node.NameTextId);
            var title = AddOverlayText(banner, node == null ? chapterName : chapterName + "-" + nodeName, 29, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0.06f, 0.12f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 22;
            title.resizeTextMaxSize = 29;
            AddTextOutline(title);

            var status = ResolveChapterStatusText(node);
            if (string.IsNullOrWhiteSpace(status))
            {
                return;
            }

            var text = AddOverlayText(parent, status, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            text.rectTransform.anchorMax = new Vector2(0.72f, 0.20f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(text);
        }

        private string ResolveChapterStatusText(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                return string.Empty;
            }

            if (node.NodeType == "Village")
            {
                return Tr("TXT_UI_CHAPTER_VILLAGE_DETAIL");
            }

            if (node.NodeType == "Wild")
            {
                return Tr("TXT_UI_CHAPTER_WILD_DETAIL");
            }

            if (node.NodeType == "Dungeon")
            {
                return Tr("TXT_UI_CHAPTER_DUNGEON_DETAIL");
            }

            return string.Empty;
        }

        private static Color ResolveChapterStatusSkyColor(ChapterMapNodeRecord node)
        {
            if (node != null && node.NodeType == "Dungeon")
            {
                return new Color(0.11f, 0.09f, 0.14f, 1f);
            }

            if (node != null && node.NodeType == "Village")
            {
                return new Color(0.29f, 0.19f, 0.10f, 1f);
            }

            return new Color(0.11f, 0.22f, 0.14f, 1f);
        }

        private static Color ResolveChapterStatusGroundColor(ChapterMapNodeRecord node)
        {
            if (node != null && node.NodeType == "Dungeon")
            {
                return new Color(0.12f, 0.095f, 0.11f, 1f);
            }

            if (node != null && node.NodeType == "Village")
            {
                return new Color(0.37f, 0.25f, 0.13f, 1f);
            }

            return new Color(0.16f, 0.21f, 0.10f, 1f);
        }

        private void BuildPlaneChapterDialogueField(RectTransform parent)
        {
            var presentation = chapterDialoguePresentation;
            if (presentation == null || presentation.Node == null)
            {
                return;
            }

            BuildPlaneVillageBackdrop(parent, presentation.Node);
            BuildPlaneChapterDialogueActors(parent, presentation);
            if (presentation.DialogueVisible)
            {
                BuildPlaneChapterDialogueBubbles(parent, presentation);
                BuildPlaneChapterDialogueActions(parent, presentation);
            }
        }

        private void BuildPlaneVillageBackdrop(RectTransform parent, ChapterMapNodeRecord node)
        {
            var backdrop = CreatePanel(parent, "ChapterDialogueVillageBackdrop", new Color(0.22f, 0.16f, 0.09f, 1f));
            Stretch(backdrop);
            backdrop.GetComponent<Image>().raycastTarget = false;

            var floor = CreatePanel(backdrop, "VillageFloor", new Color(0.34f, 0.25f, 0.14f, 1f));
            floor.anchorMin = new Vector2(0f, 0f);
            floor.anchorMax = new Vector2(1f, 0.34f);
            floor.offsetMin = Vector2.zero;
            floor.offsetMax = Vector2.zero;
            floor.GetComponent<Image>().raycastTarget = false;

            var wall = CreatePanel(backdrop, "VillageWall", new Color(0.28f, 0.19f, 0.10f, 1f));
            wall.anchorMin = new Vector2(0f, 0.34f);
            wall.anchorMax = new Vector2(1f, 1f);
            wall.offsetMin = Vector2.zero;
            wall.offsetMax = Vector2.zero;
            wall.GetComponent<Image>().raycastTarget = false;

            AddVillageBackdropBlock(wall, "VillageDoor", new Vector2(0.42f, 0.00f), new Vector2(0.58f, 0.62f), new Color(0.13f, 0.075f, 0.040f, 1f));
            AddVillageBackdropBlock(wall, "VillageWindowLeft", new Vector2(0.10f, 0.42f), new Vector2(0.25f, 0.72f), new Color(0.58f, 0.43f, 0.20f, 1f));
            AddVillageBackdropBlock(wall, "VillageWindowRight", new Vector2(0.75f, 0.42f), new Vector2(0.90f, 0.72f), new Color(0.58f, 0.43f, 0.20f, 1f));
            AddVillageBackdropBlock(wall, "VillageTable", new Vector2(0.30f, -0.02f), new Vector2(0.70f, 0.18f), new Color(0.48f, 0.31f, 0.12f, 1f));

            var shade = CreatePanel(parent, "ChapterDialogueShade", new Color(0.035f, 0.022f, 0.014f, 0.20f));
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = false;

            var title = AddOverlayText(parent, runtime.Language.Get(node.NameTextId), 31, FontStyle.Bold, AccentColor, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0.04f, 0.84f);
            title.rectTransform.anchorMax = new Vector2(0.42f, 0.96f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);
        }

        private RectTransform AddVillageBackdropBlock(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var block = CreatePanel(parent, name, color);
            block.anchorMin = min;
            block.anchorMax = max;
            block.offsetMin = Vector2.zero;
            block.offsetMax = Vector2.zero;
            block.GetComponent<Image>().raycastTarget = false;
            return block;
        }

        private void BuildPlaneChapterDialogueActors(RectTransform parent, ChapterDialoguePresentation presentation)
        {
            var progress = Mathf.Clamp01(presentation.EnterProgress);
            BuildChapterDialogueStageAvatar(parent, "PartyStageAvatar", Tr("TXT_UI_CHAPTER_PLAYER"), "summoner", AccentColor, new Vector2(Mathf.Lerp(0.14f, 0.24f, progress), 0.33f), false);
            BuildChapterDialogueStageAvatar(parent, "ElderStageAvatar", Tr("TXT_UI_CHAPTER_ELDER"), "team", new Color(0.76f, 0.54f, 0.24f, 1f), new Vector2(Mathf.Lerp(1.12f, 0.74f, progress), 0.36f), true);
        }

        private void BuildChapterDialogueStageAvatar(RectTransform parent, string name, string label, string iconKey, Color color, Vector2 anchor, bool faceLeft)
        {
            var root = CreatePanel(parent, name, new Color(0f, 0f, 0f, 0f));
            root.anchorMin = anchor;
            root.anchorMax = anchor;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(118f, 144f);
            root.GetComponent<Image>().raycastTarget = false;

            var shadow = CreatePanel(root, "Shadow", new Color(0.02f, 0.014f, 0.008f, 0.38f));
            shadow.anchorMin = new Vector2(0.18f, 0.00f);
            shadow.anchorMax = new Vector2(0.82f, 0.08f);
            shadow.offsetMin = Vector2.zero;
            shadow.offsetMax = Vector2.zero;
            shadow.GetComponent<Image>().raycastTarget = false;

            var avatar = CreatePanel(root, "Avatar", color);
            avatar.anchorMin = new Vector2(0.18f, 0.18f);
            avatar.anchorMax = new Vector2(0.82f, 0.70f);
            avatar.offsetMin = Vector2.zero;
            avatar.offsetMax = Vector2.zero;
            var image = avatar.GetComponent<Image>();
            image.sprite = CreateCircleBorderSprite(64, 5);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            if (iconKey == "summoner")
            {
                BuildSummonerStagePortrait(avatar, faceLeft);
            }
            else
            {
                var icon = AddIconImage(avatar, iconKey, 54f);
                if (icon != null && faceLeft)
                {
                    icon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                }
            }

            if (iconKey == "summoner")
            {
                BuildSummonerStagePartyBadge(root);
            }

            var text = AddOverlayText(root, label, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            text.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(text);
        }

        private void BuildSummonerStagePortrait(RectTransform parent, bool faceLeft)
        {
            var hood = CreatePanel(parent, "SummonerHood", new Color(0.20f, 0.10f, 0.055f, 1f));
            hood.anchorMin = new Vector2(0.22f, 0.48f);
            hood.anchorMax = new Vector2(0.78f, 0.84f);
            hood.offsetMin = Vector2.zero;
            hood.offsetMax = Vector2.zero;
            hood.GetComponent<Image>().raycastTarget = false;

            var face = CreatePanel(parent, "SummonerFace", new Color(0.88f, 0.70f, 0.46f, 1f));
            face.anchorMin = new Vector2(0.30f, 0.24f);
            face.anchorMax = new Vector2(0.70f, 0.60f);
            face.offsetMin = Vector2.zero;
            face.offsetMax = Vector2.zero;
            face.GetComponent<Image>().raycastTarget = false;

            var book = CreatePanel(parent, "SummonerContract", new Color(0.95f, 0.76f, 0.34f, 1f));
            book.anchorMin = faceLeft ? new Vector2(0.62f, 0.22f) : new Vector2(0.12f, 0.22f);
            book.anchorMax = faceLeft ? new Vector2(0.82f, 0.44f) : new Vector2(0.32f, 0.44f);
            book.offsetMin = Vector2.zero;
            book.offsetMax = Vector2.zero;
            book.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildSummonerStagePartyBadge(RectTransform parent)
        {
            var badge = CreatePanel(parent, "SummonerPartyBadge", new Color(0.045f, 0.028f, 0.016f, 0.94f));
            badge.anchorMin = new Vector2(0.58f, 0.14f);
            badge.anchorMax = new Vector2(1.00f, 0.30f);
            badge.offsetMin = Vector2.zero;
            badge.offsetMax = Vector2.zero;
            AddUiStorageSlotFrame(badge, 0.32f);
            badge.GetComponent<Image>().raycastTarget = false;

            var count = ResolveDeployedPartyCount();
            for (var index = 0; index < 5; index++)
            {
                var dot = CreatePanel(badge, "SummonerPartyDot" + index, index < count ? AccentColor : new Color(0.26f, 0.18f, 0.10f, 1f));
                dot.anchorMin = new Vector2(0.08f + index * 0.18f, 0.22f);
                dot.anchorMax = new Vector2(0.20f + index * 0.18f, 0.78f);
                dot.offsetMin = Vector2.zero;
                dot.offsetMax = Vector2.zero;
                dot.GetComponent<Image>().raycastTarget = false;
            }
        }

        private void BuildPlaneChapterDialogueBubbles(RectTransform parent, ChapterDialoguePresentation presentation)
        {
            var line = ResolveCurrentChapterDialogueLine(presentation);
            var text = line.Line ?? string.Empty;
            var visibleChars = Mathf.Clamp(presentation.TypewriterVisibleChars, 0, text.Length);
            var visibleText = text.Substring(0, visibleChars);
            var isParty = line.Speaker == Tr("TXT_UI_CHAPTER_PLAYER");
            var min = isParty ? new Vector2(0.30f, 0.20f) : new Vector2(0.06f, 0.50f);
            var max = isParty ? new Vector2(0.94f, 0.48f) : new Vector2(0.76f, 0.78f);

            BuildPlaneChapterDialogueBubble(parent, line.Speaker, visibleText, min, max);
        }

        private void BuildPlaneChapterDialogueBubble(RectTransform parent, string speakerName, string line, Vector2 min, Vector2 max)
        {
            var bubble = CreatePanel(parent, "ChapterStageDialogueBubble", new Color(0.035f, 0.024f, 0.014f, 0.88f));
            bubble.anchorMin = min;
            bubble.anchorMax = max;
            bubble.offsetMin = Vector2.zero;
            bubble.offsetMax = Vector2.zero;
            ApplyBattleCardShape(bubble, new Color(0.035f, 0.024f, 0.014f, 0.88f));

            var name = AddOverlayText(bubble, speakerName, 25, FontStyle.Bold, AccentColor, TextAnchor.UpperLeft);
            name.rectTransform.anchorMin = new Vector2(0.05f, 0.62f);
            name.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            name.rectTransform.offsetMin = Vector2.zero;
            name.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(name);

            var body = AddOverlayText(bubble, line, 23, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.rectTransform.anchorMin = new Vector2(0.05f, 0.10f);
            body.rectTransform.anchorMax = new Vector2(0.95f, 0.58f);
            body.rectTransform.offsetMin = Vector2.zero;
            body.rectTransform.offsetMax = Vector2.zero;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.lineSpacing = 1.28f;
            AddTextOutline(body);
        }

        private void BuildPlaneChapterDialogueActions(RectTransform parent, ChapterDialoguePresentation presentation)
        {
            var actions = CreateContainer(parent, "ChapterStageDialogueActions");
            actions.anchorMin = new Vector2(0.10f, 0.04f);
            actions.anchorMax = new Vector2(0.90f, 0.16f);
            actions.offsetMin = Vector2.zero;
            actions.offsetMax = Vector2.zero;
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            CreateCompactTextButton(actions, Tr("TXT_UI_CHAPTER_CLOSE"), -1f, 58f, CardColor, delegate
            {
                FinishChapterDialoguePresentation(false);
            });

            CreateCompactTextButton(actions, Tr("TXT_UI_CHAPTER_DIALOG_CONTINUE"), -1f, 58f, AccentColor, delegate
            {
                AdvanceChapterDialoguePresentation(true);
            });
        }

        private void BuildPlaneTeamStatusBackdrop(RectTransform parent)
        {
            if (!HasChapterWorldMap() || runtime == null)
            {
                return;
            }

            var overview = runtime.GetCurrentChapterOverview();
            if (overview?.Chapter == null)
            {
                return;
            }

            var banner = CreatePanel(parent, "TeamStatusLocationBanner", new Color(0.075f, 0.052f, 0.030f, 0.72f));
            banner.anchorMin = new Vector2(0.035f, 0.80f);
            banner.anchorMax = new Vector2(0.50f, 0.94f);
            banner.offsetMin = Vector2.zero;
            banner.offsetMax = Vector2.zero;
            ApplyBattleCardShape(banner, new Color(0.075f, 0.052f, 0.030f, 0.72f));

            var title = AddOverlayText(banner, runtime.Language.Get(overview.Chapter.NameTextId), 29, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);

            var party = CreatePanel(parent, "TeamStatusPartyAvatar", new Color(0.10f, 0.055f, 0.030f, 0.92f));
            party.anchorMin = new Vector2(0.075f, 0.57f);
            party.anchorMax = new Vector2(0.075f, 0.57f);
            party.pivot = new Vector2(0.5f, 0.5f);
            party.sizeDelta = new Vector2(78f, 78f);
            var image = party.GetComponent<Image>();
            image.sprite = CreateCircleBorderSprite(64, 5);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            AddIconImage(party, "team", 56f);
        }

        private void BuildPlaneClimbRoute(RectTransform parent, TowerStageRecord stage)
        {
            // The forest top HUD carries climb state text; keep the field itself clear for unit motion.
        }

        private RectTransform BuildPlaneBattleHud(RectTransform parent, bool battleMode)
        {
            var root = CreatePanel(parent, battleMode ? "PlaneBattleEnemyHud" : "PlaneClimbHud", TransparentColor);
            root.anchorMin = PlaneBattleHudAnchorMin;
            root.anchorMax = PlaneBattleHudAnchorMax;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.GetComponent<Image>().raycastTarget = false;

            planeBattleHudRoot = root;
            return root;
        }

        private void BuildPlaneBattleRuntimeHud(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            planeBattleHudText = AddOverlayText(parent, string.Empty, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            planeBattleHudText.rectTransform.anchorMin = new Vector2(0.035f, 0.16f);
            planeBattleHudText.rectTransform.anchorMax = new Vector2(0.965f, 0.86f);
            planeBattleHudText.rectTransform.offsetMin = Vector2.zero;
            planeBattleHudText.rectTransform.offsetMax = Vector2.zero;
            planeBattleHudText.horizontalOverflow = HorizontalWrapMode.Wrap;
            planeBattleHudText.verticalOverflow = VerticalWrapMode.Truncate;
            planeBattleHudText.raycastTarget = false;
            AddTextOutline(planeBattleHudText);
            planeBattleHudDefaultText = string.Empty;
        }

        private void BuildPlaneClimbHud(RectTransform parent, TowerStageRecord stage)
        {
            if (parent == null)
            {
                return;
            }

            planeBattleHudText = AddOverlayText(parent, string.Empty, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            planeBattleHudText.rectTransform.anchorMin = new Vector2(0.035f, 0.12f);
            planeBattleHudText.rectTransform.anchorMax = new Vector2(0.965f, 0.86f);
            planeBattleHudText.rectTransform.offsetMin = Vector2.zero;
            planeBattleHudText.rectTransform.offsetMax = Vector2.zero;
            planeBattleHudText.horizontalOverflow = HorizontalWrapMode.Wrap;
            planeBattleHudText.verticalOverflow = VerticalWrapMode.Truncate;
            planeBattleHudText.raycastTarget = false;
            AddTextOutline(planeBattleHudText);
            planeBattleHudDefaultText = string.Empty;
        }

        private void BuildTowerClimbView(RectTransform parent, TowerStageRecord stage)
        {
            var state = runtime.State;
            var required = Math.Max(1, TowerStageRoute.GetSubStageCount(stage.StageId));
            var progress = Mathf.Clamp(state.StageProgress, 0, required);
            var canBoss = runtime.CanChallengeBoss();

            var frame = CreatePanel(parent, "TowerClimbView", new Color(0.12f, 0.085f, 0.055f, 1f));
            Stretch(frame);

            var title = AddOverlayText(frame, GetStageDisplayTitle(stage), 38, FontStyle.Bold, AccentColor, TextAnchor.UpperCenter);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.88f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.98f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var subtitle = AddOverlayText(frame, canBoss ? Tr("TXT_UI_GATE_READY") : Tr("TXT_UI_CLIMBING"), 28, FontStyle.Bold, canBoss ? new Color(1f, 0.25f, 0.18f, 1f) : MutedTextColor, TextAnchor.UpperCenter);
            subtitle.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            subtitle.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
            subtitle.rectTransform.offsetMin = Vector2.zero;
            subtitle.rectTransform.offsetMax = Vector2.zero;

            var corridor = CreatePanel(frame, "TowerFirstPersonCorridor", new Color(0.08f, 0.055f, 0.035f, 1f));
            corridor.anchorMin = new Vector2(0.08f, 0.10f);
            corridor.anchorMax = new Vector2(0.92f, 0.80f);
            corridor.offsetMin = Vector2.zero;
            corridor.offsetMax = Vector2.zero;

            BuildTowerCorridorFrame(corridor, 0, new Color(0.22f, 0.15f, 0.085f, 1f));
            BuildTowerCorridorFrame(corridor, 1, new Color(0.18f, 0.12f, 0.07f, 1f));
            BuildTowerCorridorFrame(corridor, 2, new Color(0.14f, 0.09f, 0.055f, 1f));
            BuildTowerCorridorFrame(corridor, 3, new Color(0.10f, 0.065f, 0.04f, 1f));

            var gate = CreatePanel(corridor, "BossGate", canBoss ? new Color(0.64f, 0.08f, 0.05f, 1f) : new Color(0.28f, 0.19f, 0.12f, 1f));
            gate.anchorMin = new Vector2(0.39f, 0.44f);
            gate.anchorMax = new Vector2(0.61f, 0.70f);
            gate.offsetMin = Vector2.zero;
            gate.offsetMax = Vector2.zero;
            AddOverlayText(gate, canBoss ? Tr("TXT_UI_BOSS_GATE_READY") : Tr("TXT_UI_BOSS_GATE_LOCKED"), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);

            BuildTowerCorridorProgress(corridor, progress, required, canBoss);
        }

        private void BuildTowerCorridorFrame(RectTransform parent, int index, Color color)
        {
            var inset = 0.05f + index * 0.105f;
            var frame = CreatePanel(parent, "CorridorFrame" + index, color);
            frame.anchorMin = new Vector2(inset, inset * 0.72f);
            frame.anchorMax = new Vector2(1f - inset, 1f - inset * 0.72f);
            frame.offsetMin = Vector2.zero;
            frame.offsetMax = Vector2.zero;
        }

        private void BuildTowerCorridorProgress(RectTransform parent, int progress, int required, bool canBoss)
        {
            var row = CreatePanel(parent, "CorridorProgress", new Color(0.06f, 0.04f, 0.025f, 0.82f));
            row.anchorMin = new Vector2(0.08f, 0.04f);
            row.anchorMax = new Vector2(0.92f, 0.15f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            for (var i = 1; i <= required; i++)
            {
                var node = CreatePanel(row, "CorridorNode" + i, i <= progress ? AccentColor : EmptyCardColor);
                SetLayout(node, -1f, 44f, 1f, 0f);
            }

            var text = AddOverlayText(parent, canBoss ? Tr("TXT_UI_AT_GATE") : progress + "/" + required, 28, FontStyle.Bold, canBoss ? AccentColor : TextColor, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(0.38f, 0.16f);
            text.rectTransform.anchorMax = new Vector2(0.62f, 0.24f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildPlaneBattlefield(RectTransform parent)
        {
            battleDefeatFadeOverlay = null;
            var field = CreatePanel(parent, "PlaneFieldFrame", new Color(0.09f, 0.065f, 0.04f, 1f));
            Stretch(field);

            BuildPlaneBattleBackdrop(field);
            BuildPlaneEmptyClickCatcher(field);
            var hudRoot = BuildPlaneBattleHud(field, true);
            BuildPlaneBattleRuntimeHud(hudRoot);

            var units = new List<BattleDisplayUnit>();
            units.AddRange(GetDisplayUnits(BattleSide.Enemy));
            units.AddRange(GetDisplayUnits(BattleSide.Player));
            RectTransform prominentEnemyBarRoot;
            var prominentEnemyBars = BuildPlaneProminentEnemyBars(field, units, out prominentEnemyBarRoot);
            units.Sort(delegate (BattleDisplayUnit left, BattleDisplayUnit right)
            {
                return PlaneBattleUnitAnchor(right).y.CompareTo(PlaneBattleUnitAnchor(left).y);
            });

            foreach (var unit in units)
            {
                if (unit.Empty || unit.CurrentHp <= 0 && !HasStayOnFieldAfterDeathSkill(unit.UnitId, unit.Side))
                {
                    continue;
                }

                prominentEnemyBars.TryGetValue(unit.UnitId, out var prominentBar);
                BuildPlaneBattleUnit(field, unit, prominentBar);
            }

            BuildBattleDefeatFadeOverlay(field);
            if (prominentEnemyBarRoot != null)
            {
                prominentEnemyBarRoot.SetAsLastSibling();
            }

            if (planeBattleHudRoot != null)
            {
                planeBattleHudRoot.SetAsLastSibling();
            }
        }

        private void BuildPlaneEmptyClickCatcher(RectTransform parent)
        {
            var catcher = CreatePanel(parent, "PlaneEmptyClickCatcher", TransparentColor);
            Stretch(catcher);
            AddCardButton(catcher, HideBattleCharacterDetailPanelIfVisible);
        }

        private void HideBattleCharacterDetailPanelIfVisible()
        {
            if (string.IsNullOrWhiteSpace(selectedBattleDetailUnitId) && battleCharacterDetailPanel == null)
            {
                return;
            }

            HideBattleCharacterDetailPanel();
        }

        private void BuildBattleDefeatFadeOverlay(RectTransform parent)
        {
            battleDefeatFadeOverlay = CreatePanel(parent, "BattleDefeatFadeOverlay", new Color(0f, 0f, 0f, 0f));
            battleDefeatFadeOverlay.anchorMin = Vector2.zero;
            battleDefeatFadeOverlay.anchorMax = Vector2.one;
            battleDefeatFadeOverlay.offsetMin = Vector2.zero;
            battleDefeatFadeOverlay.offsetMax = Vector2.zero;
            var image = battleDefeatFadeOverlay.GetComponent<Image>();
            image.raycastTarget = false;
            battleDefeatFadeOverlay.SetAsLastSibling();
        }

        private Dictionary<string, PlaneBattleBarRefs> BuildPlaneProminentEnemyBars(RectTransform parent, List<BattleDisplayUnit> units, out RectTransform root)
        {
            var result = new Dictionary<string, PlaneBattleBarRefs>(StringComparer.Ordinal);
            root = null;
            var prominentUnits = new List<BattleDisplayUnit>();
            foreach (var unit in units)
            {
                if (IsProminentEnemyUnit(unit) && unit.CurrentHp > 0)
                {
                    prominentUnits.Add(unit);
                }
            }

            if (prominentUnits.Count == 0)
            {
                return result;
            }

            prominentUnits.Sort(delegate (BattleDisplayUnit left, BattleDisplayUnit right)
            {
                var typeCompare = ProminentEnemyTypeRank(right).CompareTo(ProminentEnemyTypeRank(left));
                return typeCompare != 0 ? typeCompare : left.Column.CompareTo(right.Column);
            });

            root = CreateContainer(parent, "ProminentEnemyBars");
            root.anchorMin = new Vector2(0.52f, ProminentEnemyBarAnchorMinY);
            root.anchorMax = new Vector2(0.96f, ProminentEnemyBarAnchorMaxY);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            foreach (var unit in prominentUnits)
            {
                result[unit.UnitId] = BuildPlaneProminentEnemyBar(root, unit);
            }

            return result;
        }

        private PlaneBattleBarRefs BuildPlaneProminentEnemyBar(RectTransform parent, BattleDisplayUnit unit)
        {
            var segment = CreatePanel(parent, "ProminentEnemyBar_" + unit.UnitId, TransparentColor);
            SetLayout(segment, -1f, -1f, 1f, 1f);

            var hpBack = CreatePanel(segment, "ProminentHpBack", new Color(0.035f, 0.025f, 0.018f, 0.94f));
            hpBack.GetComponent<Image>().raycastTarget = false;
            hpBack.anchorMin = new Vector2(0.25f, 0.50f);
            hpBack.anchorMax = new Vector2(0.96f, 0.72f);
            hpBack.offsetMin = Vector2.zero;
            hpBack.offsetMax = Vector2.zero;
            var hpOutline = hpBack.gameObject.AddComponent<Outline>();
            hpOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            hpOutline.effectDistance = new Vector2(2f, -2f);

            var fillColor = new Color(0.58f, 0.16f, 0.13f, 1f);
            var delayFill = CreatePanel(hpBack, "ProminentHpDelay", fillColor);
            delayFill.GetComponent<Image>().raycastTarget = false;
            Stretch(delayFill);
            delayFill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            var fill = CreatePanel(hpBack, "ProminentHpFill", fillColor);
            fill.GetComponent<Image>().raycastTarget = false;
            Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            var gaugeBack = CreatePanel(segment, "ProminentGaugeBack", new Color(0.02f, 0.018f, 0.014f, 0.88f));
            gaugeBack.GetComponent<Image>().raycastTarget = false;
            gaugeBack.anchorMin = new Vector2(0.25f, 0.40f);
            gaugeBack.anchorMax = new Vector2(0.96f, 0.47f);
            gaugeBack.offsetMin = Vector2.zero;
            gaugeBack.offsetMax = Vector2.zero;

            var gaugeFill = CreatePanel(gaugeBack, "ProminentGaugeFill", new Color(1f, 0.78f, 0.18f, 1f));
            gaugeFill.GetComponent<Image>().raycastTarget = false;
            Stretch(gaugeFill);
            gaugeFill.anchorMax = new Vector2(Mathf.Clamp01(unit.ActionGaugeRatio), 1f);

            var badgeHost = CreateContainer(segment, "ProminentBadgeHost");
            badgeHost.anchorMin = new Vector2(0.18f, 0.55f);
            badgeHost.anchorMax = new Vector2(0.18f, 0.55f);
            badgeHost.pivot = new Vector2(0.5f, 0.5f);
            badgeHost.sizeDelta = new Vector2(76f, 76f);
            badgeHost.anchoredPosition = Vector2.zero;
            BuildPlaneLevelBadge(badgeHost, unit, 0.5f, 0.5f, 66f, 24);
            badgeHost.SetAsLastSibling();

            return new PlaneBattleBarRefs
            {
                Root = segment,
                HpBarRoot = hpBack,
                Fill = fill,
                DelayFill = delayFill,
                ActionGaugeFill = gaugeFill,
                HpText = null,
                StatusBar = BuildPlaneStatusBarBelow(segment),
            };
        }

        private void BuildPlaneBattleBackdrop(RectTransform parent)
        {
            var backgroundSprite = GetPlaneBattleBackgroundSprite();
            if (backgroundSprite != null)
            {
                var background = CreatePanel(parent, "PlaneForestBackground", Color.white);
                background.anchorMin = new Vector2(0f, 0f);
                background.anchorMax = new Vector2(1f, 1f);
                background.offsetMin = new Vector2(-PlaneBattleBackgroundScrollPadding, -PlaneBattleBackgroundBottomOverscan);
                background.offsetMax = new Vector2(PlaneBattleBackgroundScrollPadding, PlaneBattleBackgroundTopOverscan);
                var backgroundImage = background.GetComponent<Image>();
                backgroundImage.sprite = backgroundSprite;
                backgroundImage.type = Image.Type.Simple;
                backgroundImage.preserveAspect = true;
                planeBattleBackgroundLayers.Add(background);
                return;
            }

            var floor = CreatePanel(parent, "PlaneFloor", new Color(0.18f, 0.125f, 0.075f, 1f));
            floor.anchorMin = new Vector2(0.04f, 0.06f);
            floor.anchorMax = new Vector2(0.96f, 0.94f);
            floor.offsetMin = Vector2.zero;
            floor.offsetMax = Vector2.zero;
        }

        private Sprite GetPlaneBattleBackgroundSprite()
        {
            if (planeBattleBackgroundSprite != null)
            {
                return planeBattleBackgroundSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/BattleBackgrounds/battle_bg_forest");
            if (texture == null)
            {
                return null;
            }

            planeBattleBackgroundSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return planeBattleBackgroundSprite;
        }

        private void BuildPlaneBattleUnit(RectTransform parent, BattleDisplayUnit unit, PlaneBattleBarRefs externalBars = null)
        {
            var root = CreatePanel(parent, unit.UnitId, TransparentColor);
            var character = unit == null ? null : FindBattleUnit(unit.UnitId, unit.Side);
            if (unit != null && unit.Side == BattleSide.Player && character != null)
            {
                root.name = "BattleCharacter_" + SanitizeRectName(character.ModelId);
                tutorialBattleCharacterRectByModelId[character.ModelId] = root;
            }

            UseCenterScalePivot(root);
            var anchor = PlaneBattleUnitAnchor(unit);
            root.anchorMin = anchor;
            root.anchorMax = anchor;
            root.sizeDelta = new Vector2(PlaneBattleUnitWidth, PlaneBattleUnitHeight);
            root.anchoredPosition = new Vector2(0f, PlaneBattleUnitVerticalOffset);

            AddCardButton(root, delegate
            {
                ShowBattleCharacterDetail(unit);
            });

            var pawn = CreateContainer(root, "Pawn");
            pawn.anchorMin = new Vector2(0.08f, 0.02f);
            pawn.anchorMax = new Vector2(0.92f, 0.88f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            pawn.localScale = PlaneBattlePawnFacingScale(unit) * ResolvePlaneBattlePawnScale(unit);
            if (IsProminentEnemyUnit(unit))
            {
                pawn.anchoredPosition = new Vector2(0f, ProminentEnemyPawnVisualCenterLift);
            }

            if (!BuildSpriteBattlePawn(pawn, unit))
            {
                BuildPlanePawnShadow(pawn, unit);
                BuildProceduralBattlePawn(pawn, unit);
            }

            BuildBattlePawnBounds(pawn);

            var showOverheadBars = !IsProminentEnemyUnit(unit);
            var overhead = showOverheadBars ? BuildPlaneOverheadUi(root) : null;

            var statusBar = externalBars != null ? externalBars.StatusBar : showOverheadBars ? BuildPlaneStatusBar(overhead) : null;
            RectTransform fill;
            RectTransform delayFill;
            RectTransform actionGaugeFill;
            RectTransform hpBarRoot;
            Text hpText;
            if (externalBars != null)
            {
                hpBarRoot = externalBars.HpBarRoot;
                fill = externalBars.Fill;
                delayFill = externalBars.DelayFill;
                actionGaugeFill = externalBars.ActionGaugeFill;
                hpText = externalBars.HpText;
            }
            else if (showOverheadBars)
            {
                BuildBattleOverheadBounds(overhead);
                BuildPlaneHpBars(overhead, unit, out fill, out delayFill, out hpText, out actionGaugeFill, out hpBarRoot);
                BuildPlaneLevelBadge(overhead, unit, 0.36f, 0.21f, 42f, 18);
            }
            else
            {
                hpBarRoot = null;
                fill = null;
                delayFill = null;
                actionGaugeFill = null;
                hpText = null;
            }

            battleUnitViews[unit.UnitId] = new BattleUnitView
            {
                UnitId = unit.UnitId,
                Root = root,
                AnimationRoot = pawn,
                Body = pawn,
                RootImage = null,
                BaseColor = unit.Side == BattleSide.Player ? CardColor : new Color(0.28f, 0.12f, 0.12f, 1f),
                Side = unit.Side,
                Row = unit.Row,
                IsBattlePawn = true,
                RestingAnimationPosition = pawn.anchoredPosition,
                RestingAnimationScale = pawn.localScale,
                MotionFollowerRoot = externalBars == null ? root : null,
                StatusBar = statusBar,
                ExternalBarRoot = externalBars == null ? null : externalBars.Root,
                HpBarRoot = hpBarRoot,
                Fill = fill,
                DelayFill = delayFill,
                ActionGaugeFill = actionGaugeFill,
                HpText = hpText,
                MaxHp = unit.MaxHp,
                CurrentHp = unit.CurrentHp,
            };
        }

        private static Vector3 PlaneBattlePawnFacingScale(BattleDisplayUnit unit)
        {
            return unit != null && unit.Side == BattleSide.Enemy
                ? new Vector3(-1f, 1f, 1f)
                : Vector3.one;
        }

        private static float ResolvePlaneBattlePawnScale(BattleDisplayUnit unit)
        {
            return IsProminentEnemyUnit(unit) ? ProminentEnemyPawnScale : 1f;
        }

        private void BuildBattlePawnBounds(RectTransform pawn)
        {
            if (!ShowBattlePawnBounds || pawn == null)
            {
                return;
            }

            var border = CreatePanel(pawn, "PawnDebugBounds", TransparentColor);
            Stretch(border);
            var image = border.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(0.2f, 0.95f, 1f, 0.88f);
            image.raycastTarget = false;
            border.SetAsLastSibling();
        }

        private void BuildBattleHpBarBounds(RectTransform hpBack)
        {
            BuildDebugBounds(hpBack, "HpBarDebugBounds", new Color(1f, 0f, 0f, 1f), -5f);
        }

        private void BuildBattleOverheadBounds(RectTransform overhead)
        {
            if (!ShowBattleHpBarBounds)
            {
                return;
            }

            BuildDebugBounds(overhead, "OverheadDebugBounds", new Color(0.3f, 1f, 0.1f, 1f), 0f);
        }

        private void BuildDebugBounds(RectTransform parent, string name, Color color, float outset)
        {
            if (parent == null)
            {
                return;
            }

            var border = CreateContainer(parent, name);
            Stretch(border);
            SetOffset(border, outset, outset, -outset, -outset);
            var image = border.gameObject.AddComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;

            var outline = border.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(2f, -2f);
            border.SetAsLastSibling();
        }

        private static Vector2 PlaneBattleUnitAnchor(BattleDisplayUnit unit)
        {
            return unit == null
                ? new Vector2((PlaneBattlePlayerSideMinX + PlaneBattlePlayerSideMaxX) * 0.5f, PlaneBattleMiddleLaneAnchorY)
                : PlaneBattleUnitAnchor(unit.Side, unit.Row, unit.Column);
        }

        private static Vector2 PlaneBattleUnitAnchor(BattleSide side, string row, int column)
        {
            var laneIndex = Mathf.Clamp(column, 1, 3) - 1;
            var front = row == RuntimeGameRules.RowFront || row == "Front";
            var sideMin = side == BattleSide.Player ? PlaneBattlePlayerSideMinX : PlaneBattleEnemySideMinX;
            var sideMax = side == BattleSide.Player ? PlaneBattlePlayerSideMaxX : PlaneBattleEnemySideMaxX;
            var sideCenter = (sideMin + sideMax) * 0.5f;
            var rowOffset = (sideMax - sideMin) * 0.24f;
            if (side == BattleSide.Player)
            {
                return new Vector2(sideCenter + (front ? rowOffset : -rowOffset), PlaneBattleLaneY(laneIndex));
            }

            return new Vector2(sideCenter + (front ? -rowOffset : rowOffset), PlaneBattleLaneY(laneIndex));
        }

        private static float PlaneBattleLaneY(int laneIndex)
        {
            return laneIndex == 0 ? PlaneBattleTopLaneAnchorY : laneIndex == 1 ? PlaneBattleMiddleLaneAnchorY : PlaneBattleBottomLaneAnchorY;
        }

        private static bool IsProminentEnemyUnit(BattleDisplayUnit unit)
        {
            return unit != null
                && unit.Side == BattleSide.Enemy
                && (unit.EnemyType == "首领" || unit.EnemyType == "精英");
        }

        private static int ProminentEnemyTypeRank(BattleDisplayUnit unit)
        {
            return unit != null && unit.EnemyType == "首领" ? 2 : unit != null && unit.EnemyType == "精英" ? 1 : 0;
        }

        private void BuildProceduralBattlePawn(RectTransform parent, BattleDisplayUnit unit)
        {
            var element = ElementIconColor(unit.Element);
            var dark = new Color(element.r * 0.45f, element.g * 0.45f, element.b * 0.45f, 1f);
            var trim = unit.Side == BattleSide.Player ? new Color(0.95f, 0.76f, 0.36f, 1f) : new Color(0.95f, 0.26f, 0.18f, 1f);

            BuildPawnPart(parent, "BackLeg", new Vector2(0.44f, 0.02f), new Vector2(0.58f, 0.34f), dark, -8f);
            BuildPawnPart(parent, "FrontLeg", new Vector2(0.58f, 0.02f), new Vector2(0.72f, 0.36f), element, 8f);
            BuildPawnPart(parent, "Body", new Vector2(0.34f, 0.32f), new Vector2(0.74f, 0.70f), element, -4f);
            BuildPawnPart(parent, "Chest", new Vector2(0.42f, 0.46f), new Vector2(0.80f, 0.64f), trim, -4f);
            BuildPawnPart(parent, "BackArm", new Vector2(0.22f, 0.36f), new Vector2(0.46f, 0.52f), dark, 18f);
            BuildPawnPart(parent, "FrontArm", new Vector2(0.66f, 0.36f), new Vector2(0.92f, 0.52f), element, -22f);
            BuildPawnPart(parent, "Head", new Vector2(0.42f, 0.66f), new Vector2(0.68f, 0.88f), new Color(0.96f, 0.74f, 0.56f, 1f), 0f);
            BuildPawnPart(parent, "Hair", new Vector2(0.40f, 0.78f), new Vector2(0.70f, 0.96f), dark, -5f);

            if (unit.Profession == "Defense")
            {
                BuildPawnPart(parent, "Shield", new Vector2(0.08f, 0.32f), new Vector2(0.36f, 0.62f), trim, 8f);
            }
            else if (unit.Profession == "Support")
            {
                BuildPawnPart(parent, "Charm", new Vector2(0.76f, 0.52f), new Vector2(0.96f, 0.74f), new Color(0.55f, 0.95f, 1f, 1f), -18f);
            }
            else
            {
                BuildPawnPart(parent, "Blade", new Vector2(0.78f, 0.42f), new Vector2(1.02f, 0.86f), new Color(0.88f, 0.90f, 0.92f, 1f), -26f);
            }
        }

        private void BuildPlanePawnShadow(RectTransform parent, BattleDisplayUnit unit)
        {
            BuildPlanePawnEllipseShadow(parent, unit, CharacterRosterFloorAnchorY, 1f);
        }

        private void BuildPlanePawnEllipseShadow(RectTransform parent, BattleDisplayUnit unit, float bottomAnchorY, float widthScale, float alphaScale = 1f)
        {
            var prominent = IsProminentEnemyUnit(unit);
            var typeScale = prominent ? 1.36f : 1.18f;
            var height = 34f * typeScale;
            var shadow = CreateContainer(parent, "PawnGroundShadow");
            shadow.anchorMin = new Vector2(0.5f, bottomAnchorY);
            shadow.anchorMax = new Vector2(0.5f, bottomAnchorY);
            shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(176f * typeScale * widthScale, height);
            shadow.anchoredPosition = new Vector2(0f, -height * 0.10f);

            var image = shadow.gameObject.AddComponent<Image>();
            image.sprite = GetPlanePawnShadowSprite();
            image.color = new Color(0f, 0f, 0f, (prominent ? 0.76f : 0.68f) * alphaScale);
            image.raycastTarget = false;
        }

        private Sprite GetPlanePawnShadowSprite()
        {
            if (planePawnShadowSprite == null)
            {
                planePawnShadowSprite = GameUiSpriteFactory.CreateSoftCircleSprite();
            }

            return planePawnShadowSprite;
        }

        private bool BuildSpriteBattlePawn(RectTransform parent, BattleDisplayUnit unit)
        {
            return BuildSpriteBattlePawn(parent, unit, PlaneBattleSpriteSize, CharacterRosterPawnBottomAnchorY, true);
        }

        private bool BuildSpriteBattlePawn(RectTransform parent, BattleDisplayUnit unit, float spriteSize, float bottomAnchorY)
        {
            return BuildSpriteBattlePawn(parent, unit, spriteSize, bottomAnchorY, false);
        }

        private bool BuildSpriteBattlePawn(RectTransform parent, BattleDisplayUnit unit, float spriteSize, float bottomAnchorY, bool showGroundShadow)
        {
            var sprite = LoadBattlePawnSprite(unit);
            if (sprite == null)
            {
                return false;
            }

            if (showGroundShadow)
            {
                BuildPlanePawnEllipseShadow(
                    parent,
                    unit,
                    bottomAnchorY + CharacterRosterPawnToFloorAnchorDeltaY + ResolveBattleShadowAnchorYOffset(unit),
                    1f);
            }

            var imageRoot = CreateContainer(parent, "SpritePawn");
            imageRoot.anchorMin = new Vector2(0.5f, bottomAnchorY);
            imageRoot.anchorMax = new Vector2(0.5f, bottomAnchorY);
            imageRoot.pivot = new Vector2(0.5f, 0f);
            imageRoot.sizeDelta = new Vector2(spriteSize, spriteSize);
            imageRoot.anchoredPosition = Vector2.zero;

            var image = imageRoot.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return true;
        }

        private float ResolveBattleShadowAnchorYOffset(BattleDisplayUnit unit)
        {
            var modelId = unit == null ? string.Empty : unit.ModelId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(modelId)
                && runtime != null
                && runtime.Store != null
                && runtime.Store.CharacterModelById.TryGetValue(modelId, out var model)
                && Math.Abs(model.ShadowAnchorY) > 0.0001f)
            {
                return model.ShadowAnchorY;
            }

            return 0f;
        }

        private Sprite LoadBattlePawnSprite(BattleDisplayUnit unit)
        {
            var character = unit == null ? null : FindBattleUnit(unit.UnitId, unit.Side);
            var modelId = character == null ? unit == null ? "" : unit.ModelId : character.ModelId;
            if (string.IsNullOrWhiteSpace(modelId))
            {
                return null;
            }

            if (battlePawnSprites.TryGetValue(modelId, out var cached))
            {
                return cached;
            }

            var texture = LoadBattlePawnTexture(modelId);
            if (texture == null)
            {
                return null;
            }

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0f), 100f);
            battlePawnSprites[modelId] = sprite;
            return sprite;
        }

        private static Texture2D LoadBattlePawnTexture(string modelId)
        {
            var texture = Resources.Load<Texture2D>("UI/BattleSprites/" + modelId);
            if (texture != null)
            {
                return texture;
            }

            var aliasModelId = ResolveBattlePawnSpriteAlias(modelId);
            return string.Equals(aliasModelId, modelId, StringComparison.Ordinal)
                ? null
                : Resources.Load<Texture2D>("UI/BattleSprites/" + aliasModelId);
        }

        private static string ResolveBattlePawnSpriteAlias(string modelId)
        {
            if (string.IsNullOrWhiteSpace(modelId))
            {
                return modelId;
            }

            if (modelId.EndsWith("_sniper_mk_i", StringComparison.Ordinal))
            {
                return modelId.Substring(0, modelId.Length - "_sniper_mk_i".Length) + "_sniper_mki";
            }

            if (modelId.EndsWith("_dr_plasma", StringComparison.Ordinal))
            {
                return modelId + "_dr";
            }

            if (modelId.EndsWith("_robo", StringComparison.Ordinal))
            {
                return modelId + "_robo";
            }

            return modelId;
        }

        private RectTransform BuildPawnPart(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, float angle)
        {
            var part = CreatePanel(parent, name, color);
            part.anchorMin = anchorMin;
            part.anchorMax = anchorMax;
            part.offsetMin = Vector2.zero;
            part.offsetMax = Vector2.zero;
            part.localEulerAngles = new Vector3(0f, 0f, angle);
            return part;
        }

        private RectTransform BuildPlaneOverheadUi(RectTransform parent)
        {
            var overhead = CreateContainer(parent, "PlaneOverheadUi");
            overhead.anchorMin = new Vector2(0.5f, 1f);
            overhead.anchorMax = new Vector2(0.5f, 1f);
            overhead.pivot = new Vector2(0.5f, 0.5f);
            overhead.sizeDelta = new Vector2(150f, 58f);
            overhead.anchoredPosition = Vector2.zero;
            return overhead;
        }

        private void BuildPlaneLevelBadge(RectTransform parent, BattleDisplayUnit unit, float centerY = 0.35f, float centerX = 0.13f, float size = 44f, int fontSize = 18)
        {
            var badge = BuildRoleLevelBadge(parent, unit, new Vector2(centerX, centerY), size, fontSize);
            if (badge == null)
            {
                return;
            }

            if (unit.Side == BattleSide.Player && !string.IsNullOrWhiteSpace(unit.ModelId))
            {
                badge.name = "BattleOverheadProfessionTag_" + SanitizeRectName(unit.ModelId);
            }
        }

        private RectTransform BuildRoleLevelBadge(RectTransform parent, BattleDisplayUnit unit, Vector2 anchor, float size, int fontSize)
        {
            if (parent == null || unit == null)
            {
                return null;
            }

            var badge = CreateContainer(parent, "RoleLevelBadge");
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.anchorMin = anchor;
            badge.anchorMax = anchor;
            badge.sizeDelta = new Vector2(size, size);
            badge.anchoredPosition = Vector2.zero;

            var image = badge.gameObject.AddComponent<Image>();
            image.sprite = GetRoleLevelBadgeSprite(unit.Element, unit.Profession);
            image.color = Color.white;
            image.raycastTarget = false;

            var levelFontSize = Math.Max(fontSize, Mathf.RoundToInt(size * 0.52f));
            var text = AddCompactText(badge, Math.Max(1, unit.Level).ToString(), levelFontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(0.06f, 0.12f);
            text.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(text);

            return badge;
        }

        private Sprite GetRoleLevelBadgeSprite(string element, string profession)
        {
            var normalizedElement = NormalizeElement(element);
            var key = (string.IsNullOrWhiteSpace(normalizedElement) ? "Water" : normalizedElement) + "_" + (string.IsNullOrWhiteSpace(profession) ? "Attack" : profession);
            if (!roleLevelBadgeSprites.TryGetValue(key, out var sprite))
            {
                sprite = GameUiSpriteFactory.CreateRoleLevelBadgeSprite(normalizedElement, profession);
                roleLevelBadgeSprites[key] = sprite;
            }

            return sprite;
        }

        private static Sprite CreateRoleLevelBadgeSprite(string element, string profession)
        {
            const int size = 96;
            var texture = new Texture2D(size, size);
            var fill = ElementIconColor(element);
            var border = new Color(0.025f, 0.018f, 0.012f, 1f);
            var innerBorder = new Color(1f, 0.86f, 0.34f, 1f);
            var highlight = new Color(1f, 0.96f, 0.68f, 1f);

            bool IsFilled(int x, int y)
            {
                var nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                var ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                if (profession == "Defense")
                {
                    if (ny < -0.88f || ny > 0.82f)
                    {
                        return false;
                    }

                    var width = ny < -0.22f
                        ? Mathf.Lerp(0.18f, 0.74f, Mathf.Clamp01((ny + 0.88f) / 0.66f))
                        : 0.74f;
                    return Math.Abs(nx) <= width;
                }

                if (profession == "Support")
                {
                    var vertical = Math.Abs(nx) <= 0.42f && Math.Abs(ny) <= 0.88f;
                    var horizontal = Math.Abs(nx) <= 0.84f && Math.Abs(ny) <= 0.42f;
                    return vertical || horizontal;
                }

                return Math.Abs(nx) * 0.86f + Math.Abs(ny) <= 0.98f;
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var inside = IsFilled(x, y);
                    if (!inside)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    var edge = !IsFilled(Mathf.Clamp(x - 3, 0, size - 1), y)
                        || !IsFilled(Mathf.Clamp(x + 3, 0, size - 1), y)
                        || !IsFilled(x, Mathf.Clamp(y - 3, 0, size - 1))
                        || !IsFilled(x, Mathf.Clamp(y + 3, 0, size - 1));
                    var innerEdge = !edge && (!IsFilled(Mathf.Clamp(x - 7, 0, size - 1), y)
                        || !IsFilled(Mathf.Clamp(x + 7, 0, size - 1), y)
                        || !IsFilled(x, Mathf.Clamp(y - 7, 0, size - 1))
                        || !IsFilled(x, Mathf.Clamp(y + 7, 0, size - 1)));
                    var shine = y > size * 0.54f && x < size * 0.54f;
                    texture.SetPixel(x, y, edge ? border : innerEdge ? innerBorder : shine ? Color.Lerp(fill, highlight, 0.18f) : fill);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color ResolvePlaneLevelBadgeFrameColor(BattleDisplayUnit unit)
        {
            if (unit != null && unit.EnemyType == "首领")
            {
                return new Color(0.66f, 0.12f, 0.08f, 1f);
            }

            if (unit != null && unit.EnemyType == "精英")
            {
                return new Color(0.42f, 0.20f, 0.72f, 1f);
            }

            return new Color(0.39f, 0.27f, 0.12f, 1f);
        }

        private static Color ResolvePlaneLevelBadgeOutlineColor(BattleDisplayUnit unit)
        {
            if (unit != null && unit.EnemyType == "首领")
            {
                return new Color(1f, 0.86f, 0.30f, 1f);
            }

            if (unit != null && unit.EnemyType == "精英")
            {
                return new Color(0.82f, 0.70f, 1f, 1f);
            }

            return new Color(0.96f, 0.75f, 0.34f, 1f);
        }

        private RectTransform BuildPlaneStatusBar(RectTransform parent)
        {
            var bar = CreateContainer(parent, "PlaneStatusBar");
            bar.anchorMin = new Vector2(0.28f, 0.62f);
            bar.anchorMax = new Vector2(0.96f, 0.98f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return bar;
        }

        private RectTransform BuildPlaneStatusBarBelow(RectTransform parent)
        {
            var bar = CreateContainer(parent, "PlaneStatusBar");
            bar.anchorMin = new Vector2(0.26f, 0.02f);
            bar.anchorMax = new Vector2(0.96f, 0.19f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return bar;
        }

        private void BuildPlaneHpBars(
            RectTransform parent,
            BattleDisplayUnit unit,
            out RectTransform fill,
            out RectTransform delayFill,
            out Text hpText,
            out RectTransform actionGaugeFill,
            out RectTransform hpBarRoot)
        {
            var hpBack = CreatePanel(parent, "PlaneHpBack", new Color(0.035f, 0.025f, 0.018f, 0.92f));
            hpBarRoot = hpBack;
            hpBack.GetComponent<Image>().raycastTarget = false;
            hpBack.anchorMin = new Vector2(0.30f, 0.35f);
            hpBack.anchorMax = new Vector2(0.96f, 0.53f);
            hpBack.offsetMin = Vector2.zero;
            hpBack.offsetMax = Vector2.zero;
            var hpOutline = hpBack.gameObject.AddComponent<Outline>();
            hpOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            hpOutline.effectDistance = new Vector2(2f, -2f);
            hpBack.anchoredPosition = Vector2.zero;

            delayFill = CreatePanel(hpBack, "PlaneHpDelay", new Color(0.9f, 0.62f, 0.20f, 1f));
            delayFill.GetComponent<Image>().raycastTarget = false;
            Stretch(delayFill);
            delayFill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            fill = CreatePanel(hpBack, "PlaneHpFill", new Color(0.24f, 0.88f, 0.30f, 1f));
            fill.GetComponent<Image>().raycastTarget = false;
            Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            hpText = AddText(hpBack, GameUiDisplayRules.FormatLargeNumber(unit.CurrentHp) + "/" + GameUiDisplayRules.FormatLargeNumber(unit.MaxHp), 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(hpText.rectTransform);

            var gaugeBack = CreatePanel(parent, "PlaneGaugeBack", new Color(0.02f, 0.018f, 0.014f, 0.9f));
            gaugeBack.GetComponent<Image>().raycastTarget = false;
            gaugeBack.anchorMin = new Vector2(0.30f, 0.21f);
            gaugeBack.anchorMax = new Vector2(0.96f, 0.31f);
            gaugeBack.offsetMin = Vector2.zero;
            gaugeBack.offsetMax = Vector2.zero;
            gaugeBack.anchoredPosition = Vector2.zero;

            actionGaugeFill = CreatePanel(gaugeBack, "PlaneGaugeFill", new Color(1f, 0.78f, 0.18f, 1f));
            actionGaugeFill.GetComponent<Image>().raycastTarget = false;
            Stretch(actionGaugeFill);
            actionGaugeFill.anchorMax = new Vector2(Mathf.Clamp01(unit.ActionGaugeRatio), 1f);
        }

        private void BuildBattleSide(RectTransform parent, BattleSide side)
        {
            var gridRoot = CreateContainer(parent, side == BattleSide.Enemy ? "EnemyBattleGrid" : "PlayerBattleGrid");
            Stretch(gridRoot);
            AddBattleStyleUnitGrid(gridRoot, BattleStyleUnitGridMode.Board);

            var units = GetDisplayUnits(side);
            var rows = side == BattleSide.Enemy ? EnemyBattleRows : PlayerBattleRows;
            foreach (var row in rows)
            {
                for (var column = 1; column <= 3; column++)
                {
                    BuildBattleUnitCard(gridRoot, FindDisplayUnit(units, side, row, column) ?? new BattleDisplayUnit
                    {
                        UnitId = side + "_empty_" + row + "_" + column,
                        Side = side,
                        Row = row,
                        Column = column,
                        MaxHp = 1,
                        CurrentHp = 0,
                        Empty = true,
                    });
                }
            }
        }

        private static BattleDisplayUnit FindDisplayUnit(List<BattleDisplayUnit> units, BattleSide side, string row, int column)
        {
            foreach (var unit in units)
            {
                if (unit.Side == side && unit.Row == row && unit.Column == column)
                {
                    return unit;
                }
            }

            return null;
        }

        private List<BattleDisplayUnit> GetDisplayUnits(BattleSide side)
        {
            var units = new List<BattleDisplayUnit>();
            if (activeBattle != null && activeBattle.Battle != null)
            {
                foreach (var snapshot in activeBattle.Battle.InitialUnits)
                {
                    if (snapshot.Side != side)
                    {
                        continue;
                    }

                    var enemyType = string.IsNullOrWhiteSpace(snapshot.EnemyType) ? FindBattleUnitEnemyType(snapshot.UnitId, side) : snapshot.EnemyType;
                    units.Add(new BattleDisplayUnit
                    {
                        UnitId = snapshot.UnitId,
                        Side = snapshot.Side,
                        Row = snapshot.Row,
                        Column = snapshot.Column,
                        Name = ShortBattleUnitName(snapshot.UnitId, side),
                        Level = FindBattleUnitLevel(snapshot.UnitId, side),
                        Quality = ResolveDisplayQuality(side, enemyType, FindBattleUnitQuality(snapshot.UnitId, side)),
                        EnemyType = enemyType,
                        MaxHp = snapshot.MaxHp,
                        CurrentHp = battleCurrentHpByUnitId.TryGetValue(snapshot.UnitId, out var currentHp) ? currentHp : snapshot.CurrentHp,
                        ActionGaugeRatio = battleActionGaugeByUnitId.TryGetValue(snapshot.UnitId, out var gaugeRatio) ? gaugeRatio : snapshot.ActionGaugeRatio,
                        Atk = snapshot.Atk,
                        Def = 0,
                        Spd = snapshot.Spd,
                        Element = ResolveBattleUnitElement(snapshot.UnitId, side),
                        Profession = ResolveBattleUnitProfession(snapshot.UnitId, side),
                        PortraitId = ResolveBattleUnitPortraitId(snapshot.UnitId, side),
                    });
                }
            }
            else if (side == BattleSide.Player)
            {
                foreach (var character in runtime.State.Characters)
                {
                    if (character.TeamSlot <= 0)
                    {
                        continue;
                    }

                    var finalStats = CalculateDisplayedFinalStats(character);
                    var currentHp = ResolveCarryoverDisplayHp(character.InstanceId, finalStats.Hp);
                    units.Add(new BattleDisplayUnit
                    {
                        UnitId = character.InstanceId,
                        Side = BattleSide.Player,
                        Row = character.Row,
                        Column = character.Column,
                        Name = ShortCharacterName(character),
                        Level = character.Level,
                        Quality = character.Quality.ToString(),
                        EnemyType = "",
                        MaxHp = Math.Max(1, finalStats.Hp),
                        CurrentHp = currentHp,
                        ActionGaugeRatio = 0f,
                        Atk = finalStats.Atk,
                        Def = 0,
                        Spd = finalStats.Spd,
                        Element = ResolveCharacterElement(character),
                        Profession = ResolveCharacterProfession(character),
                        PortraitId = ResolveCharacterPortraitId(character),
                    });
                }
            }

            return units;
        }

        private int ResolveCarryoverDisplayHp(string characterInstanceId, int characterMaxHp)
        {
            var maxHp = Math.Max(1, characterMaxHp);
            if (runtime == null
                || runtime.State == null
                || runtime.State.BattleCarryovers == null
                || string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return maxHp;
            }

            foreach (var carryover in runtime.State.BattleCarryovers)
            {
                if (carryover == null || carryover.CharacterInstanceId != characterInstanceId)
                {
                    continue;
                }

                return Mathf.Clamp(carryover.CurrentHp, 0, maxHp);
            }

            return maxHp;
        }

        private void BuildBattleUnitCard(RectTransform parent, BattleDisplayUnit unit)
        {
            if (unit.Empty)
            {
                var placeholder = CreateContainer(parent, unit.UnitId);
                SetLayout(placeholder, -1f, -1f, 1f, 1f);
                return;
            }

            if (unit.CurrentHp <= 0 && !HasStayOnFieldAfterDeathSkill(unit.UnitId, unit.Side))
            {
                var placeholder = CreateContainer(parent, unit.UnitId + "_dead");
                SetLayout(placeholder, -1f, -1f, 1f, 1f);
                return;
            }

            var cardColor = unit.Side == BattleSide.Player ? CardColor : new Color(0.28f, 0.12f, 0.12f, 1f);
            BuildBattleUnitCardFrame(parent, unit, cardColor, delegate
            {
                var character = FindBattleUnit(unit.UnitId, unit.Side);
                if (character != null)
                {
                    ShowCharacterDetail(character);
                }
            }, false, true, true);
        }

        private RectTransform BuildBattleUnitCardFrame(
            RectTransform parent,
            BattleDisplayUnit unit,
            Color cardColor,
            UnityEngine.Events.UnityAction onClick,
            bool stretch,
            bool registerBattleView,
            bool showStatusBar)
        {
            var card = CreatePanel(parent, unit.UnitId, TransparentColor);
            UseCenterScalePivot(card);
            if (stretch)
            {
                Stretch(card);
            }
            else
            {
                SetLayout(card, -1f, -1f, 1f, 1f);
            }

            if (onClick != null)
            {
                AddCardButton(card, onClick);
            }

            var visualRoot = CreateContainer(card, "CardVisual");
            Stretch(visualRoot);
            UseCenterScalePivot(visualRoot);

            BuildBattleUnitQualityBorder(visualRoot, unit);
            var body = BuildBattleUnitCardBody(visualRoot, cardColor);
            BuildBattleUnitPortrait(body, unit);
            var statusBar = showStatusBar ? BuildBattleStatusBar(body) : null;
            BuildBattleUnitTopStatusRow(body, unit, out var fill, out var delayFill, out var hpText, out var actionGaugeFill);
            if (registerBattleView)
            {
                battleUnitViews[unit.UnitId] = new BattleUnitView
                {
                    UnitId = unit.UnitId,
                    Root = card,
                    AnimationRoot = visualRoot,
                    Body = body,
                    RootImage = body.GetComponent<Image>(),
                    BaseColor = cardColor,
                    Side = unit.Side,
                    Row = unit.Row,
                    IsBattlePawn = false,
                    RestingAnimationPosition = visualRoot.anchoredPosition,
                    RestingAnimationScale = Vector3.one,
                    StatusBar = statusBar,
                    Fill = fill,
                    DelayFill = delayFill,
                    ActionGaugeFill = actionGaugeFill,
                    HpText = hpText,
                    MaxHp = unit.MaxHp,
                    CurrentHp = unit.CurrentHp,
                };
            }

            return card;
        }

        private RectTransform BuildBattleUnitCardBody(RectTransform parent, Color cardColor)
        {
            var body = CreatePanel(parent, "CardBody", cardColor);
            UseCenterScalePivot(body);
            ApplyBattleCardShape(body, cardColor);
            Stretch(body);
            return body;
        }

        private void ApplyBattleCardShape(RectTransform card, Color color)
        {
            var image = card.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private void BuildBattleUnitPortrait(RectTransform portraitModule, BattleDisplayUnit unit)
        {
            var portrait = LoadCardPortrait(unit.PortraitId);
            if (portrait == null)
            {
                return;
            }

            var portraitMask = CreatePanel(portraitModule, "CardPortraitMask", Color.white);
            Stretch(portraitMask);
            var maskImage = portraitMask.GetComponent<Image>();
            maskImage.sprite = GetBattleCardShapeSprite();
            maskImage.type = Image.Type.Sliced;
            var mask = portraitMask.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var imageObject = new GameObject("CardPortrait", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(portraitMask, false);
            var rect = imageObject.GetComponent<RectTransform>();
            Stretch(rect);
            var image = imageObject.GetComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = false;
            image.color = Color.white;
            var fitter = imageObject.AddComponent<CardPortraitCoverFitter>();
            fitter.Image = image;
            fitter.FitInside = false;
            fitter.TopAligned = true;

            var shade = CreatePanel(portraitMask, "PortraitShade", new Color(0f, 0f, 0f, 0.20f));
            Stretch(shade);
        }

        private Sprite LoadCardPortrait(string portraitId)
        {
            if (string.IsNullOrWhiteSpace(portraitId))
            {
                return null;
            }

            if (cardPortraits.TryGetValue(portraitId, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>("CardPortrait/" + portraitId);
            if (texture == null)
            {
                return null;
            }

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            cardPortraits[portraitId] = sprite;
            return sprite;
        }

        private Sprite GetBattleCardShapeSprite()
        {
            if (battleCardShapeSprite == null)
            {
                battleCardShapeSprite = LoadUiSkinSprite("ui_panel_dark", new Vector4(48f, 48f, 48f, 48f))
                    ?? GameUiSpriteFactory.CreateRoundedRectSprite(64, 10);
            }

            return battleCardShapeSprite;
        }

        private Sprite GetBattleCardBorderSprite()
        {
            if (battleCardBorderSprite == null)
            {
                battleCardBorderSprite = GameUiSpriteFactory.CreateRoundedRectBorderSprite(64, 10, 4);
            }

            return battleCardBorderSprite;
        }

        private Sprite GetBattleCardInnerBorderSprite()
        {
            if (battleCardInnerBorderSprite == null)
            {
                battleCardInnerBorderSprite = GameUiSpriteFactory.CreateRoundedRectBorderSprite(64, 10, 3);
            }

            return battleCardInnerBorderSprite;
        }

        private Sprite GetPixelButtonBodySprite()
        {
            if (pixelButtonBodySprite == null)
            {
                pixelButtonBodySprite = LoadUiSkinSprite("ui_button_secondary", new Vector4(34f, 34f, 28f, 28f))
                    ?? GameUiSpriteFactory.CreateRoundedRectSprite(64, 8);
            }

            return pixelButtonBodySprite;
        }

        private Sprite GetPixelButtonBodySprite(PixelButtonStyle style)
        {
            switch (style)
            {
                case PixelButtonStyle.Primary:
                    return LoadUiSkinSprite("ui_button_primary", new Vector4(34f, 34f, 28f, 28f)) ?? GetPixelButtonBodySprite();
                case PixelButtonStyle.Disabled:
                    return LoadUiSkinSprite("ui_button_disabled", new Vector4(34f, 34f, 28f, 28f)) ?? GetPixelButtonBodySprite();
                case PixelButtonStyle.Danger:
                    return LoadUiSkinSprite("ui_button_danger", new Vector4(34f, 34f, 28f, 28f)) ?? GetPixelButtonBodySprite();
                default:
                    return LoadUiSkinSprite("ui_button_secondary", new Vector4(34f, 34f, 28f, 28f)) ?? GetPixelButtonBodySprite();
            }
        }

        private Sprite GetPixelButtonBorderSprite()
        {
            if (pixelButtonBorderSprite == null)
            {
                pixelButtonBorderSprite = GameUiSpriteFactory.CreateRoundedRectBorderSprite(64, 8, 5);
            }

            return pixelButtonBorderSprite;
        }

        private Sprite GetPixelButtonInnerBorderSprite()
        {
            if (pixelButtonInnerBorderSprite == null)
            {
                pixelButtonInnerBorderSprite = GameUiSpriteFactory.CreateRoundedRectBorderSprite(64, 8, 3);
            }

            return pixelButtonInnerBorderSprite;
        }

        private Sprite GetHitExplosionCircleSprite()
        {
            if (hitExplosionCircleSprite == null)
            {
                hitExplosionCircleSprite = CreateCircleBorderSprite(64, 5);
            }

            return hitExplosionCircleSprite;
        }

        private Sprite GetHealCrossSprite()
        {
            if (healCrossSprite == null)
            {
                healCrossSprite = CreateCrossSprite(32, 8);
            }

            return healCrossSprite;
        }

        private Sprite GetBuffDiamondSprite()
        {
            if (buffDiamondSprite == null)
            {
                buffDiamondSprite = CreateDiamondSprite(32);
            }

            return buffDiamondSprite;
        }

        private Sprite GetDebuffMarkSprite()
        {
            if (debuffMarkSprite == null)
            {
                debuffMarkSprite = CreateXSprite(32, 6);
            }

            return debuffMarkSprite;
        }

        private Sprite GetReviveHeartSprite()
        {
            if (reviveHeartSprite == null)
            {
                reviveHeartSprite = CreateHeartSprite(32);
            }

            return reviveHeartSprite;
        }

        private static Sprite CreateRoundedRectSprite(int size, int radius)
        {
            var texture = new Texture2D(size, size);
            var innerMax = size - 1 - radius;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var cx = x < radius ? radius : x > innerMax ? innerMax : x;
                    var cy = y < radius ? radius : y > innerMax ? innerMax : y;
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateRoundedRectBorderSprite(int size, int radius, int thickness)
        {
            var texture = new Texture2D(size, size);
            var innerSize = size - thickness * 2;
            var innerRadius = Math.Max(0, radius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var outer = IsInsideRoundedRect(x, y, size, radius);
                    var inner = x >= thickness
                        && y >= thickness
                        && x < size - thickness
                        && y < size - thickness
                        && IsInsideRoundedRect(x - thickness, y - thickness, innerSize, innerRadius);
                    texture.SetPixel(x, y, outer && !inner ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateCircleBorderSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var outerRadius = size * 0.5f - 1f;
            var innerRadius = Mathf.Max(0f, outerRadius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    texture.SetPixel(x, y, distance <= outerRadius && distance >= innerRadius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCrossSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var center = size / 2;
            var halfThickness = Mathf.Max(1, thickness / 2);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var horizontal = Math.Abs(y - center) <= halfThickness && x >= 4 && x < size - 4;
                    var vertical = Math.Abs(x - center) <= halfThickness && y >= 4 && y < size - 4;
                    texture.SetPixel(x, y, horizontal || vertical ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            var texture = new Texture2D(size, size);
            var center = (size - 1) * 0.5f;
            var radius = size * 0.42f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Math.Abs(x - center) + Math.Abs(y - center);
                    texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateXSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var halfThickness = Mathf.Max(1, thickness / 2);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var main = Math.Abs(x - y) <= halfThickness;
                    var cross = Math.Abs(x + y - (size - 1)) <= halfThickness;
                    var inside = x >= 5 && y >= 5 && x < size - 5 && y < size - 5;
                    texture.SetPixel(x, y, inside && (main || cross) ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateHeartSprite(int size)
        {
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.56f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - center.x) / (size * 0.45f);
                    var ny = (center.y - y) / (size * 0.45f);
                    var a = nx * nx + ny * ny - 0.3f;
                    var heart = a * a * a - nx * nx * ny * ny * ny <= 0f;
                    texture.SetPixel(x, y, heart ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool IsInsideRoundedRect(int x, int y, int size, int radius)
        {
            var innerMax = size - 1 - radius;
            var cx = x < radius ? radius : x > innerMax ? innerMax : x;
            var cy = y < radius ? radius : y > innerMax ? innerMax : y;
            return Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= radius;
        }

        private void BuildBattleUnitQualityBorder(RectTransform card, BattleDisplayUnit unit)
        {
            var outer = CreatePanel(card, "CardOuterShadowBorder", new Color(0.018f, 0.012f, 0.008f, 1f));
            Stretch(outer);
            SetOffset(outer, -BattleCardQualityBorderOutset - 2f, -BattleCardQualityBorderOutset - 2f, BattleCardQualityBorderOutset + 2f, BattleCardQualityBorderOutset + 2f);
            var outerImage = outer.GetComponent<Image>();
            outerImage.sprite = GetBattleCardBorderSprite();
            outerImage.type = Image.Type.Sliced;
            outerImage.raycastTarget = false;

            var color = QualityIconColor(unit.Quality);
            var glowColor = color;
            glowColor.a = 0.14f;
            var glow = CreatePanel(card, "QualityOuterGlow", glowColor);
            Stretch(glow);
            SetOffset(glow, -BattleCardQualityBorderOutset - 3f, -BattleCardQualityBorderOutset - 3f, BattleCardQualityBorderOutset + 3f, BattleCardQualityBorderOutset + 3f);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.raycastTarget = false;

            color.a = 0.70f;
            var border = CreatePanel(card, "QualityRoundedBorder", color);
            Stretch(border);
            SetOffset(border, -BattleCardQualityBorderOutset, -BattleCardQualityBorderOutset, BattleCardQualityBorderOutset, BattleCardQualityBorderOutset);
            var image = border.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var darkRim = CreatePanel(card, "CardDarkInnerRim", new Color(0.02f, 0.014f, 0.01f, 0.55f));
            Stretch(darkRim);
            SetOffset(darkRim, -BattleCardQualityBorderOutset * 0.5f, -BattleCardQualityBorderOutset * 0.5f, BattleCardQualityBorderOutset * 0.5f, BattleCardQualityBorderOutset * 0.5f);
            var darkRimImage = darkRim.GetComponent<Image>();
            darkRimImage.sprite = GetBattleCardInnerBorderSprite();
            darkRimImage.type = Image.Type.Sliced;
            darkRimImage.raycastTarget = false;

            var inner = CreatePanel(card, "CardInnerShadowBorder", new Color(1f, 0.88f, 0.58f, 0.12f));
            Stretch(inner);
            SetOffset(inner, -1f, -1f, 1f, 1f);
            var innerImage = inner.GetComponent<Image>();
            innerImage.sprite = GetBattleCardInnerBorderSprite();
            innerImage.type = Image.Type.Sliced;
            innerImage.raycastTarget = false;
        }

        private void BuildBattleUnitTopStatusRow(RectTransform parent, BattleDisplayUnit unit, out RectTransform fill, out RectTransform delayFill, out Text hpText, out RectTransform actionGaugeFill)
        {
            var row = CreatePanel(parent, "TopStatusHpRow", new Color(0.04f, 0.03f, 0.02f, 0.72f));
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(0f, -BattleCardHpBarHeight);
            row.offsetMax = Vector2.zero;
            ApplyBattleCardShape(row, new Color(0.04f, 0.03f, 0.02f, 0.72f));

            var initialRatio = Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp));
            var delayObject = new GameObject("DelayFill", typeof(RectTransform), typeof(Image));
            delayObject.transform.SetParent(row, false);
            delayFill = delayObject.GetComponent<RectTransform>();
            delayFill.anchorMin = new Vector2(0f, 0f);
            delayFill.anchorMax = new Vector2(initialRatio, 1f);
            delayFill.offsetMin = Vector2.zero;
            delayFill.offsetMax = Vector2.zero;
            var delayImage = delayObject.GetComponent<Image>();
            delayImage.sprite = GetBattleCardShapeSprite();
            delayImage.type = Image.Type.Sliced;
            delayImage.color = new Color(0.96f, 0.58f, 0.34f, 0.58f);

            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(row, false);
            fill = fillObject.GetComponent<RectTransform>();
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(initialRatio, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fillObject.GetComponent<Image>();
            fillImage.sprite = GetBattleCardShapeSprite();
            fillImage.type = Image.Type.Sliced;
            fillImage.color = new Color(0.74f, 0.18f, 0.16f, 0.68f);

            BuildBattleCardTopText(row, unit);
            var gaugeRow = CreatePanel(parent, "ActionGaugeRow", new Color(0.035f, 0.028f, 0.018f, 0.78f));
            gaugeRow.anchorMin = new Vector2(0f, 1f);
            gaugeRow.anchorMax = new Vector2(1f, 1f);
            gaugeRow.pivot = new Vector2(0.5f, 1f);
            gaugeRow.offsetMin = new Vector2(0f, -BattleCardHpBarHeight - BattleCardActionGaugeHeight);
            gaugeRow.offsetMax = new Vector2(0f, -BattleCardHpBarHeight);

            var actionGaugeObject = new GameObject("ActionGaugeFill", typeof(RectTransform), typeof(Image));
            actionGaugeObject.transform.SetParent(gaugeRow, false);
            actionGaugeFill = actionGaugeObject.GetComponent<RectTransform>();
            actionGaugeFill.anchorMin = new Vector2(0f, 0f);
            actionGaugeFill.anchorMax = new Vector2(Mathf.Clamp01(unit.ActionGaugeRatio), 1f);
            actionGaugeFill.offsetMin = Vector2.zero;
            actionGaugeFill.offsetMax = Vector2.zero;
            var actionGaugeImage = actionGaugeObject.GetComponent<Image>();
            actionGaugeImage.color = new Color(1f, 0.82f, 0.16f, 0.92f);
            hpText = null;
        }

        private void BuildBattleCardTopText(RectTransform parent, BattleDisplayUnit unit)
        {
            var level = AddCompactText(parent, "Lv." + unit.Level, UiFontSizeCompactMin, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            level.rectTransform.anchorMin = new Vector2(0f, 0f);
            level.rectTransform.anchorMax = new Vector2(0f, 1f);
            level.rectTransform.offsetMin = new Vector2(8f, 0f);
            level.rectTransform.offsetMax = new Vector2(76f, 0f);
            AddTextOutline(level);

            var name = AddCompactText(parent, unit.Name, UiFontSizeCompactMin, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.offsetMin = new Vector2(72f, 0f);
            name.rectTransform.offsetMax = new Vector2(-62f, 0f);
            AddTextOutline(name);

            var icon = AddIconImage(parent, RoleIconKey(unit.Element, unit.Profession), 40f);
            if (icon == null)
            {
                return;
            }

            icon.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            icon.rectTransform.pivot = new Vector2(1f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(-4f, 0f);
        }

        private void BuildBattleUnitTitleRow(RectTransform parent, BattleDisplayUnit unit, int rowIndex)
        {
            var row = CreateContainer(parent, "TitleRow");
            SetBattleCardRow(row, rowIndex);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;

            var levelText = AddText(row, "Lv." + unit.Level, 32, FontStyle.Bold, AccentColor, TextAnchor.MiddleRight);
            SetLayout(levelText.rectTransform, 90f, BattleCardBadgeHeight, 0f, 0f);
            var nameText = AddText(row, unit.Name, 32, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(nameText.rectTransform, -1f, BattleCardBadgeHeight, 1f, 0f);
        }

        private void BuildBattleUnitTagBadges(RectTransform parent, BattleDisplayUnit unit, int rowIndex)
        {
            var row = CreateContainer(parent, "TagBadges");
            SetBattleCardRow(row, rowIndex);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            if (unit.Side == BattleSide.Enemy)
            {
                BuildBattleUnitTextBadge(row, string.IsNullOrWhiteSpace(unit.EnemyType) ? "小怪" : unit.EnemyType);
            }
            else
            {
                BuildBattleUnitIconBadge(row, QualityIconKey(unit.Quality), BattleCardQualityBadgeWidth, BattleCardBadgeHeight, BattleCardQualityIconWidth, BattleCardQualityIconHeight);
            }
            BuildBattleUnitRoleTagBadge(row, unit.Element, unit.Profession);
        }

        private void BuildBattleUnitStatBadges(RectTransform parent, BattleDisplayUnit unit, int rowIndex)
        {
            var row = CreateContainer(parent, "StatBadges");
            SetBattleCardRow(row, rowIndex);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            BuildBattleUnitStatBadge(row, "stat_atk", GameUiDisplayRules.FormatLargeNumber(unit.Atk));
            BuildBattleUnitStatBadge(row, "stat_spd", unit.Spd.ToString());
        }

        private void BuildBattleUnitIconBadge(RectTransform parent, string iconKey)
        {
            BuildBattleUnitIconBadge(parent, iconKey, 34f, BattleCardBadgeHeight, BattleCardIconSize);
        }

        private void BuildBattleUnitTextBadge(RectTransform parent, string value)
        {
            BuildBattleUnitTextBadge(parent, value, AccentColor);
        }

        private void BuildBattleUnitTextBadge(RectTransform parent, string value, Color textColor)
        {
            var badge = CreatePanel(parent, "TextBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, BattleCardQualityBadgeWidth, BattleCardBadgeHeight);
            AddText(badge, value, 28, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
        }

        private void BuildBattleUnitRoleTagBadge(RectTransform parent, string element, string profession)
        {
            BuildBattleUnitRoleTagBadge(parent, element, profession, BattleCardElementBadgeWidth, BattleCardBadgeHeight, 52f);
        }

        private void BuildBattleUnitRoleTagBadge(RectTransform parent, string element, string profession, float width, float height, float iconSize)
        {
            var badge = CreatePanel(parent, "RoleTagBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, width, height);
            AddIconImage(badge, RoleIconKey(element, profession), iconSize);
        }

        private void BuildBattleUnitIconBadge(RectTransform parent, string iconKey, float width, float height, float iconSize)
        {
            BuildBattleUnitIconBadge(parent, iconKey, width, height, iconSize, iconSize);
        }

        private void BuildBattleUnitIconBadge(RectTransform parent, string iconKey, float width, float height, float iconWidth, float iconHeight)
        {
            var badge = CreatePanel(parent, "IconBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, width, height);
            var layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            AddIconImage(badge, iconKey, iconWidth, iconHeight);
        }

        private void BuildBattleUnitStatBadge(RectTransform parent, string iconKey, string value)
        {
            var badge = CreatePanel(parent, "StatBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, BattleCardStatBadgeWidth, BattleCardBadgeHeight);
            var layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(3, 3, 2, 2);
            layout.spacing = 3f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;

            AddIconImage(badge, iconKey, BattleCardIconSize);
            var valueText = AddText(badge, value, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(valueText.rectTransform, -1f, BattleCardBadgeHeight, 1f, 0f);
        }

        private static void SetBattleCardRow(RectTransform row, int rowIndex)
        {
            const float rowRatio = 0.25f;
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMin = new Vector2(0f, 1f - (rowIndex + 1) * rowRatio);
            row.anchorMax = new Vector2(1f, 1f - rowIndex * rowRatio);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(6f, 1f);
            row.offsetMax = new Vector2(-6f, -1f);
        }

        private static void SetBattleCardContent(RectTransform content)
        {
            Stretch(content);
            SetOffset(content, 6f, 6f, -6f, -6f);
        }
    }
}
