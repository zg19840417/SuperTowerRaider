using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private enum ExplorationViewMode
        {
            Map,
            StageList,
            PreBattle
        }

        private const int ExplorationChapterId = 1;
        private const int ExplorationStagesPerChapter = 10;
        private const float ExplorationHeaderHeight = 96f;
        private const float ExplorationStageRowHeight = 116f;
        private const float ExplorationNodeSize = 130f;
        private const float ExplorationNodeOccupiedSize = 112f;
        private static readonly Color ExplorationRoadColor = new Color(0.620f, 0.500f, 0.325f, 0.80f);
        private static readonly Color ExplorationCityColor = new Color(0.780f, 0.700f, 0.540f, 0.96f);
        private static readonly Color ExplorationConqueredColor = new Color(0.365f, 0.512f, 0.320f, 0.96f);
        private static readonly Color ExplorationLockedColor = new Color(0.165f, 0.150f, 0.130f, 0.82f);

        private ExplorationViewMode explorationViewMode = ExplorationViewMode.Map;
        private int explorationSelectedStage = 1;
        private Coroutine explorationBattleCoroutine;

        private void BuildExplorationPanel(RectTransform parent)
        {
            var board = CreateUiSurfacePanel(parent, "ExplorationPanel", PanelColor);
            SetLayout(board, -1f, -1f, 1f, 1f);
            var boardLayout = board.gameObject.GetComponent<LayoutElement>() ?? board.gameObject.AddComponent<LayoutElement>();
            boardLayout.flexibleWidth = 1f;
            boardLayout.flexibleHeight = 1f;
            boardLayout.minHeight = 0f;
            var layout = board.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            if (explorationViewMode == ExplorationViewMode.StageList)
            {
                BuildExplorationHeader(board);
                BuildExplorationStageList(board);
            }
            else if (explorationViewMode == ExplorationViewMode.PreBattle)
            {
                BuildExplorationHeader(board);
                BuildExplorationPreBattle(board);
            }
            else
            {
                BuildExplorationMap(board);
            }
        }

        private void BuildExplorationHeader(RectTransform parent)
        {
            var header = CreateUiSurfacePanel(parent, "ExplorationHeader", new Color(0.090f, 0.070f, 0.045f, 0.88f));
            SetLayout(header, -1f, ExplorationHeaderHeight, 1f, 0f);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 10, 10);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var title = CreateContainer(header, "ExplorationHeaderTitle");
            SetLayout(title, -1f, -1f, 1f, 1f);
            var titleLayout = title.gameObject.AddComponent<VerticalLayoutGroup>();
            titleLayout.spacing = 2f;
            titleLayout.childControlWidth = true;
            titleLayout.childControlHeight = false;

            AddStyledText(title, Tr("TXT_UI_EXPLORATION_CHAPTER_TITLE", ExplorationChapterId), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.Dark);
            AddStyledText(title, Tr("TXT_UI_EXPLORATION_ROUTE_TITLE", ExplorationChapterId, Mathf.Min(ResolveCurrentExplorationStageForDisplay(), ExplorationStagesPerChapter)), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.Body, UiTextSurface.Dark);

            if (explorationViewMode != ExplorationViewMode.Map)
            {
                CreateUiTextButton(header, Tr("TXT_UI_EXPLORATION_RETURN_MAP"), 150f, 60f, UiComponentButtonKind.Secondary, delegate
                {
                    explorationViewMode = ExplorationViewMode.Map;
                    RefreshAll();
                });
            }
        }

        /// <summary>
        /// 探险地图 - 章节地图风格，节点 + 路线连接
        /// 参考 design docs/策划/system-rework/07-exploration.md 记录12
        /// </summary>
        private void BuildExplorationMap(RectTransform parent)
        {
            var map = CreatePanel(parent, "ExplorationMap", new Color(0.275f, 0.330f, 0.200f, 0.98f));
            SetLayout(map, -1f, -1f, 1f, 1f);
            map.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            BuildExplorationMapBackdrop(map);
            BuildExplorationMapChapterBanner(map);
            BuildExplorationRoute(map);
            BuildExplorationTreasureButton(map);
            BuildExplorationTaxChest(map);
            BuildExplorationChallengeDock(map);
        }

        private void BuildExplorationMapBackdrop(RectTransform parent)
        {
            // 深色地形底 - 暗色边境冒险像素风格
            var terrain = CreatePanel(parent, "ExplorationTerrain", new Color(0.190f, 0.220f, 0.145f, 1f));
            Stretch(terrain);
            var terrainImage = terrain.GetComponent<Image>();
            terrainImage.raycastTarget = false;
            var mapArt = LoadChapterForestMapSprite();
            if (mapArt != null)
            {
                terrainImage.sprite = mapArt;
                terrainImage.type = Image.Type.Simple;
                terrainImage.preserveAspect = true;
                terrainImage.color = new Color(0.80f, 0.78f, 0.62f, 1f);
            }

            // 路径区域浅色底带
            var pathArea = CreatePanel(parent, "ExplorationPathArea", new Color(0.040f, 0.050f, 0.030f, mapArt != null ? 0.10f : 0.42f));
            pathArea.anchorMin = new Vector2(0f, 0.50f);
            pathArea.anchorMax = new Vector2(1f, 0.82f);
            pathArea.offsetMin = Vector2.zero;
            pathArea.offsetMax = Vector2.zero;
            pathArea.GetComponent<Image>().raycastTarget = false;

            // 底部平原
            var lowland = CreatePanel(parent, "ExplorationLowland", new Color(0.040f, 0.045f, 0.030f, mapArt != null ? 0.12f : 0.48f));
            lowland.anchorMin = Vector2.zero;
            lowland.anchorMax = new Vector2(1f, 0.50f);
            lowland.offsetMin = Vector2.zero;
            lowland.offsetMax = Vector2.zero;
            lowland.GetComponent<Image>().raycastTarget = false;

            // 装饰山脉（顶部）
            for (var i = 0; i < 4; i++)
            {
                var mountain = CreatePanel(parent, "ExplorationMountain", new Color(0.120f, 0.145f, 0.090f, mapArt != null ? 0.12f : 0.70f));
                mountain.anchorMin = new Vector2(i * 0.28f - 0.04f, 0.75f - i * 0.03f);
                mountain.anchorMax = new Vector2(i * 0.28f + 0.22f, 0.94f - i * 0.03f);
                mountain.offsetMin = Vector2.zero;
                mountain.offsetMax = Vector2.zero;
                var mountainImage = mountain.GetComponent<Image>();
                mountainImage.sprite = GetBattleCardShapeSprite();
                mountainImage.type = Image.Type.Sliced;
                mountainImage.raycastTarget = false;
            }

            // 装饰树丛（底部）
            for (var i = 0; i < 6; i++)
            {
                var grove = CreatePanel(parent, "ExplorationGrove", new Color(0.090f, 0.145f, 0.070f, mapArt != null ? 0.10f : 0.55f));
                grove.anchorMin = new Vector2(i * 0.18f - 0.02f, 0.08f + (i % 3) * 0.08f);
                grove.anchorMax = new Vector2(i * 0.18f + 0.12f, 0.18f + (i % 3) * 0.08f);
                grove.offsetMin = Vector2.zero;
                grove.offsetMax = Vector2.zero;
                var groveImage = grove.GetComponent<Image>();
                groveImage.sprite = GetBattleCardShapeSprite();
                groveImage.type = Image.Type.Sliced;
                groveImage.raycastTarget = false;
            }
        }

        private void BuildExplorationMapChapterBanner(RectTransform parent)
        {
            var banner = CreatePanel(parent, "ExplorationChapterBanner", new Color(0.12f, 0.08f, 0.04f, 0.70f));
            banner.anchorMin = new Vector2(0.10f, 0.86f);
            banner.anchorMax = new Vector2(0.90f, 0.97f);
            banner.offsetMin = Vector2.zero;
            banner.offsetMax = Vector2.zero;
            banner.GetComponent<Image>().raycastTarget = false;

            var layout = banner.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            AddStyledText(banner, Tr("TXT_UI_EXPLORATION_CHAPTER_TITLE", ExplorationChapterId), 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Dark);
            AddStyledText(banner, Tr("TXT_UI_EXPLORATION_ROUTE_TITLE", ExplorationChapterId, Mathf.Min(ResolveCurrentExplorationStageForDisplay(), ExplorationStagesPerChapter)), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Body, UiTextSurface.Dark);
        }

        private void BuildExplorationRoute(RectTransform parent)
        {
            var current = ResolveCurrentExplorationStageForDisplay();
            var anchors = CreateExplorationNodeAnchors();
            for (var i = 0; i < anchors.Length - 1; i++)
            {
                BuildExplorationRoad(parent, anchors[i], anchors[i + 1]);
            }

            for (var i = 0; i < anchors.Length; i++)
            {
                var stage = i + 1;
                BuildExplorationNode(parent, stage, anchors[i], current);
            }
        }

        private void BuildExplorationRoad(RectTransform parent, Vector2 from, Vector2 to)
        {
            var road = CreatePanel(parent, "ExplorationRoad", ExplorationRoadColor);
            road.anchorMin = (from + to) * 0.5f;
            road.anchorMax = road.anchorMin;
            road.pivot = new Vector2(0.5f, 0.5f);
            road.sizeDelta = new Vector2(Vector2.Distance(from, to) * 640f, 12f);
            road.anchoredPosition = Vector2.zero;
            var angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
            road.localRotation = Quaternion.Euler(0f, 0f, angle);
            road.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildExplorationNode(RectTransform parent, int stage, Vector2 anchor, int current)
        {
            var cleared = stage < current;
            var available = stage == current;
            var nodeColor = cleared
                ? new Color(0.315f, 0.165f, 0.105f, 0.98f)
                : available
                    ? new Color(0.735f, 0.455f, 0.155f, 0.98f)
                    : new Color(0.145f, 0.155f, 0.135f, 0.92f);

            var nodeSize = available ? ExplorationNodeSize : ExplorationNodeOccupiedSize;
            var node = CreatePanel(parent, "ExplorationNode" + stage, nodeColor);
            node.anchorMin = anchor;
            node.anchorMax = anchor;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(nodeSize, nodeSize * 0.72f);
            node.anchoredPosition = Vector2.zero;
            var nodeImage = node.GetComponent<Image>();
            nodeImage.sprite = GetBattleCardShapeSprite();
            nodeImage.type = Image.Type.Sliced;
            nodeImage.raycastTarget = available;

            var layout = node.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 6);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            // 状态色条（红=已征服，金=可挑战，灰=未解锁）
            var roof = CreatePanel(node, "ExplorationNodeRoof", cleared
                ? new Color(0.66f, 0.30f, 0.16f, 1f)
                : available
                    ? AccentColor
                    : new Color(0.22f, 0.22f, 0.22f, 0.88f));
            SetLayout(roof, -1f, 10f, 1f, 0f);
            roof.GetComponent<Image>().raycastTarget = false;

            AddStyledCompactText(node, GetExplorationNodeName(stage), 20, FontStyle.Bold,
                available ? new Color(0.18f, 0.08f, 0.025f, 1f) : TextColor,
                TextAnchor.MiddleCenter, UiTextStyle.StatValue,
                available ? UiTextSurface.Light : UiTextSurface.Dark);

            AddStyledCompactText(node, ExplorationChapterId + "-" + stage, 17, FontStyle.Bold,
                available ? new Color(0.25f, 0.12f, 0.035f, 1f) : MutedTextColor,
                TextAnchor.MiddleCenter, UiTextStyle.Hint,
                available ? UiTextSurface.Light : UiTextSurface.Dark);

            if (available)
            {
                BuildExplorationCurrentMarker(parent, anchor);
                AddCardButton(node, delegate
                {
                    explorationSelectedStage = ResolveCurrentExplorationStage();
                    explorationViewMode = ExplorationViewMode.PreBattle;
                    RefreshAll();
                });
            }

            if (cleared)
            {
                BuildExplorationConqueredBadge(parent, anchor);
            }
            else if (!available)
            {
                BuildExplorationLockBadge(parent, anchor);
            }
        }

        private void BuildExplorationTreasureButton(RectTransform parent)
        {
            var button = CreateUiTextButton(parent, Tr("TXT_UI_EXPLORATION_TREASURE"), 140f, 54f, UiComponentButtonKind.ResourceAction, ShowExplorationTreasureModal);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.80f, 0.78f);
            rect.anchorMax = new Vector2(0.80f, 0.78f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            AddSmallRedDot(rect);
        }

        private void BuildExplorationTaxChest(RectTransform parent)
        {
            var chest = CreateUiTextButton(parent, Tr("TXT_UI_EXPLORATION_TREASURE"), 140f, 66f, UiComponentButtonKind.ResourceAction, ShowExplorationTreasureModal);
            var rect = chest.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.14f, 0.10f);
            rect.anchorMax = new Vector2(0.14f, 0.10f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            var iconBadge = CreatePanel(rect, "ExplorationTreasureIconBadge", new Color(0.04f, 0.03f, 0.02f, 0.72f));
            iconBadge.anchorMin = new Vector2(0f, 1f);
            iconBadge.anchorMax = new Vector2(0f, 1f);
            iconBadge.pivot = new Vector2(0.5f, 0.5f);
            iconBadge.sizeDelta = new Vector2(38f, 38f);
            iconBadge.anchoredPosition = new Vector2(10f, -6f);
            iconBadge.GetComponent<Image>().raycastTarget = false;
            AddIconImage(iconBadge, "gold", 26f);
        }

        private void BuildExplorationCurrentMarker(RectTransform parent, Vector2 anchor)
        {
            var marker = CreatePanel(parent, "ExplorationCurrentMarker", new Color(1f, 0.78f, 0.20f, 0.92f));
            marker.anchorMin = anchor + new Vector2(0f, 0.075f);
            marker.anchorMax = marker.anchorMin;
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = new Vector2(50f, 50f);
            marker.anchoredPosition = Vector2.zero;
            marker.localEulerAngles = new Vector3(0f, 0f, 45f);
            var image = marker.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var sword = AddText(marker, "!", 28, FontStyle.Bold, new Color(0.42f, 0.12f, 0.04f, 1f), TextAnchor.MiddleCenter);
            Stretch(sword.rectTransform);
            sword.rectTransform.localEulerAngles = new Vector3(0f, 0f, -45f);
            AddTextOutline(sword);
        }

        private void BuildExplorationConqueredBadge(RectTransform parent, Vector2 anchor)
        {
            var badge = CreatePanel(parent, "ExplorationConqueredBadge", new Color(0.78f, 0.18f, 0.12f, 0.94f));
            badge.anchorMin = anchor + new Vector2(-0.080f, 0.028f);
            badge.anchorMax = badge.anchorMin;
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.sizeDelta = new Vector2(42f, 44f);
            badge.anchoredPosition = Vector2.zero;
            var text = AddStyledCompactText(badge, Tr("TXT_UI_EXPLORATION_CONQUERED"), 13, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Dark);
            Stretch(text.rectTransform);
        }

        private void BuildExplorationLockBadge(RectTransform parent, Vector2 anchor)
        {
            var badge = CreatePanel(parent, "ExplorationLockBadge", new Color(0.04f, 0.04f, 0.04f, 0.62f));
            badge.anchorMin = anchor + new Vector2(0f, 0.042f);
            badge.anchorMax = badge.anchorMin;
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.sizeDelta = new Vector2(40f, 40f);
            badge.anchoredPosition = Vector2.zero;
            var text = AddStyledCompactText(badge, Tr("TXT_UI_EXPLORATION_LOCK_SHORT"), 17, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Dark);
            Stretch(text.rectTransform);
        }

        private string GetExplorationNodeName(int stage)
        {
            switch (stage)
            {
                case 1: return Tr("TXT_UI_EXPLORATION_NODE_01");
                case 2: return Tr("TXT_UI_EXPLORATION_NODE_02");
                case 3: return Tr("TXT_UI_EXPLORATION_NODE_03");
                case 4: return Tr("TXT_UI_EXPLORATION_NODE_04");
                case 5: return Tr("TXT_UI_EXPLORATION_NODE_05");
                case 6: return Tr("TXT_UI_EXPLORATION_NODE_06");
                case 7: return Tr("TXT_UI_EXPLORATION_NODE_07");
                case 8: return Tr("TXT_UI_EXPLORATION_NODE_08");
                case 9: return Tr("TXT_UI_EXPLORATION_NODE_09");
                default: return Tr("TXT_UI_EXPLORATION_NODE_10");
            }
        }

        private void BuildExplorationChallengeDock(RectTransform parent)
        {
            var footer = CreateContainer(parent, "ExplorationChallengeDock");
            footer.anchorMin = new Vector2(0.18f, 0.04f);
            footer.anchorMax = new Vector2(0.82f, 0.14f);
            footer.offsetMin = Vector2.zero;
            footer.offsetMax = Vector2.zero;

            if (IsExplorationChapterCleared())
            {
                var disabled = CreateUiTextButton(footer, Tr("TXT_UI_EXPLORATION_CONQUERED"), -1f, -1f, UiComponentButtonKind.Disabled, delegate { });
                Stretch(disabled.GetComponent<RectTransform>());
                return;
            }

            var button = CreateUiTextButton(footer, Tr("TXT_UI_EXPLORATION_CHALLENGE"), -1f, -1f, UiComponentButtonKind.Primary, delegate
            {
                AdvanceExplorationStageIfReady();
                explorationSelectedStage = ResolveCurrentExplorationStage();
                explorationViewMode = ExplorationViewMode.StageList;
                RefreshAll();
            });
            Stretch(button.GetComponent<RectTransform>());
        }

        private void BuildExplorationStageList(RectTransform parent)
        {
            var listRoot = CreatePanel(parent, "ExplorationStageList", new Color(0.070f, 0.058f, 0.045f, 0.98f));
            SetLayout(listRoot, -1f, -1f, 1f, 1f);
            var layout = listRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            BuildExplorationStageListHero(listRoot);

            var scroll = BuildExplorationStageScrollContent(listRoot);
            var current = ResolveCurrentExplorationStageForDisplay();
            for (var stage = 1; stage <= ExplorationStagesPerChapter; stage++)
            {
                BuildExplorationStageRow(scroll, stage, current);
            }

            BuildExplorationOccupationReward(listRoot, current);
        }

        private RectTransform BuildExplorationStageScrollContent(RectTransform parent)
        {
            var scroll = new GameObject("ExplorationStageRows", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            AddImage(scroll, new Color(0.060f, 0.050f, 0.040f, 0.94f));

            var viewport = CreatePanel(scrollRect, "Viewport", new Color(0.060f, 0.050f, 0.040f, 0.94f));
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(6, 6, 6, 6);
            contentLayout.spacing = 8f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = false;
            scrollComponent.vertical = true;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 36f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.12f;
            return content;
        }

        private void BuildExplorationStageListHero(RectTransform parent)
        {
            var hero = CreatePanel(parent, "ExplorationStageHero", new Color(0.250f, 0.145f, 0.075f, 0.96f));
            SetLayout(hero, -1f, 156f, 1f, 0f);
            var heroImage = hero.GetComponent<Image>();
            heroImage.sprite = GetBattleCardShapeSprite();
            heroImage.type = Image.Type.Sliced;
            heroImage.raycastTarget = false;

            var shade = CreatePanel(hero, "ExplorationStageHeroShade", new Color(0.12f, 0.05f, 0.02f, 0.34f));
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = false;

            var routeTitle = AddStyledText(hero, Tr("TXT_UI_EXPLORATION_ROUTE_TITLE", ExplorationChapterId, Mathf.Min(ResolveCurrentExplorationStageForDisplay(), ExplorationStagesPerChapter)), 36, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Dark);
            routeTitle.rectTransform.anchorMin = new Vector2(0f, 0.38f);
            routeTitle.rectTransform.anchorMax = new Vector2(1f, 0.78f);
            routeTitle.rectTransform.offsetMin = Vector2.zero;
            routeTitle.rectTransform.offsetMax = Vector2.zero;

            var progress = CreatePanel(hero, "ExplorationStageMilestoneTrack", new Color(0.45f, 0.26f, 0.13f, 0.85f));
            progress.anchorMin = new Vector2(0.16f, 0.16f);
            progress.anchorMax = new Vector2(0.84f, 0.28f);
            progress.offsetMin = Vector2.zero;
            progress.offsetMax = Vector2.zero;
            progress.GetComponent<Image>().raycastTarget = false;

            var fill = CreatePanel(progress, "ExplorationStageMilestoneFill", AccentColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01((ResolveCurrentExplorationStageForDisplay() - 1f) / (ExplorationStagesPerChapter - 1f)), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().raycastTarget = false;

            BuildExplorationMilestoneChest(hero, 3, 0.34f);
            BuildExplorationMilestoneChest(hero, 6, 0.58f);
            BuildExplorationMilestoneChest(hero, 10, 0.82f);
        }

        private void BuildExplorationMilestoneChest(RectTransform parent, int stage, float anchorX)
        {
            var chest = CreateUiStorageSlot(parent, "ExplorationMilestoneChest", new Color(0.70f, 0.30f, 0.14f, 0.96f), false, stage <= ResolveCurrentExplorationStageForDisplay() ? (Color?)AccentColor : null);
            chest.anchorMin = new Vector2(anchorX, 0.22f);
            chest.anchorMax = chest.anchorMin;
            chest.pivot = new Vector2(0.5f, 0.5f);
            chest.sizeDelta = new Vector2(54f, 42f);
            chest.anchoredPosition = Vector2.zero;
            AddIconImage(chest, "gold", 24f);
            var label = AddStyledCompactText(parent, Tr("TXT_UI_EXPLORATION_MILESTONE", stage), 17, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Dark);
            label.rectTransform.anchorMin = new Vector2(anchorX - 0.08f, 0.02f);
            label.rectTransform.anchorMax = new Vector2(anchorX + 0.08f, 0.13f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildExplorationStageRow(RectTransform parent, int stage, int current)
        {
            var cleared = stage < current;
            var available = stage == current;
            var rowColor = available
                ? new Color(0.300f, 0.175f, 0.085f, 0.98f)
                : cleared
                    ? new Color(0.185f, 0.150f, 0.112f, 0.96f)
                    : new Color(0.120f, 0.110f, 0.095f, 0.92f);
            var row = CreatePanel(parent, "ExplorationStageRow" + stage, rowColor);
            SetLayout(row, -1f, ExplorationStageRowHeight, 1f, 0f);
            var rowImage = row.GetComponent<Image>();
            rowImage.sprite = GetBattleCardShapeSprite();
            rowImage.type = Image.Type.Sliced;
            rowImage.raycastTarget = available;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var badge = CreateUiInfoBadge(row, "ExplorationStageBadge", available ? AccentColor : new Color(0.135f, 0.125f, 0.105f, 1f));
            SetLayout(badge, 100f, -1f, 0f, 1f);
            var badgeText = AddStyledText(badge, ExplorationChapterId + "-" + stage, 26, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.StatValue, UiTextSurface.Dark);
            Stretch(badgeText.rectTransform);

            var rewards = CreateContainer(row, "ExplorationStageRewards");
            SetLayout(rewards, -1f, -1f, 1f, 1f);
            var rewardsLayout = rewards.gameObject.AddComponent<HorizontalLayoutGroup>();
            rewardsLayout.spacing = 8f;
            rewardsLayout.childAlignment = TextAnchor.MiddleLeft;
            rewardsLayout.childControlWidth = false;
            rewardsLayout.childControlHeight = false;
            BuildExplorationRewardIcon(rewards, "exp", "600", cleared);
            BuildExplorationRewardIcon(rewards, "item_fire_seed", stage % 5 == 0 ? "50" : "30", cleared);
            BuildExplorationRewardIcon(rewards, "gold", stage < 5 ? "6400" : GameUiDisplayRules.FormatLargeNumber(10000), cleared);

            if (cleared)
            {
                var stamp = AddStyledText(row, Tr("TXT_UI_EXPLORATION_PASSED"), 28, FontStyle.Bold, new Color(0.55f, 0.86f, 0.72f, 1f), TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
                SetLayout(stamp.rectTransform, 142f, -1f, 0f, 1f);
            }
            else if (available)
            {
                CreateUiTextButton(row, Tr("TXT_UI_EXPLORATION_CHALLENGE"), 150f, 64f, UiComponentButtonKind.Primary, delegate
                {
                    explorationSelectedStage = ResolveCurrentExplorationStage();
                    explorationViewMode = ExplorationViewMode.PreBattle;
                    RefreshAll();
                });
            }
            else
            {
                AddStyledText(row, Tr("TXT_UI_EXPLORATION_LOCK_HINT"), 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Dark);
            }
        }

        private void BuildExplorationOccupationReward(RectTransform parent, int current)
        {
            var reward = CreatePanel(parent, "ExplorationOccupationReward", new Color(0.185f, 0.145f, 0.105f, 0.98f));
            SetLayout(reward, -1f, 128f, 1f, 0f);
            var rewardImage = reward.GetComponent<Image>();
            rewardImage.sprite = GetBattleCardShapeSprite();
            rewardImage.type = Image.Type.Sliced;
            rewardImage.raycastTarget = true;

            var layout = reward.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 14, 12, 12);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var title = CreateContainer(reward, "ExplorationOccupationTitle");
            SetLayout(title, 132f, -1f, 0f, 1f);
            var titleLayout = title.gameObject.AddComponent<VerticalLayoutGroup>();
            titleLayout.spacing = 4f;
            titleLayout.childAlignment = TextAnchor.MiddleCenter;
            titleLayout.childControlWidth = true;
            titleLayout.childControlHeight = false;
            AddStyledCompactText(title, Tr("TXT_UI_EXPLORATION_OCCUPATION_REWARD"), 19, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Dark);
            AddStyledCompactText(title, GetExplorationNodeName(Mathf.Clamp(current, 1, ExplorationStagesPerChapter)), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.StatValue, UiTextSurface.Dark);

            var rewards = CreateContainer(reward, "ExplorationOccupationRewards");
            SetLayout(rewards, -1f, -1f, 1f, 1f);
            var rewardsLayout = rewards.gameObject.AddComponent<HorizontalLayoutGroup>();
            rewardsLayout.spacing = 8f;
            rewardsLayout.childAlignment = TextAnchor.MiddleLeft;
            rewardsLayout.childControlWidth = false;
            rewardsLayout.childControlHeight = false;
            BuildExplorationRewardIcon(rewards, "exp", "600", false);
            BuildExplorationRewardIcon(rewards, "item_fire_seed", "30", false);
            BuildExplorationRewardIcon(rewards, "gold", GameUiDisplayRules.FormatLargeNumber(6400), false);

            CreateUiTextButton(reward, Tr("TXT_UI_EXPLORATION_OCCUPY"), 132f, 74f, UiComponentButtonKind.Secondary, ShowExplorationTreasureModal);
        }

        private void BuildExplorationRewardIcon(RectTransform parent, string iconKey, string amount, bool claimed)
        {
            var slot = CreateUiStorageSlot(parent, "ExplorationRewardSlot", new Color(0.145f, 0.118f, 0.085f, 0.94f), false);
            SetFixedLayout(slot, 72f, 72f);
            AddIconImage(slot, iconKey, 42f);
            var text = AddStyledCompactText(slot, amount, 16, FontStyle.Bold, claimed ? new Color(0.28f, 0.62f, 0.55f, 1f) : TextColor, TextAnchor.LowerCenter, UiTextStyle.StatValue, UiTextSurface.Dark);
            Stretch(text.rectTransform);
        }

        private void BuildExplorationPreBattle(RectTransform parent)
        {
            var root = CreatePanel(parent, "ExplorationPreBattle", new Color(0.070f, 0.058f, 0.045f, 0.98f));
            SetLayout(root, -1f, -1f, 1f, 1f);

            var field = CreatePanel(root, "ExplorationFormationField", new Color(0.210f, 0.230f, 0.155f, 0.96f));
            field.anchorMin = new Vector2(0f, 0.36f);
            field.anchorMax = Vector2.one;
            field.offsetMin = new Vector2(0f, 0f);
            field.offsetMax = Vector2.zero;
            BuildExplorationPreBattleField(field);

            var roster = CreatePanel(root, "ExplorationRosterDock", new Color(0.150f, 0.125f, 0.098f, 0.98f));
            roster.anchorMin = Vector2.zero;
            roster.anchorMax = new Vector2(1f, 0.36f);
            roster.offsetMin = Vector2.zero;
            roster.offsetMax = new Vector2(0f, -4f);
            BuildExplorationPreBattleRoster(roster);
        }

        private void BuildExplorationPreBattleField(RectTransform parent)
        {
            BuildTeamBattlefieldBackdrop(parent);
            BuildExplorationPreBattleVersusHeader(parent);
            BuildExplorationBondButtons(parent);

            foreach (var row in PlayerBattleRows)
            {
                for (var column = 1; column <= 3; column++)
                {
                    BuildCharacterSlot(parent, row, column, FindDeployedCharacter(row, column));
                }
            }

            BuildExplorationEnemyPreview(parent);
        }

        private void BuildExplorationPreBattleVersusHeader(RectTransform parent)
        {
            var header = CreatePanel(parent, "ExplorationPreBattleHeader", new Color(0.12f, 0.10f, 0.08f, 0.48f));
            header.anchorMin = new Vector2(0f, 0.86f);
            header.anchorMax = Vector2.one;
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;
            header.GetComponent<Image>().raycastTarget = false;

            var left = AddStyledText(header, Tr("TXT_UI_EXPLORATION_PREP_TITLE"), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.Dark);
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0.38f, 1f);
            left.rectTransform.offsetMin = new Vector2(16f, 0f);
            left.rectTransform.offsetMax = Vector2.zero;
            var versus = AddStyledText(header, Tr("TXT_UI_VERSUS"), 44, FontStyle.Bold, new Color(0.82f, 0.18f, 0.12f, 1f), TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Dark);
            versus.rectTransform.anchorMin = new Vector2(0.38f, 0f);
            versus.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            versus.rectTransform.offsetMin = Vector2.zero;
            versus.rectTransform.offsetMax = Vector2.zero;
            var right = AddStyledText(header, Tr("TXT_UI_EXPLORATION_BATTLE_ROUTE", ExplorationChapterId, ResolveCurrentExplorationStage()), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleRight, UiTextStyle.MainTitle, UiTextSurface.Dark);
            right.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            right.rectTransform.anchorMax = Vector2.one;
            right.rectTransform.offsetMin = Vector2.zero;
            right.rectTransform.offsetMax = new Vector2(-16f, 0f);
        }

        private void BuildExplorationBondButtons(RectTransform parent)
        {
            var left = CreateUiInfoBadge(parent, "ExplorationAllyBond", new Color(0.17f, 0.42f, 0.42f, 0.92f));
            left.anchorMin = new Vector2(0.055f, 0.74f);
            left.anchorMax = left.anchorMin;
            left.pivot = new Vector2(0.5f, 0.5f);
            left.sizeDelta = new Vector2(54f, 54f);
            left.anchoredPosition = Vector2.zero;
            AddIconImage(left, "team", 34f);

            var right = CreateUiInfoBadge(parent, "ExplorationEnemyBond", new Color(0.26f, 0.30f, 0.34f, 0.92f));
            right.anchorMin = new Vector2(0.945f, 0.74f);
            right.anchorMax = right.anchorMin;
            right.pivot = new Vector2(0.5f, 0.5f);
            right.sizeDelta = new Vector2(54f, 54f);
            right.anchoredPosition = Vector2.zero;
            AddIconImage(right, "battle", 34f);
        }

        private void BuildExplorationEnemyPreview(RectTransform parent)
        {
            TowerStageRunResult plan = null;
            try
            {
                plan = runtime.CreateTowerStageRunPlan();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Exploration enemy preview failed: " + ex.Message);
            }

            var enemies = plan != null && plan.Records.Count > 0 && plan.Records[0].Setup != null
                ? plan.Records[0].Setup.Enemies
                : null;
            for (var i = 0; i < 5; i++)
            {
                var enemy = enemies != null && i < enemies.Count ? enemies[i] : null;
                var anchor = PlaneBattleUnitAnchor(BattleSide.Enemy, i < 2 ? RuntimeGameRules.RowFront : RuntimeGameRules.RowBack, i % 3 + 1);
                var slot = CreateContainer(parent, "ExplorationEnemyPreviewSlot");
                slot.anchorMin = anchor;
                slot.anchorMax = anchor;
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(PlaneBattleUnitWidth, PlaneBattleUnitHeight);
                if (enemy == null)
                {
                    BuildExplorationEnemySilhouette(slot, i);
                    continue;
                }

                var unit = BuildCharacterDisplayUnit(enemy);
                BuildTeamFormationSlotPad(slot, unit.Row, unit.Column, false);
                var pawn = CreateContainer(slot, "EnemyPawn");
                pawn.anchorMin = new Vector2(0.05f, 0.02f);
                pawn.anchorMax = new Vector2(0.95f, 0.90f);
                pawn.offsetMin = Vector2.zero;
                pawn.offsetMax = Vector2.zero;
                if (!BuildSpriteBattlePawn(pawn, unit, PlaneBattleSpriteSize, CharacterRosterPawnBottomAnchorY, true))
                {
                    BuildPlanePawnShadow(pawn, unit);
                    BuildProceduralBattlePawn(pawn, unit);
                }
                BuildPlaneLevelBadge(slot, unit, 0.16f, 0.15f, 42f, 16);
            }
        }

        private void BuildExplorationEnemySilhouette(RectTransform parent, int index)
        {
            var body = CreatePanel(parent, "EnemySilhouette", new Color(0.05f, 0.045f, 0.04f, 0.42f));
            body.anchorMin = new Vector2(0.18f, 0.08f);
            body.anchorMax = new Vector2(0.82f, 0.78f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            var image = body.GetComponent<Image>();
            image.sprite = CreateCircleSprite(image.color, new Color(0.02f, 0.018f, 0.014f, 0.72f));
            image.raycastTarget = false;

            var label = AddStyledCompactText(parent, "?", 32, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Dark);
            Stretch(label.rectTransform);
        }

        private void BuildExplorationPreBattleRoster(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 12);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var row = CreateCharacterRosterGrid(parent, "ExplorationTeamRoster");
            var characters = new List<CharacterInstance>(runtime.State.Characters);
            characters.Sort(CompareTeamStandbyCharacters);
            foreach (var character in characters)
            {
                var unit = BuildCharacterDisplayUnit(character);
                unit.RosterReferenceText = BuildRoleRosterReferenceText(character);
                BuildCharacterRosterCard(row, unit, delegate { ShowCharacterDetail(character); }, character.TeamSlot > 0);
            }

            var filter = CreateContainer(parent, "ExplorationPreBattleFilter");
            SetLayout(filter, -1f, 48f, 1f, 0f);
            var filterLayout = filter.gameObject.AddComponent<HorizontalLayoutGroup>();
            filterLayout.spacing = 10f;
            filterLayout.childAlignment = TextAnchor.MiddleCenter;
            filterLayout.childControlWidth = false;
            filterLayout.childControlHeight = true;
            BuildExplorationFilterPill(filter, "TXT_UI_FILTER_ALL");
            BuildExplorationFilterPill(filter, "TXT_UI_ELEMENT_WATER");
            BuildExplorationFilterPill(filter, "TXT_UI_ELEMENT_FIRE");
            BuildExplorationFilterPill(filter, "TXT_UI_ELEMENT_WIND");

            var actions = CreateContainer(parent, "ExplorationPreBattleActions");
            SetLayout(actions, -1f, 76f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.padding = new RectOffset(28, 28, 0, 0);
            actionLayout.spacing = 24f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            CreateUiTextButton(actions, Tr("TXT_UI_EXPLORATION_ONE_KEY"), -1f, 68f, UiComponentButtonKind.Secondary, delegate
            {
                AddLog(Tr("TXT_UI_EXPLORATION_DEPLOY_SAVED"), false);
            });
            CreateUiTextButton(actions, Tr("TXT_UI_EXPLORATION_START"), -1f, 68f, UiComponentButtonKind.Primary, StartExplorationBattle);
        }

        private void BuildExplorationFilterPill(RectTransform parent, string textId)
        {
            var pill = CreateUiInfoBadge(parent, "ExplorationFilterPill", new Color(0.58f, 0.70f, 0.76f, 0.80f));
            SetFixedLayout(pill, 74f, 42f);
            var text = AddStyledCompactText(pill, Tr(textId), 20, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Dark);
            Stretch(text.rectTransform);
        }

        private void ShowExplorationTreasureModal()
        {
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "ExplorationTreasureMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreateUiModalPanel(modalLayer, "ExplorationTreasurePanel");
            panel.anchorMin = new Vector2(0.10f, 0.5f);
            panel.anchorMax = new Vector2(0.90f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(0f, 360f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 18);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            AddStyledText(panel, Tr("TXT_UI_EXPLORATION_TREASURE"), 36, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.Dark);
            AddStyledText(panel, Tr("TXT_UI_EXPLORATION_TREASURE_HINT"), 28, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, UiTextStyle.Body, UiTextSurface.Dark);
            CreateUiTextButton(panel, Tr("TXT_UI_EVENT_CLAIM"), -1f, 70f, UiComponentButtonKind.Primary, delegate
            {
                HideDetailModal();
                AddLog(Tr("TXT_UI_EXPLORATION_CLAIM_SUCCESS"), false);
            });
        }

        private void StartExplorationBattle()
        {
            if (explorationBattleCoroutine != null || battlePlaying || activeBattle != null)
            {
                return;
            }

            if (runtime.Team.GetDeployedTeam(runtime.State).Count == 0)
            {
                AddLog(Tr("TXT_UI_EXPLORATION_NO_TEAM"), false);
                return;
            }

            AdvanceExplorationStageIfReady();
            explorationBattleCoroutine = StartCoroutine(ExplorationBattleDriver(false));
        }

        private IEnumerator ExplorationBattleDriver(bool skipPreBattle)
        {
            HideDetailModal();
            autoMonsterRunning = false;
            eventBattlePlaying = true;
            activePanel = MainPanel.Tower;
            towerBottomDefaultContent = TowerBottomDefaultContent.Empty;
            battleStatsPanelVisible = true;
            ClearBattleCharacterDetailForBattleTransition();
            ClearPersistentCorpseLootDrops();
            runtime.BeginTowerStageRun();

            var plan = runtime.CreateTowerStageRunPlan();
            if (plan == null || !plan.Success || plan.Records.Count == 0)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                FinishExplorationBattle(false, skipPreBattle);
                yield break;
            }

            RewardResult finalRewards = null;
            var victory = true;
            for (var i = 0; i < plan.Records.Count; i++)
            {
                var record = plan.Records[i];
                var run = new TowerRunResult
                {
                    Setup = record.Setup,
                    Battle = record.Battle,
                    Rewards = record.Rewards,
                };

                yield return PlayResolvedBattle(run, record.Boss, null, true);
                if (record.Battle.Status != BattleResultStatus.PlayerWin)
                {
                    victory = false;
                    break;
                }

                finalRewards = record.Boss
                    ? runtime.SettleBossBattle(record.Battle)
                    : runtime.SettleMonsterBattle(record.Battle);
                SaveGameSilently();
            }

            FinishExplorationBattle(victory, skipPreBattle);
            ShowExplorationBattleResult(victory, finalRewards);
        }

        private void FinishExplorationBattle(bool victory, bool skipPreBattle)
        {
            eventBattlePlaying = false;
            explorationBattleCoroutine = null;
            activeBattle = null;
            battlePlaying = false;
            bossBattleActive = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            ClearTowerStageTimer();
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            explorationViewMode = victory || skipPreBattle ? ExplorationViewMode.Map : ExplorationViewMode.PreBattle;
            activePanel = MainPanel.Exploration;
            RefreshAll();
        }

        private void ShowExplorationBattleResult(bool victory, RewardResult rewards)
        {
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "ExplorationResultMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);

            var panel = CreateUiModalPanel(modalLayer, "ExplorationResultPanel");
            panel.anchorMin = new Vector2(0.10f, 0.5f);
            panel.anchorMax = new Vector2(0.90f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(0f, 430f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 18);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            AddStyledText(panel, victory ? Tr("TXT_UI_EXPLORATION_VICTORY_TITLE") : Tr("TXT_UI_EXPLORATION_DEFEAT_TITLE"), 42, FontStyle.Bold, victory ? AccentColor : new Color(0.95f, 0.35f, 0.25f, 1f), TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Dark);
            AddStyledText(panel, victory ? Tr("TXT_UI_EXPLORATION_VICTORY_BODY", runtime.State.CurrentStage) : Tr("TXT_UI_EXPLORATION_DEFEAT_BODY"), 28, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, UiTextStyle.Body, UiTextSurface.Dark);
            AddStyledText(panel, FormatEventRewards(rewards), 26, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.StatValue, UiTextSurface.Dark);

            var actions = CreateContainer(panel, "ExplorationResultActions");
            SetLayout(actions, -1f, 78f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 18f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;

            CreateUiTextButton(actions, Tr("TXT_UI_EXPLORATION_RETURN_MAP"), -1f, 70f, UiComponentButtonKind.Secondary, delegate
            {
                HideDetailModal();
                explorationViewMode = ExplorationViewMode.Map;
                RefreshAll();
            });

            if (victory && runtime.CanAdvanceTowerStage() && runtime.State.CurrentStage < ExplorationStagesPerChapter)
            {
                CreateUiTextButton(actions, Tr("TXT_UI_EXPLORATION_NEXT_STAGE"), -1f, 70f, UiComponentButtonKind.Primary, delegate
                {
                    HideDetailModal();
                    runtime.AdvanceTowerStage();
                    SaveGameSilently();
                    explorationBattleCoroutine = StartCoroutine(ExplorationBattleDriver(true));
                });
            }
        }

        private int ResolveCurrentExplorationStage()
        {
            return Mathf.Clamp(runtime == null || runtime.State == null ? 1 : runtime.State.CurrentStage, 1, ExplorationStagesPerChapter);
        }

        private int ResolveCurrentExplorationStageForDisplay()
        {
            if (runtime != null && runtime.State != null && runtime.State.TowerNextStageReady && runtime.CanAdvanceTowerStage())
            {
                return Mathf.Clamp(runtime.State.CurrentStage + 1, 1, ExplorationStagesPerChapter + 1);
            }

            return ResolveCurrentExplorationStage();
        }

        private void AdvanceExplorationStageIfReady()
        {
            if (runtime != null && runtime.State != null && runtime.State.CurrentStage < ExplorationStagesPerChapter && runtime.CanAdvanceTowerStage())
            {
                runtime.AdvanceTowerStage();
                SaveGameSilently();
            }
        }

        private bool IsExplorationChapterCleared()
        {
            return runtime != null
                && runtime.State != null
                && runtime.State.CurrentStage >= ExplorationStagesPerChapter
                && runtime.State.TowerNextStageReady;
        }

        /// <summary>
        /// 蛇形路径节点锚点，从左下到右上走 S 形
        /// x 范围 0.05~0.95 充满屏幕宽度
        /// y 范围 0.18~0.78 集中在地图区域
        /// 节点1-5从左下往上；节点6-10从右上折返
        /// </summary>
        private static Vector2[] CreateExplorationNodeAnchors()
        {
            return new[]
            {
                new Vector2(0.10f, 0.20f),
                new Vector2(0.28f, 0.28f),
                new Vector2(0.46f, 0.22f),
                new Vector2(0.64f, 0.30f),
                new Vector2(0.82f, 0.26f),
                new Vector2(0.90f, 0.42f),
                new Vector2(0.72f, 0.50f),
                new Vector2(0.52f, 0.44f),
                new Vector2(0.32f, 0.54f),
                new Vector2(0.14f, 0.64f),
            };
        }
    }
}
