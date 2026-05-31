using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Chapters;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private Sprite autoTowerWorldMapSprite;
        private Sprite chapterWorldOverviewMapSprite;
        private Sprite chapterForestMapSprite;
        private Sprite autoTowerWorldMapFogSprite;
        private string chapterTaskModalStatus;
        private Coroutine chapterWildBattleCoroutine;
        private ChapterDialoguePresentation chapterDialoguePresentation;
        private Coroutine chapterDialoguePresentationCoroutine;
        private Coroutine chapterDialogueTypewriterCoroutine;
        private ChapterWildNodeRecord activeChapterWildBattleNode;
        private int activeChapterWildSubStageIndex;
        private int activeChapterWildSubStageCount;
        private bool chapterWorldMapShowingOverview;
        private ChapterMapNodeRecord activeChapterLocationNode;
        private bool activeChapterLocationNpcOptions;

        private void BuildWorldMapModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "WorldMapModule", new Color(0.20f, 0.145f, 0.080f, 0.68f));
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var mapContent = CreatePanel(module, "WorldMapContent", new Color(0f, 0f, 0f, 0f));
            Stretch(mapContent);
            mapContent.GetComponent<Image>().raycastTarget = false;
            var mapFitter = mapContent.gameObject.AddComponent<AspectRatioFitter>();
            mapFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            mapFitter.aspectRatio = GetAutoTowerWorldMapAspectRatio();

            BuildAutoTowerWorldMapFrame(module);
            BuildAutoTowerWorldMapBackground(mapContent);
            BuildAutoTowerWorldMapIdleWash(mapContent);
            if (HasChapterWorldMap())
            {
                BuildChapterWorldMap(mapContent);
                return;
            }

            BuildAutoTowerWorldMapLockedFog(mapContent);
            BuildAutoTowerWorldMapTowerNodes(mapContent);
            BuildWorldMapAdventureDiaryHint(mapContent);
        }

        private bool HasChapterWorldMap()
        {
            return runtime != null
                && runtime.Store != null
                && runtime.Store.ChapterDefinitions != null
                && runtime.Store.ChapterDefinitions.Length > 0;
        }

        private void BuildChapterWorldMap(RectTransform parent)
        {
            var overview = runtime.GetCurrentChapterOverview();
            if (overview == null || overview.Chapter == null)
            {
                return;
            }

            if (chapterWorldMapShowingOverview)
            {
                BuildChapterWorldOverview(parent, overview.Chapter);
                return;
            }

            if (activeChapterLocationNode != null)
            {
                BuildChapterInlineLocationView(parent, overview);
                return;
            }

            BuildChapterWorldMapHeader(parent, overview);
            BuildChapterWorldMapTaskPanel(parent, overview);
            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null)
                {
                    BuildChapterWorldMapNode(parent, node, overview);
                }
            }

            BuildChapterPartyMarker(parent, overview);
        }

        private void BuildChapterWorldMapHeader(RectTransform parent, ChapterOverview overview)
        {
            var header = CreateUiSurfacePanel(parent, "ChapterWorldMapHeader", new Color(0.12f, 0.075f, 0.038f, 0.78f));
            header.anchorMin = new Vector2(0.03f, 0.88f);
            header.anchorMax = new Vector2(0.35f, 0.97f);
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;

            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 5, 5);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = true;

            var title = AddCompactText(header, runtime.Language.Get(overview.Chapter.NameTextId), 29, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, -1f, 1f, 1f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);

            CreateCompactTextButton(header, Tr("TXT_UI_CHAPTER_WORLD_MAP"), 82f, 54f, CardColor, delegate
            {
                chapterWorldMapShowingOverview = true;
                RefreshAutoTowerUi();
            });
        }

        private void BuildChapterWorldOverview(RectTransform parent, ChapterDefinitionRecord currentChapter)
        {
            BuildChapterWorldOverviewHeader(parent);

            foreach (var chapter in runtime.Store.ChapterDefinitions)
            {
                if (chapter != null)
                {
                    BuildChapterWorldOverviewNode(parent, chapter, currentChapter);
                }
            }

            BuildChapterWorldOverviewPartyMarker(parent, currentChapter);
        }

        private void BuildChapterWorldOverviewHeader(RectTransform parent)
        {
            var header = CreateUiSurfacePanel(parent, "ChapterWorldOverviewHeader", new Color(0.12f, 0.075f, 0.038f, 0.80f));
            header.anchorMin = new Vector2(0.03f, 0.88f);
            header.anchorMax = new Vector2(0.34f, 0.97f);
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;

            var title = AddCompactText(header, Tr("TXT_UI_CHAPTER_WORLD_MAP"), 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0.08f, 0.12f);
            title.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);
        }

        private void BuildChapterWorldOverviewNode(RectTransform parent, ChapterDefinitionRecord chapter, ChapterDefinitionRecord currentChapter)
        {
            var isCurrent = currentChapter != null && currentChapter.ChapterId == chapter.ChapterId;
            var unlocked = runtime.IsChapterUnlocked(chapter);
            var root = CreatePanel(parent, "ChapterOverviewNode_" + chapter.ChapterId, new Color(0f, 0f, 0f, 0.01f));
            root.anchorMin = ResolveChapterWorldOverviewAnchor(chapter);
            root.anchorMax = root.anchorMin;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = isCurrent ? new Vector2(188f, 112f) : new Vector2(168f, 98f);
            root.anchoredPosition = Vector2.zero;

            var nodeColor = unlocked ? new Color(0.34f, 0.22f, 0.10f, 0.82f) : new Color(0.30f, 0.30f, 0.26f, 0.50f);
            var body = CreateUiInfoBadge(root, "Body", nodeColor);
            body.anchorMin = new Vector2(0.07f, 0.16f);
            body.anchorMax = new Vector2(0.93f, 0.82f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            body.GetComponent<Image>().raycastTarget = false;

            var title = AddCompactText(root, runtime.Language.Get(chapter.NameTextId), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.10f, 0.48f);
            title.rectTransform.anchorMax = new Vector2(0.90f, 0.76f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 22;
            AddTextOutline(title);

            var level = AddCompactText(root, FormatChapterNodeLevelText(chapter.LevelMin, chapter.LevelMax), 18, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            level.rectTransform.anchorMin = new Vector2(0.10f, 0.24f);
            level.rectTransform.anchorMax = new Vector2(0.90f, 0.43f);
            level.rectTransform.offsetMin = Vector2.zero;
            level.rectTransform.offsetMax = Vector2.zero;
            level.horizontalOverflow = HorizontalWrapMode.Overflow;
            level.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(level);

            if (isCurrent)
            {
                BuildChapterCurrentObjectiveMarker(root);
            }

            if (!unlocked)
            {
                AddAutoTowerLockedFogLayer(root, "ChapterOverviewFog", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146f, 72f), new Color(0.72f, 0.77f, 0.74f, 0.36f));
            }

            AddCardButton(root, delegate
            {
                if (!unlocked)
                {
                    AddLog(Tr("TXT_UI_CHAPTER_ACTION_LOCKED"), false);
                    return;
                }

                var result = runtime.SwitchChapter(chapter.ChapterId);
                AddLog(FormatChapterActionResult(result), !result.Success);
                if (result.Success)
                {
                    chapterWorldMapShowingOverview = false;
                    activeChapterLocationNode = null;
                    activeChapterLocationNpcOptions = false;
                    SaveGameSilently();
                    RefreshAutoTowerUi();
                }
            });
        }

        private void BuildChapterWorldOverviewPartyMarker(RectTransform parent, ChapterDefinitionRecord chapter)
        {
            if (chapter == null)
            {
                return;
            }

            var marker = CreatePanel(parent, "ChapterWorldOverviewPartyMarker", new Color(0.10f, 0.055f, 0.030f, 0.88f));
            marker.anchorMin = ResolveChapterWorldOverviewAnchor(chapter);
            marker.anchorMax = marker.anchorMin;
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.anchoredPosition = new Vector2(0f, -60f);
            marker.sizeDelta = new Vector2(92f, 82f);
            marker.GetComponent<Image>().raycastTarget = false;
            BuildSummonerPartyMarkerContent(marker, "WorldOverviewSummoner", ResolveDeployedPartyCount());
        }

        private void BuildChapterWorldMapTaskPanel(RectTransform parent, ChapterOverview overview)
        {
            var active = FindChapterTaskView(overview, ChapterService.StatusActive);
            if (active == null || active.Record == null)
            {
                return;
            }

            var panel = CreateUiSurfacePanel(parent, "ChapterWorldMapTaskPanel", new Color(0.11f, 0.070f, 0.035f, 0.76f));
            panel.anchorMin = new Vector2(0.52f, 0.055f);
            panel.anchorMax = new Vector2(0.965f, 0.265f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var title = AddCompactText(panel, runtime.Language.Get(active.Record.TitleTextId), 30, FontStyle.Bold, AccentColor, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0.06f, 0.68f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);

            var objective = CreateContainer(panel, "ChapterTaskObjective");
            objective.anchorMin = new Vector2(0.06f, 0.12f);
            objective.anchorMax = new Vector2(0.94f, 0.66f);
            objective.offsetMin = Vector2.zero;
            objective.offsetMax = Vector2.zero;

            var desc = AddCompactText(objective, runtime.Language.Get(active.Record.DescTextId), 26, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            desc.rectTransform.anchorMin = new Vector2(0f, 0f);
            desc.rectTransform.anchorMax = new Vector2(1f, 1f);
            desc.rectTransform.offsetMin = Vector2.zero;
            desc.rectTransform.offsetMax = new Vector2(-62f, 0f);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.lineSpacing = 1.28f;
            AddTextOutline(desc);

            var progress = AddCompactText(objective, FormatChapterTaskProgress(active), 26, FontStyle.Bold, AccentColor, TextAnchor.LowerRight);
            progress.rectTransform.anchorMin = new Vector2(0.78f, 0f);
            progress.rectTransform.anchorMax = new Vector2(1f, 0.42f);
            progress.rectTransform.offsetMin = Vector2.zero;
            progress.rectTransform.offsetMax = Vector2.zero;
            progress.horizontalOverflow = HorizontalWrapMode.Overflow;
            progress.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(progress);
        }

        private static string FormatChapterTaskProgress(ChapterTaskView task)
        {
            if (task == null || task.Record == null)
            {
                return string.Empty;
            }

            var target = Math.Max(1, task.Record.TargetCount);
            var current = Math.Max(0, Math.Min(target, task.CurrentCount));
            return current + "/" + target;
        }

        private void BuildChapterWorldMapNode(RectTransform parent, ChapterNodeView view, ChapterOverview overview)
        {
            var node = view.Record;
            var root = CreatePanel(parent, ResolveChapterNodeObjectName(node), new Color(0f, 0f, 0f, 0.01f));
            root.anchorMin = ResolveChapterMapAnchor(node);
            root.anchorMax = root.anchorMin;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = view.CurrentObjective ? new Vector2(192f, 112f) : new Vector2(168f, 96f);
            root.anchoredPosition = Vector2.zero;

            var nodeColor = ResolveChapterNodeColor(node, view.Unlocked);
            var body = CreatePanel(root, "Body", nodeColor);
            body.anchorMin = new Vector2(0.09f, 0.22f);
            body.anchorMax = new Vector2(0.91f, 0.78f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            ApplyBattleCardShape(body, nodeColor);
            body.GetComponent<Image>().raycastTarget = false;

            var label = AddCompactText(root, view.Unlocked ? runtime.Language.Get(node.NameTextId) : Tr("TXT_UI_CHAPTER_NODE_LOCKED"), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = new Vector2(0.10f, 0.50f);
            label.rectTransform.anchorMax = new Vector2(0.90f, 0.76f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = 22;
            AddTextOutline(label);

            var levelText = ResolveChapterNodeLevelText(node, view.Unlocked);
            if (!string.IsNullOrWhiteSpace(levelText))
            {
                var level = AddCompactText(root, levelText, 18, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
                level.rectTransform.anchorMin = new Vector2(0.10f, 0.26f);
                level.rectTransform.anchorMax = new Vector2(0.90f, 0.44f);
                level.rectTransform.offsetMin = Vector2.zero;
                level.rectTransform.offsetMax = Vector2.zero;
                level.horizontalOverflow = HorizontalWrapMode.Overflow;
                level.verticalOverflow = VerticalWrapMode.Truncate;
                level.resizeTextForBestFit = true;
                level.resizeTextMinSize = 16;
                level.resizeTextMaxSize = 18;
                AddTextOutline(level);
            }

            if (view.CurrentObjective)
            {
                BuildChapterCurrentObjectiveMarker(root);
            }

            if (view.Unlocked && HasChapterTaskMarker(overview, node))
            {
                BuildChapterQuestMarker(root);
            }

            if (!view.Unlocked)
            {
                AddAutoTowerLockedFogLayer(root, "ChapterNodeFog", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(142f, 68f), new Color(0.72f, 0.77f, 0.74f, 0.36f));
            }

            AddCardButton(root, delegate
            {
                OpenChapterNode(node);
            });
        }

        private string ResolveChapterNodeLevelText(ChapterMapNodeRecord node, bool unlocked)
        {
            if (node == null || !unlocked)
            {
                return string.Empty;
            }

            if (node.NodeType == "Wild" && runtime.Store.ChapterWildNodeById.TryGetValue(node.RefId, out var wildNode))
            {
                return FormatChapterNodeLevelText(wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax);
            }

            if (node.NodeType == "Dungeon" && runtime.Store.ChapterDungeonById.TryGetValue(node.RefId, out var dungeon))
            {
                return FormatChapterNodeLevelText(dungeon.RecommendedLevelMin, dungeon.RecommendedLevelMax);
            }

            return string.Empty;
        }

        private static string FormatChapterNodeLevelText(int minLevel, int maxLevel)
        {
            var min = Mathf.Max(1, minLevel);
            var max = Mathf.Max(min, maxLevel);
            return min == max ? "Lv." + min : "Lv." + min + "-" + max;
        }

        private ChapterTaskView FindChapterTaskView(ChapterOverview overview, string status)
        {
            foreach (var task in overview.Tasks)
            {
                if (task != null && task.Status == status)
                {
                    return task;
                }
            }

            return null;
        }

        private void OpenChapterNode(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            var overview = runtime.GetCurrentChapterOverview();
            var view = FindChapterNodeView(overview, node.NodeId);
            if (view == null || !view.Unlocked)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_LOCKED"), false);
                return;
            }

            if (node.NodeType == "Village")
            {
                ShowChapterVillageNodeModal(node);
                return;
            }

            if (node.NodeType == "Wild")
            {
                ShowChapterWildNodeModal(node);
                return;
            }

            if (node.NodeType == "Dungeon")
            {
                ShowChapterDungeonModal(node);
            }
        }

        private static string ResolveChapterNodeObjectName(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                return "ChapterNode_Unknown";
            }

            if (node.NodeType == "Village")
            {
                return "TutorialChapterNode_Village";
            }

            if (node.NodeType == "Dungeon")
            {
                return "TutorialChapterNode_Dungeon";
            }

            if (node.NodeType == "Wild" && string.Equals(node.RefId, "wild_forest_hellhound_weapon", StringComparison.Ordinal))
            {
                return "TutorialChapterNode_Hellhound";
            }

            return "ChapterNode_" + node.NodeId;
        }

        private ChapterNodeView FindChapterNodeView(ChapterOverview overview, string nodeId)
        {
            if (overview == null)
            {
                return null;
            }

            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null && node.Record.NodeId == nodeId)
                {
                    return node;
                }
            }

            return null;
        }

        private void ShowChapterTaskModal()
        {
            if (modalLayer == null || runtime == null)
            {
                return;
            }

            var overview = runtime.GetCurrentChapterOverview();
            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "ChapterTaskMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreateUiModalPanel(modalLayer, "ChapterTaskPanel");
            panel.anchorMin = new Vector2(0.05f, 0.08f);
            panel.anchorMax = new Vector2(0.95f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var selectedStatus = ResolveChapterTaskModalStatus(overview);
            BuildChapterTaskModalHeader(panel, overview);
            BuildChapterTaskTabs(panel, selectedStatus);
            BuildChapterTaskSection(panel, overview, selectedStatus, ResolveChapterTaskTabLabel(selectedStatus));
        }

        private void BuildChapterTaskModalHeader(RectTransform parent, ChapterOverview overview)
        {
            var header = CreateContainer(parent, "ChapterTaskHeader");
            SetLayout(header, -1f, 68f, 1f, 0f);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            AddIconImage(header, "nav_task", 52f);
            var titleText = overview?.Chapter == null ? Tr("TXT_UI_CHAPTER_TASKS") : runtime.Language.Get(overview.Chapter.NameTextId) + " " + Tr("TXT_UI_CHAPTER_TASKS");
            var title = AddCompactText(header, titleText, 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 64f, 1f, 0f);
            AddTextOutline(title);
            CreateCompactTextButton(header, "X", 62f, 60f, CardColor, HideDetailModal);
        }

        private string ResolveChapterTaskModalStatus(ChapterOverview overview)
        {
            if (IsChapterTaskStatusVisible(chapterTaskModalStatus))
            {
                return chapterTaskModalStatus;
            }

            if (FindChapterTaskView(overview, ChapterService.StatusActive) != null)
            {
                chapterTaskModalStatus = ChapterService.StatusActive;
            }
            else if (FindChapterTaskView(overview, ChapterService.StatusAvailable) != null)
            {
                chapterTaskModalStatus = ChapterService.StatusAvailable;
            }
            else
            {
                chapterTaskModalStatus = ChapterService.StatusCompleted;
            }

            return chapterTaskModalStatus;
        }

        private bool IsChapterTaskStatusVisible(string status)
        {
            return status == ChapterService.StatusAvailable
                || status == ChapterService.StatusActive
                || status == ChapterService.StatusCompleted;
        }

        private void BuildChapterTaskTabs(RectTransform parent, string selectedStatus)
        {
            var tabs = CreateContainer(parent, "ChapterTaskTabs");
            SetLayout(tabs, -1f, 58f, 1f, 0f);
            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            BuildChapterTaskTab(tabs, ChapterService.StatusAvailable, selectedStatus);
            BuildChapterTaskTab(tabs, ChapterService.StatusActive, selectedStatus);
            BuildChapterTaskTab(tabs, ChapterService.StatusCompleted, selectedStatus);
        }

        private void BuildChapterTaskTab(RectTransform parent, string status, string selectedStatus)
        {
            var isSelected = status == selectedStatus;
            var color = isSelected ? AccentColor : EmptyCardColor;
            CreateCompactTextButton(parent, ResolveChapterTaskTabLabel(status), -1f, 54f, color, delegate
            {
                chapterTaskModalStatus = status;
                ShowChapterTaskModal();
            });
        }

        private void BuildChapterTaskSection(RectTransform parent, ChapterOverview overview, string status, string label)
        {
            var section = CreateUiSurfacePanel(parent, "ChapterTaskSection_" + status, new Color(0.07f, 0.05f, 0.03f, 0.88f));
            SetLayout(section, -1f, 0f, 1f, 1f);

            var layout = section.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var title = AddCompactText(section, label, 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 34f, 1f, 0f);
            AddTextOutline(title);

            var task = FindChapterTaskView(overview, status);
            if (task == null || task.Record == null)
            {
                var empty = AddCompactText(section, Tr("TXT_UI_CHAPTER_TASK_EMPTY"), 23, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
                SetLayout(empty.rectTransform, -1f, 54f, 1f, 0f);
                return;
            }

            BuildChapterTaskRow(section, task);
        }

        private string ResolveChapterTaskTabLabel(string status)
        {
            if (status == ChapterService.StatusActive)
            {
                return Tr("TXT_UI_CHAPTER_TASK_TAB_ACTIVE");
            }

            if (status == ChapterService.StatusCompleted)
            {
                return Tr("TXT_UI_CHAPTER_TASK_TAB_COMPLETED");
            }

            return Tr("TXT_UI_CHAPTER_TASK_TAB_AVAILABLE");
        }

        private void BuildChapterTaskRow(RectTransform parent, ChapterTaskView task)
        {
            var row = CreateContainer(parent, "ChapterTaskRow_" + task.Record.TaskId);
            SetLayout(row, -1f, 84f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var textBox = CreateContainer(row, "ChapterTaskText");
            SetLayout(textBox, -1f, 84f, 1f, 0f);
            var textLayout = textBox.gameObject.AddComponent<VerticalLayoutGroup>();
            textLayout.spacing = 2f;
            textLayout.childControlWidth = true;
            textLayout.childControlHeight = false;

            var title = AddCompactText(textBox, runtime.Language.Get(task.Record.TitleTextId), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 32f, 1f, 0f);
            AddTextOutline(title);

            var desc = AddCompactText(textBox, runtime.Language.Get(task.Record.DescTextId), 21, FontStyle.Bold, MutedTextColor, TextAnchor.UpperLeft);
            SetLayout(desc.rectTransform, -1f, 48f, 1f, 0f);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;

            if (task.Status == ChapterService.StatusAvailable)
            {
                CreateCompactTextButton(row, Tr("TXT_UI_CHAPTER_ACCEPT_TASK"), 140f, 70f, AccentColor, delegate
                {
                    var result = runtime.AcceptChapterTask(task.Record.TaskId);
                    AddLog(FormatChapterActionResult(result), !result.Success);
                    if (result.Success)
                    {
                        SaveGameSilently();
                        chapterTaskModalStatus = ChapterService.StatusActive;
                    }

                    ShowChapterTaskModal();
                });
            }
            else if (task.Status == ChapterService.StatusActive)
            {
                CreateCompactTextButton(row, Tr("TXT_UI_CHAPTER_GO_TARGET"), 140f, 70f, AccentColor, delegate
                {
                    HideDetailModal();
                    OpenChapterTaskTarget(task.Record);
                });
            }
        }

        private void OpenChapterTaskTarget(ChapterTaskRecord task)
        {
            if (task == null)
            {
                return;
            }

            if (task.ObjectiveType == "VisitNode" && runtime.Store.ChapterMapNodeById.TryGetValue(task.ObjectiveRefId, out var visitNode))
            {
                OpenChapterNode(visitNode);
                return;
            }

            foreach (var nodeView in runtime.GetCurrentChapterOverview().Nodes)
            {
                var refNode = nodeView.Record;
                if (refNode != null && refNode.RefId == task.ObjectiveRefId)
                {
                    OpenChapterNode(refNode);
                    return;
                }
            }

            AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
        }

        private void ShowChapterWildNodeModal(ChapterMapNodeRecord node)
        {
            if (node == null || !runtime.Store.ChapterWildNodeById.ContainsKey(node.RefId))
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            activeChapterLocationNode = node;
            activeChapterLocationNpcOptions = false;
            RefreshAutoTowerUi();
        }

        private void ShowChapterVillageNodeModal(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            activeChapterLocationNode = node;
            activeChapterLocationNpcOptions = false;
            RefreshAutoTowerUi();
        }

        private void ShowChapterVillageNpcOptions(ChapterMapNodeRecord node, ChapterTaskView task)
        {
            activeChapterLocationNode = node;
            activeChapterLocationNpcOptions = true;
            RefreshAutoTowerUi();
        }

        private void BuildChapterInlineLocationView(RectTransform parent, ChapterOverview overview)
        {
            var node = activeChapterLocationNode;
            if (node == null)
            {
                return;
            }

            if (!IsChapterInlineLocationNodeValid(overview, node))
            {
                activeChapterLocationNode = null;
                activeChapterLocationNpcOptions = false;
                BuildChapterWorldMap(parent);
                return;
            }

            if (node.NodeType == "Village")
            {
                BuildChapterInlineVillageLocation(parent, overview, node);
                return;
            }

            if (node.NodeType == "Wild")
            {
                BuildChapterInlineWildLocation(parent, node);
                return;
            }

            if (node.NodeType == "Dungeon")
            {
                BuildChapterInlineDungeonLocation(parent, node);
            }
        }

        private bool IsChapterInlineLocationNodeValid(ChapterOverview overview, ChapterMapNodeRecord node)
        {
            var view = FindChapterNodeView(overview, node?.NodeId);
            return view != null && view.Unlocked;
        }

        private void BuildChapterInlineVillageLocation(RectTransform parent, ChapterOverview overview, ChapterMapNodeRecord node)
        {
            var task = FindChapterTaskAtNode(overview, node);
            var title = activeChapterLocationNpcOptions ? Tr("TXT_UI_CHAPTER_ELDER") : runtime.Language.Get(node.NameTextId);
            var subtitle = activeChapterLocationNpcOptions ? runtime.Language.Get(node.NameTextId) : Tr("TXT_UI_CHAPTER_VILLAGE_DETAIL");
            var desc = runtime.Language.Get(node.DescTextId);
            var shell = BuildChapterInlineLocationShell(parent, title, subtitle, desc, ResolveChapterLocationSceneColor(node), out _, out var actions);

            if (activeChapterLocationNpcOptions)
            {
                BuildChapterLocationButtonRow(actions, "TutorialChapterNpc_Talk", Tr("TXT_UI_CHAPTER_TALK"), "team", delegate
                {
                    StartChapterDialoguePresentation(node, task, false);
                });

                if (task != null && task.Record != null)
                {
                    BuildChapterLocationButtonRow(actions, "TutorialChapterNpc_Task", runtime.Language.Get(task.Record.TitleTextId) + " !", "nav_task", delegate
                    {
                        StartChapterDialoguePresentation(node, task, true);
                    });
                }
            }
            else
            {
                var elderLabel = Tr("TXT_UI_CHAPTER_ELDER") + (task != null ? " !" : string.Empty);
                BuildChapterLocationButtonRow(actions, "TutorialChapterNpc_Elder", elderLabel, "nav_task", delegate
                {
                    ShowChapterVillageNpcOptions(node, task);
                });
            }

            shell.SetAsLastSibling();
        }

        private void BuildChapterInlineWildLocation(RectTransform parent, ChapterMapNodeRecord node)
        {
            if (!runtime.Store.ChapterWildNodeById.TryGetValue(node.RefId, out var wildNode))
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                activeChapterLocationNode = null;
                activeChapterLocationNpcOptions = false;
                return;
            }

            var shell = BuildChapterInlineLocationShell(
                parent,
                runtime.Language.Get(wildNode.NameTextId),
                Tr("TXT_UI_CHAPTER_WILD_DETAIL"),
                runtime.Language.Get(wildNode.DescTextId),
                ResolveChapterLocationSceneColor(node),
                out var scene,
                out var actions);

            BuildChapterWildScenePreview(scene, wildNode);
            BuildChapterLocationInfoGrid(actions, new[]
            {
                new ChapterLocationInfoItem("battle", string.Format(Tr("TXT_UI_CHAPTER_RECOMMENDED_LEVEL"), wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax)),
                new ChapterLocationInfoItem("nav_bag", string.Format(Tr("TXT_UI_CHAPTER_TARGET_SLOT"), FormatChapterEquipmentSlot(wildNode.TargetEquipmentSlot))),
                new ChapterLocationInfoItem("bag", Tr("TXT_UI_CHAPTER_POSSIBLE_DROPS")),
                new ChapterLocationInfoItem("quality_r", Tr("TXT_UI_CHAPTER_DROP_RANDOM_GEAR")),
            });
            BuildChapterLocationButtonRow(actions, "TutorialChapterAction_IdleBattle", Tr("TXT_UI_CHAPTER_START_WILD"), "battle", delegate
            {
                activeChapterLocationNode = null;
                activeChapterLocationNpcOptions = false;
                StartChapterWildBattle(wildNode);
            });

            shell.SetAsLastSibling();
        }

        private void BuildChapterInlineDungeonLocation(RectTransform parent, ChapterMapNodeRecord node)
        {
            if (!runtime.Store.ChapterDungeonById.TryGetValue(node.RefId, out var dungeon))
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                activeChapterLocationNode = null;
                activeChapterLocationNpcOptions = false;
                return;
            }

            var shell = BuildChapterInlineLocationShell(
                parent,
                runtime.Language.Get(dungeon.NameTextId),
                Tr("TXT_UI_CHAPTER_DUNGEON_DETAIL"),
                runtime.Language.Get(dungeon.DescTextId),
                ResolveChapterLocationSceneColor(node),
                out _,
                out var actions);

            BuildChapterLocationInfoLine(actions, string.Format(Tr("TXT_UI_CHAPTER_RECOMMENDED_LEVEL"), dungeon.RecommendedLevelMin, dungeon.RecommendedLevelMax), "battle");
            BuildChapterLocationInfoLine(actions, string.Format(Tr("TXT_UI_CHAPTER_FOOD_COST"), dungeon.FoodCost), "currency_food");
            BuildChapterLocationButtonRow(actions, "TutorialChapterAction_EnterDungeon", Tr("TXT_UI_CHAPTER_START_DUNGEON"), "tower_gate", delegate
            {
                EnterChapterDungeonPlaceholder();
            });

            shell.SetAsLastSibling();
        }

        private void StartChapterDialoguePresentation(ChapterMapNodeRecord node, ChapterTaskView task, bool progressTask)
        {
            if (node == null)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            if (chapterDialoguePresentationCoroutine != null)
            {
                StopCoroutine(chapterDialoguePresentationCoroutine);
                chapterDialoguePresentationCoroutine = null;
            }

            StopChapterDialogueTypewriter();

            chapterDialoguePresentation = new ChapterDialoguePresentation
            {
                Node = node,
                Task = task,
                ProgressTask = progressTask,
                EnterProgress = 0f,
                DialogueVisible = false,
                DialogueLineIndex = 0,
                TypewriterVisibleChars = 0,
                TypewriterCharProgress = 0f,
            };

            activePanel = MainPanel.Tower;
            activeChapterLocationNode = null;
            activeChapterLocationNpcOptions = false;
            chapterDialoguePresentationCoroutine = StartCoroutine(AnimateChapterDialoguePresentation());
        }

        private void EnterChapterDungeonPlaceholder()
        {
            AddLog(Tr("TXT_UI_CHAPTER_DUNGEON_PLACEHOLDER"), false);
            activeChapterLocationNode = null;
            activeChapterLocationNpcOptions = false;
            RefreshAutoTowerUi();
        }

        private bool TryOpenTutorialChapterVillage()
        {
            var node = FindCurrentChapterNodeByType("Village", null);
            if (node == null)
            {
                return false;
            }

            activePanel = MainPanel.Tower;
            chapterWorldMapShowingOverview = false;
            OpenChapterNode(node);
            return true;
        }

        private bool TryOpenTutorialChapterWild(string wildNodeId)
        {
            var node = FindCurrentChapterNodeByType("Wild", wildNodeId);
            if (node == null)
            {
                return false;
            }

            activePanel = MainPanel.Tower;
            chapterWorldMapShowingOverview = false;
            OpenChapterNode(node);
            return true;
        }

        private bool TryOpenTutorialChapterDungeon()
        {
            var node = FindCurrentChapterNodeByType("Dungeon", null);
            if (node == null)
            {
                return false;
            }

            activePanel = MainPanel.Tower;
            chapterWorldMapShowingOverview = false;
            OpenChapterNode(node);
            return true;
        }

        private ChapterMapNodeRecord FindCurrentChapterNodeByType(string nodeType, string refId)
        {
            var overview = runtime == null ? null : runtime.GetCurrentChapterOverview();
            if (overview == null || overview.Nodes == null)
            {
                return null;
            }

            foreach (var view in overview.Nodes)
            {
                var node = view?.Record;
                if (node == null || !string.Equals(node.NodeType, nodeType, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(refId) && !string.Equals(node.RefId, refId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (view.Unlocked)
                {
                    return node;
                }
            }

            return null;
        }

        private bool TryShowTutorialChapterNpcOptions()
        {
            var overview = runtime == null ? null : runtime.GetCurrentChapterOverview();
            var node = activeChapterLocationNode ?? FindCurrentChapterNodeByType("Village", null);
            if (node == null || !IsChapterInlineLocationNodeValid(overview, node))
            {
                return false;
            }

            activePanel = MainPanel.Tower;
            ShowChapterVillageNpcOptions(node, FindChapterTaskAtNode(overview, node));
            return true;
        }

        private bool TryStartTutorialChapterVillageTask()
        {
            var overview = runtime == null ? null : runtime.GetCurrentChapterOverview();
            var node = activeChapterLocationNode ?? FindCurrentChapterNodeByType("Village", null);
            if (node == null)
            {
                return false;
            }

            var task = FindChapterTaskAtNode(overview, node);
            if (task == null || task.Record == null)
            {
                return false;
            }

            activePanel = MainPanel.Tower;
            StartChapterDialoguePresentation(node, task, true);
            return true;
        }

        private bool TryStartTutorialChapterWildBattle(string wildNodeId)
        {
            if (string.IsNullOrWhiteSpace(wildNodeId) || !runtime.Store.ChapterWildNodeById.TryGetValue(wildNodeId, out var wildNode))
            {
                return false;
            }

            activePanel = MainPanel.Tower;
            activeChapterLocationNode = null;
            activeChapterLocationNpcOptions = false;
            StartChapterWildBattle(wildNode);
            return true;
        }

        private bool TryEnterTutorialChapterDungeon()
        {
            activePanel = MainPanel.Tower;
            EnterChapterDungeonPlaceholder();
            return true;
        }

        private IEnumerator AnimateChapterDialoguePresentation()
        {
            var duration = 1.05f;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                if (chapterDialoguePresentation == null)
                {
                    chapterDialoguePresentationCoroutine = null;
                    yield break;
                }

                chapterDialoguePresentation.EnterProgress = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                RefreshAutoTowerUi();
                yield return null;
            }

            if (chapterDialoguePresentation != null)
            {
                chapterDialoguePresentation.EnterProgress = 1f;
                chapterDialoguePresentation.DialogueVisible = true;
                RefreshAutoTowerUi();
                StartChapterDialogueTypewriter();
            }

            chapterDialoguePresentationCoroutine = null;
        }

        private void AdvanceChapterDialoguePresentation(bool continueTask)
        {
            var presentation = chapterDialoguePresentation;
            if (presentation == null)
            {
                return;
            }

            if (continueTask && presentation.DialogueVisible)
            {
                var line = ResolveCurrentChapterDialogueLine(presentation);
                if (!presentation.TypewriterComplete)
                {
                    presentation.TypewriterVisibleChars = line.Line.Length;
                    presentation.TypewriterComplete = true;
                    StopChapterDialogueTypewriter();
                    RefreshAutoTowerUi();
                    return;
                }

                if (presentation.DialogueLineIndex < ResolveChapterDialogueLines(presentation).Count - 1)
                {
                    presentation.DialogueLineIndex++;
                    presentation.TypewriterVisibleChars = 0;
                    presentation.TypewriterCharProgress = 0f;
                    presentation.TypewriterComplete = false;
                    RefreshAutoTowerUi();
                    StartChapterDialogueTypewriter();
                    return;
                }
            }

            FinishChapterDialoguePresentation(continueTask);
        }

        private void FinishChapterDialoguePresentation(bool continueTask)
        {
            var presentation = chapterDialoguePresentation;
            if (chapterDialoguePresentationCoroutine != null)
            {
                StopCoroutine(chapterDialoguePresentationCoroutine);
                chapterDialoguePresentationCoroutine = null;
            }

            StopChapterDialogueTypewriter();
            chapterDialoguePresentation = null;
            if (continueTask && presentation != null && presentation.ProgressTask && presentation.Task?.Record != null)
            {
                ProgressChapterLocationTask(presentation.Node, presentation.Task);
            }

            RefreshAll();
        }

        private void ProgressChapterLocationTask(ChapterMapNodeRecord node, ChapterTaskView task)
        {
            if (task == null || task.Record == null)
            {
                return;
            }

            ChapterActionResult result = null;
            if (task.Status == ChapterService.StatusAvailable)
            {
                result = runtime.AcceptChapterTask(task.Record.TaskId);
            }

            if (task.Record.ObjectiveType == "VisitNode" && task.Record.ObjectiveRefId == node.NodeId)
            {
                result = runtime.VisitChapterNode(node.NodeId);
            }

            if (result != null)
            {
                AddLog(FormatChapterActionResult(result), !result.Success);
                if (result.Success)
                {
                    AdvanceChapterMapTutorialAfterVillageTask();
                    SaveGameSilently();
                }
            }
        }

        private void AdvanceChapterMapTutorialAfterVillageTask()
        {
            if (runtime == null || runtime.State == null || IsTutorialFullyUnlocked() || !HasChapterWorldMap())
            {
                return;
            }

            if (runtime.State.TutorialStep == 3)
            {
                runtime.State.TutorialStep = 4;
            }
        }

        private void StartChapterDialogueTypewriter()
        {
            StopChapterDialogueTypewriter();
            if (chapterDialoguePresentation == null || !chapterDialoguePresentation.DialogueVisible)
            {
                return;
            }

            chapterDialogueTypewriterCoroutine = StartCoroutine(AnimateChapterDialogueTypewriter());
        }

        private IEnumerator AnimateChapterDialogueTypewriter()
        {
            const float charsPerSecond = 24f;
            while (chapterDialoguePresentation != null)
            {
                var line = ResolveCurrentChapterDialogueLine(chapterDialoguePresentation).Line ?? string.Empty;
                var targetLength = line.Length;
                if (chapterDialoguePresentation.TypewriterVisibleChars >= targetLength)
                {
                    chapterDialoguePresentation.TypewriterVisibleChars = targetLength;
                    chapterDialoguePresentation.TypewriterComplete = true;
                    RefreshAutoTowerUi();
                    break;
                }

                chapterDialoguePresentation.TypewriterCharProgress = Mathf.Min(
                    targetLength,
                    chapterDialoguePresentation.TypewriterCharProgress + charsPerSecond * Time.deltaTime);
                chapterDialoguePresentation.TypewriterVisibleChars = Mathf.Min(
                    targetLength,
                    Mathf.FloorToInt(chapterDialoguePresentation.TypewriterCharProgress));
                chapterDialoguePresentation.TypewriterComplete = chapterDialoguePresentation.TypewriterVisibleChars >= targetLength;
                RefreshAutoTowerUi();
                yield return null;
            }

            chapterDialogueTypewriterCoroutine = null;
        }

        private void StopChapterDialogueTypewriter()
        {
            if (chapterDialogueTypewriterCoroutine != null)
            {
                StopCoroutine(chapterDialogueTypewriterCoroutine);
                chapterDialogueTypewriterCoroutine = null;
            }
        }

        private List<ChapterDialogueLine> ResolveChapterDialogueLines(ChapterDialoguePresentation presentation)
        {
            var lines = new List<ChapterDialogueLine>();
            var baseKey = ResolveChapterDialogueBaseKey(presentation);
            if (!string.IsNullOrWhiteSpace(baseKey))
            {
                for (var index = 1; index <= 20; index++)
                {
                    var prefix = baseKey + "_" + index.ToString("00");
                    var speakerId = prefix + "_SPEAKER";
                    var lineId = prefix + "_LINE";
                    if (!runtime.Store.LanguageTextById.ContainsKey(speakerId) || !runtime.Store.LanguageTextById.ContainsKey(lineId))
                    {
                        break;
                    }

                    lines.Add(new ChapterDialogueLine(runtime.Language.Get(speakerId), runtime.Language.Get(lineId)));
                }
            }

            if (lines.Count == 0)
            {
                lines.Add(new ChapterDialogueLine(Tr("TXT_UI_CHAPTER_ELDER"), runtime.Language.Get(presentation.Node.DescTextId)));
                if (presentation.Task?.Record != null)
                {
                    lines.Add(new ChapterDialogueLine(Tr("TXT_UI_CHAPTER_PLAYER"), runtime.Language.Get(presentation.Task.Record.DescTextId)));
                }
            }

            return lines;
        }

        private ChapterDialogueLine ResolveCurrentChapterDialogueLine(ChapterDialoguePresentation presentation)
        {
            var lines = ResolveChapterDialogueLines(presentation);
            var index = Mathf.Clamp(presentation.DialogueLineIndex, 0, lines.Count - 1);
            return lines[index];
        }

        private static string ResolveChapterDialogueBaseKey(ChapterDialoguePresentation presentation)
        {
            var taskId = presentation?.Task?.Record?.TaskId;
            if (!string.IsNullOrWhiteSpace(taskId))
            {
                return "TXT_CHAPTER_DIALOG_" + taskId.ToUpperInvariant();
            }

            var nodeId = presentation?.Node?.NodeId;
            return string.IsNullOrWhiteSpace(nodeId) ? string.Empty : "TXT_CHAPTER_DIALOG_" + nodeId.ToUpperInvariant();
        }

        private void StartChapterWildBattle(ChapterWildNodeRecord wildNode)
        {
            if (wildNode == null || chapterWildBattleCoroutine != null || battlePlaying || activeBattle != null)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            FinishChapterDialoguePresentation(false);
            chapterWildBattleCoroutine = StartCoroutine(ChapterWildBattleDriver(wildNode));
        }

        private sealed class ChapterDialoguePresentation
        {
            public ChapterMapNodeRecord Node;
            public ChapterTaskView Task;
            public bool ProgressTask;
            public float EnterProgress;
            public bool DialogueVisible;
            public int DialogueLineIndex;
            public int TypewriterVisibleChars;
            public float TypewriterCharProgress;
            public bool TypewriterComplete;
        }

        private readonly struct ChapterDialogueLine
        {
            public readonly string Speaker;
            public readonly string Line;

            public ChapterDialogueLine(string speaker, string line)
            {
                Speaker = speaker;
                Line = line;
            }
        }

        private IEnumerator ChapterWildBattleDriver(ChapterWildNodeRecord wildNode)
        {
            activePanel = MainPanel.Tower;
            activeChapterWildBattleNode = wildNode;
            activeChapterWildSubStageIndex = 1;
            activeChapterWildSubStageCount = GetChapterWildSubStageCount(wildNode);
            autoMonsterRunning = false;
            pendingMonsterTravel = false;
            towerBottomDefaultContent = EnableMainWorldMap
                ? TowerBottomDefaultContent.WorldMap
                : TowerBottomDefaultContent.Empty;
            ClearBattleCharacterDetailForBattleTransition();
            ClearPersistentCorpseLootDrops();
            var completedSubStages = 0;
            var restartAfterDefeat = false;
            while (completedSubStages < activeChapterWildSubStageCount)
            {
                TowerRunResult run;
                try
                {
                    run = runtime.CreateChapterWildBattle(wildNode.WildNodeId, completedSubStages);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Chapter wild battle failed: " + ex.Message);
                    AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                    ClearChapterWildBattleState(false);
                    yield break;
                }

                activeChapterWildSubStageIndex = completedSubStages + 1;
                activeBattle = run;
                CaptureBattleHpSnapshot(run.Battle);
                ResetBattleRuntimeStats(run.Battle);
                bossBattleActive = run.Setup != null && run.Setup.EncounterType == TowerStageRoute.EncounterBoss;
                battlePlaying = true;
                battlePreparing = true;
                battleInterrupted = false;
                battleTimeLimitReached = false;
                EnsureTowerStageTimer();
                displayRound = BattlePrepareSeconds;
                RefreshAutoTowerUi();
                EnsureActiveBattleViews(run.Battle);

                var enemiesHiddenForEntry = HideEnemiesAtBattleEntryStart();
                yield return AnimateTowerSearchBeforeBattle();
                RestoreEnemiesAtBattleEntryStart(enemiesHiddenForEntry);
                var entryNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_ENTER"), null, 1.25f));
                yield return AnimateEnemyBattleEntry();
                yield return entryNotice;
                yield return ShowPreBattleFaceOffChatter();

                battlePreparing = false;
                displayRound = 1;
                if (battleRoundText != null)
                {
                    battleRoundText.text = GetBattleRoundLabel();
                }

                yield return AnimateBattle(run.Battle);

                lastBattlePlayerWon = run.Battle.Status == BattleResultStatus.PlayerWin;
                if (!lastBattlePlayerWon)
                {
                    var defeatNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_LOSE"), null, 1.8f));
                    yield return AnimateBattleDefeatFade();
                    yield return defeatNotice;
                    restartAfterDefeat = true;
                    break;
                }

                completedSubStages++;
                var finalSubStage = completedSubStages >= activeChapterWildSubStageCount;
                if (finalSubStage)
                {
                    var wasCurrentObjective = IsChapterWildNodeCurrentObjective(wildNode.WildNodeId);
                    var result = runtime.SettleChapterWildBattle(wildNode.WildNodeId, run.Battle);
                    AddLog(FormatChapterActionResult(result), !result.Success);
                    SaveGameSilently();
                    RefreshStatus();
                    yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), null, 1.8f);
                    yield return new WaitForSeconds(GetScaledTowerWaitSeconds(0.45f));
                    ResetChapterWildBattleRoundState();
                    activeBattle = null;
                    if (result.Success && wasCurrentObjective && !IsChapterWildNodeCurrentObjective(wildNode.WildNodeId))
                    {
                        break;
                    }

                    completedSubStages = 0;
                    activeChapterWildSubStageIndex = 1;
                    continue;
                }

                yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), null, 1.0f);
                yield return new WaitForSeconds(GetScaledTowerWaitSeconds(0.35f));
                ResetChapterWildBattleRoundState();
                activeBattle = null;
            }

            ClearChapterWildBattleState(restartAfterDefeat);
            RefreshAutoTowerUi();
            if (restartAfterDefeat)
            {
                yield return new WaitForSeconds(GetScaledTowerWaitSeconds(0.45f));
                if (activePanel == MainPanel.Tower && activeBattle == null && !battlePlaying && chapterWildBattleCoroutine == null)
                {
                    chapterWildBattleCoroutine = StartCoroutine(ChapterWildBattleDriver(wildNode));
                }
            }
        }

        private bool IsChapterWildNodeCurrentObjective(string wildNodeId)
        {
            if (runtime == null || string.IsNullOrWhiteSpace(wildNodeId))
            {
                return false;
            }

            var overview = runtime.GetCurrentChapterOverview();
            if (overview == null || overview.Tasks == null)
            {
                return false;
            }

            foreach (var task in overview.Tasks)
            {
                var record = task?.Record;
                if (record == null || task.Status != SuperTower.Runtime.Chapters.ChapterService.StatusActive)
                {
                    continue;
                }

                if (record.ObjectiveType == "ClearWildBoss" && record.ObjectiveRefId == wildNodeId)
                {
                    return true;
                }
            }

            return false;
        }

        private int GetChapterWildSubStageCount(ChapterWildNodeRecord wildNode)
        {
            var stageId = wildNode == null ? 1 : Math.Max(1, wildNode.RecommendedLevelMin);
            return Math.Max(1, TowerStageRoute.GetSubStageCount(stageId));
        }

        private void ResetChapterWildBattleRoundState()
        {
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            bossBattleActive = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            displayRound = 0;
        }

        private void ClearChapterWildBattleState(bool keepNodeForRestart)
        {
            activeBattle = null;
            ResetChapterWildBattleRoundState();
            battlePlaying = false;
            ClearTowerStageTimer();
            chapterWildBattleCoroutine = null;
            if (!keepNodeForRestart)
            {
                activeChapterWildBattleNode = null;
                activeChapterWildSubStageIndex = 0;
                activeChapterWildSubStageCount = 0;
            }
        }

        private void ShowChapterDungeonModal(ChapterMapNodeRecord node)
        {
            if (node == null || !runtime.Store.ChapterDungeonById.ContainsKey(node.RefId))
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            activeChapterLocationNode = node;
            activeChapterLocationNpcOptions = false;
            RefreshAutoTowerUi();
        }

        private RectTransform BuildChapterLocationShell(string title, string subtitle, string desc, Color sceneColor, out RectTransform scene, out RectTransform actions)
        {
            var mask = CreatePanel(modalLayer, "ChapterLocationMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreateUiModalPanel(modalLayer, "ChapterLocationPanel");
            panel.anchorMin = new Vector2(0.055f, 0.12f);
            panel.anchorMax = new Vector2(0.945f, 0.86f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(panel, "ChapterLocationHeader");
            SetLayout(header, -1f, 70f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;

            var titleText = AddCompactText(header, title, 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(titleText.rectTransform, -1f, 66f, 1f, 0f);
            AddTextOutline(titleText);
            CreateCompactTextButton(header, "X", 62f, 60f, CardColor, HideDetailModal);

            scene = CreatePanel(panel, "ChapterLocationScene", sceneColor);
            SetLayout(scene, -1f, 210f, 1f, 0f);
            ApplyBattleCardShape(scene, sceneColor);
            scene.GetComponent<Image>().raycastTarget = false;

            var sceneWash = CreatePanel(scene, "SceneWash", new Color(0.94f, 0.72f, 0.38f, 0.10f));
            Stretch(sceneWash);
            sceneWash.GetComponent<Image>().raycastTarget = false;

            var subtitleText = AddCompactText(scene, subtitle, 28, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            subtitleText.rectTransform.anchorMin = new Vector2(0.045f, 0.77f);
            subtitleText.rectTransform.anchorMax = new Vector2(0.955f, 0.94f);
            subtitleText.rectTransform.offsetMin = Vector2.zero;
            subtitleText.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(subtitleText);

            var body = AddCompactText(scene, desc, 25, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.rectTransform.anchorMin = new Vector2(0.045f, 0.14f);
            body.rectTransform.anchorMax = new Vector2(0.955f, 0.70f);
            body.rectTransform.offsetMin = Vector2.zero;
            body.rectTransform.offsetMax = Vector2.zero;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.lineSpacing = 1.30f;
            AddTextOutline(body);

            actions = CreatePanel(panel, "ChapterLocationActions", new Color(0.07f, 0.048f, 0.026f, 0.74f));
            SetLayout(actions, -1f, 0f, 1f, 1f);
            ApplyBattleCardShape(actions, new Color(0.07f, 0.048f, 0.026f, 0.74f));
            var actionLayout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
            actionLayout.padding = new RectOffset(14, 14, 12, 12);
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = false;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childForceExpandHeight = false;
            return panel;
        }

        private RectTransform BuildChapterInlineLocationShell(RectTransform parent, string title, string subtitle, string desc, Color sceneColor, out RectTransform scene, out RectTransform actions)
        {
            var panel = CreateUiSurfacePanel(parent, "ChapterInlineLocationPanel", PanelColor);
            Stretch(panel);

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "ChapterInlineLocationHeader");
            SetLayout(header, -1f, 54f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;

            var titleBox = CreateContainer(header, "ChapterInlineLocationTitleBox");
            SetLayout(titleBox, -1f, 54f, 1f, 0f);

            var titleText = AddCompactText(titleBox, title, 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            Stretch(titleText.rectTransform);
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleText.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(titleText);

            CreateCompactTextButton(header, "X", 58f, 52f, CardColor, delegate
            {
                activeChapterLocationNode = null;
                activeChapterLocationNpcOptions = false;
                RefreshAutoTowerUi();
            });

            scene = CreatePanel(panel, "ChapterInlineLocationScene", sceneColor);
            SetLayout(scene, -1f, 260f, 1f, 0f);
            ApplyBattleCardShape(scene, sceneColor);
            scene.GetComponent<Image>().raycastTarget = false;

            var sceneWash = CreatePanel(scene, "SceneWash", new Color(0.95f, 0.74f, 0.42f, 0.12f));
            Stretch(sceneWash);
            sceneWash.GetComponent<Image>().raycastTarget = false;

            BuildChapterInlineSceneBackdrop(scene, subtitle);

            var body = AddCompactText(scene, desc, 25, FontStyle.Bold, TextColor, TextAnchor.LowerLeft);
            body.rectTransform.anchorMin = new Vector2(0.045f, 0.06f);
            body.rectTransform.anchorMax = new Vector2(0.955f, 0.26f);
            body.rectTransform.offsetMin = Vector2.zero;
            body.rectTransform.offsetMax = Vector2.zero;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.lineSpacing = 1.25f;
            AddTextOutline(body);

            actions = CreateUiSurfacePanel(panel, "ChapterInlineLocationActions", new Color(0.07f, 0.048f, 0.026f, 0.74f));
            SetLayout(actions, -1f, 0f, 1f, 0.88f);
            var actionLayout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
            actionLayout.padding = new RectOffset(14, 14, 12, 12);
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = false;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childForceExpandHeight = false;
            return panel;
        }

        private void BuildChapterInlineSceneBackdrop(RectTransform scene, string subtitle)
        {
            var horizon = CreatePanel(scene, "SceneHorizon", new Color(0.08f, 0.055f, 0.030f, 0.36f));
            horizon.anchorMin = new Vector2(0f, 0.58f);
            horizon.anchorMax = new Vector2(1f, 1f);
            horizon.offsetMin = Vector2.zero;
            horizon.offsetMax = Vector2.zero;
            horizon.GetComponent<Image>().raycastTarget = false;

            var floor = CreatePanel(scene, "SceneFloor", new Color(0.42f, 0.28f, 0.13f, 0.30f));
            floor.anchorMin = new Vector2(0f, 0f);
            floor.anchorMax = new Vector2(1f, 0.34f);
            floor.offsetMin = Vector2.zero;
            floor.offsetMax = Vector2.zero;
            floor.GetComponent<Image>().raycastTarget = false;

            var subtitleText = AddCompactText(scene, subtitle, 22, FontStyle.Bold, MutedTextColor, TextAnchor.UpperLeft);
            subtitleText.rectTransform.anchorMin = new Vector2(0.045f, 0.82f);
            subtitleText.rectTransform.anchorMax = new Vector2(0.955f, 0.94f);
            subtitleText.rectTransform.offsetMin = Vector2.zero;
            subtitleText.rectTransform.offsetMax = Vector2.zero;
            subtitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            subtitleText.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(subtitleText);
        }

        private void BuildChapterLocationInfoLine(RectTransform parent, string text, string iconKey)
        {
            var row = CreateContainer(parent, "ChapterLocationInfoLine");
            SetLayout(row, -1f, 52f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            AddIconImage(row, ResolveSafeChapterLocationIconKey(iconKey), 32f);
            var label = AddCompactText(row, text, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(label.rectTransform, -1f, 44f, 1f, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(label);
        }

        private void BuildChapterLocationInfoGrid(RectTransform parent, ChapterLocationInfoItem[] items)
        {
            if (parent == null || items == null || items.Length == 0)
            {
                return;
            }

            var grid = CreateContainer(parent, "ChapterLocationInfoGrid");
            SetLayout(grid, -1f, 150f, 1f, 0f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = new Vector2(10f, 10f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            layout.cellSize = new Vector2(314f, 68f);

            foreach (var item in items)
            {
                BuildChapterLocationInfoTile(grid, item);
            }
        }

        private void BuildChapterLocationInfoTile(RectTransform parent, ChapterLocationInfoItem item)
        {
            var tile = CreatePanel(parent, "ChapterLocationInfoTile", new Color(0.12f, 0.075f, 0.038f, 0.82f));
            ApplyBattleCardShape(tile, new Color(0.12f, 0.075f, 0.038f, 0.82f));
            var layout = tile.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 7, 7);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddIconImage(tile, ResolveSafeChapterLocationIconKey(item.IconKey), 40f);
            var label = AddCompactText(tile, item.Text, 21, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(label.rectTransform, -1f, 54f, 1f, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 17;
            label.resizeTextMaxSize = 21;
            label.lineSpacing = 1.18f;
            AddTextOutline(label);
        }

        private void BuildChapterLocationButtonRow(RectTransform parent, string label, string iconKey, UnityEngine.Events.UnityAction action)
        {
            BuildChapterLocationButtonRow(parent, "ChapterLocationActionCard", label, iconKey, action);
        }

        private void BuildChapterLocationButtonRow(RectTransform parent, string objectName, string label, string iconKey, UnityEngine.Events.UnityAction action)
        {
            var row = CreatePanel(parent, objectName, new Color(0.16f, 0.095f, 0.043f, 0.92f));
            SetLayout(row, -1f, 76f, 1f, 0f);
            ApplyPixelButtonSkin(row, row.GetComponent<Image>(), ResolvePixelButtonStyle(AccentColor), PixelButtonSurface.Standard);

            var icon = AddIconImage(row, ResolveSafeChapterLocationIconKey(iconKey), 42f);
            if (icon != null)
            {
                icon.rectTransform.anchorMin = new Vector2(0.08f, 0.5f);
                icon.rectTransform.anchorMax = new Vector2(0.08f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                icon.rectTransform.anchoredPosition = Vector2.zero;
            }

            var text = AddCompactText(row, label, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(0.18f, 0.14f);
            text.rectTransform.anchorMax = new Vector2(0.94f, 0.86f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 20;
            text.resizeTextMaxSize = 25;
            AddTextOutline(text);

            AddCardButton(row, action);
        }

        private string ResolveSafeChapterLocationIconKey(string iconKey)
        {
            if (!string.IsNullOrWhiteSpace(iconKey) && icons.ContainsKey(iconKey))
            {
                return iconKey;
            }

            return "bag";
        }

        private struct ChapterLocationInfoItem
        {
            public string IconKey;
            public string Text;

            public ChapterLocationInfoItem(string iconKey, string text)
            {
                IconKey = iconKey;
                Text = text;
            }
        }

        private string FormatChapterEquipmentSlot(int slot)
        {
            switch (slot)
            {
                case 1: return Tr("TXT_UI_CHAPTER_SLOT_WEAPON");
                case 2: return Tr("TXT_UI_CHAPTER_SLOT_TOP");
                case 3: return Tr("TXT_UI_CHAPTER_SLOT_BOTTOM");
                case 4: return Tr("TXT_UI_CHAPTER_SLOT_SHOES");
                case 5: return Tr("TXT_UI_CHAPTER_SLOT_HANDS");
                case 6: return Tr("TXT_UI_CHAPTER_SLOT_ACCESSORY");
                default: return "-";
            }
        }

        private string FormatChapterActionResult(ChapterActionResult result)
        {
            if (result == null || string.IsNullOrWhiteSpace(result.ReasonTextId))
            {
                return Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            var text = Tr(result.ReasonTextId);
            if (!string.IsNullOrWhiteSpace(result.TargetNameTextId))
            {
                text = string.Format(text, runtime.Language.Get(result.TargetNameTextId));
            }

            return text;
        }

        private bool HasChapterTaskMarker(ChapterOverview overview, ChapterMapNodeRecord node)
        {
            return FindChapterTaskAtNode(overview, node) != null;
        }

        private ChapterTaskView FindChapterTaskAtNode(ChapterOverview overview, ChapterMapNodeRecord node)
        {
            if (overview == null || node == null || overview.Tasks == null)
            {
                return null;
            }

            foreach (var task in overview.Tasks)
            {
                if (task?.Record == null)
                {
                    continue;
                }

                if (task.Status != ChapterService.StatusActive && task.Status != ChapterService.StatusAvailable)
                {
                    continue;
                }

                if (IsChapterTaskTargetNode(task.Record, node))
                {
                    return task;
                }
            }

            return null;
        }

        private static bool IsChapterTaskTargetNode(ChapterTaskRecord task, ChapterMapNodeRecord node)
        {
            if (task == null || node == null)
            {
                return false;
            }

            if (task.ObjectiveType == "VisitNode")
            {
                return string.Equals(task.ObjectiveRefId, node.NodeId, StringComparison.Ordinal);
            }

            return string.Equals(task.ObjectiveRefId, node.RefId, StringComparison.Ordinal);
        }

        private void BuildChapterQuestMarker(RectTransform node)
        {
            var marker = CreatePanel(node, "QuestMarker", new Color(0f, 0f, 0f, 0f));
            marker.anchorMin = new Vector2(0.73f, 0.72f);
            marker.anchorMax = new Vector2(0.91f, 1.02f);
            marker.offsetMin = Vector2.zero;
            marker.offsetMax = Vector2.zero;
            marker.GetComponent<Image>().raycastTarget = false;

            var text = AddCompactText(marker, "!", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            AddTextOutline(text);
        }

        private void BuildChapterPartyMarker(RectTransform parent, ChapterOverview overview)
        {
            var node = ResolveChapterPartyNode(overview);
            if (node == null)
            {
                return;
            }

            var marker = CreatePanel(parent, "ChapterPartyMarker", new Color(0.10f, 0.055f, 0.030f, 0.88f));
            marker.anchorMin = ResolveChapterMapAnchor(node);
            marker.anchorMax = marker.anchorMin;
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.anchoredPosition = new Vector2(0f, -56f);
            marker.sizeDelta = new Vector2(92f, 82f);
            marker.GetComponent<Image>().raycastTarget = false;
            BuildSummonerPartyMarkerContent(marker, "ChapterSummoner", ResolveDeployedPartyCount());

            var glow = CreatePanel(marker, "PartyMarkerGlow", new Color(1f, 0.74f, 0.26f, 0.32f));
            glow.anchorMin = new Vector2(0.17f, -0.05f);
            glow.anchorMax = new Vector2(0.83f, 0.08f);
            glow.offsetMin = Vector2.zero;
            glow.offsetMax = Vector2.zero;
            glow.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildSummonerPartyMarkerContent(RectTransform parent, string prefix, int memberCount)
        {
            var portrait = CreatePanel(parent, prefix + "Portrait", AccentColor);
            portrait.anchorMin = new Vector2(0.15f, 0.12f);
            portrait.anchorMax = new Vector2(0.77f, 0.82f);
            portrait.offsetMin = Vector2.zero;
            portrait.offsetMax = Vector2.zero;
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.sprite = CreateCircleBorderSprite(64, 5);
            portraitImage.type = Image.Type.Simple;
            portraitImage.raycastTarget = false;

            var hood = CreatePanel(portrait, prefix + "Hood", new Color(0.20f, 0.10f, 0.055f, 1f));
            hood.anchorMin = new Vector2(0.24f, 0.48f);
            hood.anchorMax = new Vector2(0.76f, 0.82f);
            hood.offsetMin = Vector2.zero;
            hood.offsetMax = Vector2.zero;
            hood.GetComponent<Image>().raycastTarget = false;

            var face = CreatePanel(portrait, prefix + "Face", new Color(0.88f, 0.70f, 0.46f, 1f));
            face.anchorMin = new Vector2(0.30f, 0.24f);
            face.anchorMax = new Vector2(0.70f, 0.60f);
            face.offsetMin = Vector2.zero;
            face.offsetMax = Vector2.zero;
            face.GetComponent<Image>().raycastTarget = false;

            var badge = CreatePanel(parent, prefix + "PartyBadge", new Color(0.045f, 0.028f, 0.016f, 0.94f));
            badge.anchorMin = new Vector2(0.58f, 0.05f);
            badge.anchorMax = new Vector2(0.98f, 0.34f);
            badge.offsetMin = Vector2.zero;
            badge.offsetMax = Vector2.zero;
            AddUiStorageSlotFrame(badge, 0.36f);
            badge.GetComponent<Image>().raycastTarget = false;

            var count = Mathf.Clamp(memberCount, 1, 5);
            for (var index = 0; index < 5; index++)
            {
                var dot = CreatePanel(badge, prefix + "PartyDot" + index, index < count ? AccentColor : new Color(0.26f, 0.18f, 0.10f, 1f));
                dot.anchorMin = new Vector2(0.08f + index * 0.18f, 0.26f);
                dot.anchorMax = new Vector2(0.20f + index * 0.18f, 0.74f);
                dot.offsetMin = Vector2.zero;
                dot.offsetMax = Vector2.zero;
                dot.GetComponent<Image>().raycastTarget = false;
            }
        }

        private int ResolveDeployedPartyCount()
        {
            if (runtime?.State?.Characters == null)
            {
                return 1;
            }

            var count = 0;
            foreach (var character in runtime.State.Characters)
            {
                if (character != null && character.TeamSlot > 0)
                {
                    count++;
                }
            }

            return Mathf.Clamp(count, 1, 5);
        }

        private ChapterMapNodeRecord ResolveChapterPartyNode(ChapterOverview overview)
        {
            if (overview == null)
            {
                return null;
            }

            var active = FindChapterTaskView(overview, ChapterService.StatusActive);
            if (active?.Record != null)
            {
                foreach (var node in overview.Nodes)
                {
                    if (node?.Record != null && IsChapterTaskTargetNode(active.Record, node.Record))
                    {
                        return node.Record;
                    }
                }
            }

            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null && node.CurrentObjective)
                {
                    return node.Record;
                }
            }

            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null && node.Record.NodeId == overview.Chapter.VillageNodeId)
                {
                    return node.Record;
                }
            }

            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null && node.Unlocked)
                {
                    return node.Record;
                }
            }

            return null;
        }

        private void BuildChapterWildScenePreview(RectTransform scene, ChapterWildNodeRecord wildNode)
        {
            if (scene == null || wildNode == null)
            {
                return;
            }

            var enemyTitle = AddCompactText(scene, Tr("TXT_UI_CHAPTER_POSSIBLE_ENEMIES"), 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            enemyTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            enemyTitle.rectTransform.anchorMax = new Vector2(0.35f, 0.22f);
            enemyTitle.rectTransform.offsetMin = Vector2.zero;
            enemyTitle.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(enemyTitle);

            var root = CreateContainer(scene, "WildEnemyIcons");
            root.anchorMin = new Vector2(0.36f, 0.05f);
            root.anchorMax = new Vector2(0.95f, 0.27f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = true;

            if (!runtime.Store.ChapterWildEnemyPoolsByPoolId.TryGetValue(wildNode.EnemyPoolId, out var pool))
            {
                return;
            }

            var count = 0;
            foreach (var enemy in pool)
            {
                if (enemy == null || count >= 3)
                {
                    continue;
                }

                BuildChapterWildEnemyIcon(root, wildNode, enemy);
                count++;
            }
        }

        private void BuildChapterWildEnemyIcon(RectTransform parent, ChapterWildNodeRecord wildNode, ChapterWildEnemyPoolRecord enemy)
        {
            var button = CreatePanel(parent, "WildEnemyIcon", new Color(0.055f, 0.040f, 0.025f, 0.86f));
            SetLayout(button, 86f, 58f, 0f, 0f);
            ApplyBattleCardShape(button, new Color(0.055f, 0.040f, 0.025f, 0.86f));
            AddIconImage(button, "battle", 34f);

            var level = AddCompactText(button, FormatChapterNodeLevelText(wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax), 17, FontStyle.Bold, AccentColor, TextAnchor.LowerCenter);
            level.rectTransform.anchorMin = new Vector2(0f, 0f);
            level.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            level.rectTransform.offsetMin = Vector2.zero;
            level.rectTransform.offsetMax = Vector2.zero;
            level.resizeTextForBestFit = true;
            level.resizeTextMinSize = 14;
            level.resizeTextMaxSize = 17;
            AddTextOutline(level);

            AddCardButton(button, delegate
            {
                ShowChapterMonsterDetailModal(wildNode, enemy);
            });
        }

        private void ShowChapterMonsterDetailModal(ChapterWildNodeRecord wildNode, ChapterWildEnemyPoolRecord enemy)
        {
            if (wildNode == null || enemy == null)
            {
                return;
            }

            var name = enemy.CharacterModelId;
            if (runtime.Store.CharacterModelById.TryGetValue(enemy.CharacterModelId, out var model))
            {
                name = runtime.Language.Get(model.NameTextId);
            }

            OpenModalLayer();
            BuildChapterLocationShell(
                name,
                Tr("TXT_UI_CHAPTER_MONSTER_DETAIL"),
                string.Format(Tr("TXT_UI_CHAPTER_RECOMMENDED_LEVEL"), wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax),
                new Color(0.18f, 0.10f, 0.075f, 0.96f),
                out _,
                out var actions);
            BuildChapterLocationInfoLine(actions, FormatChapterNodeLevelText(wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax), "battle");
            BuildChapterLocationButtonRow(actions, Tr("TXT_UI_CHAPTER_CLOSE"), "settings", HideDetailModal);
        }

        private void BuildChapterWildDropPreview(RectTransform parent, ChapterWildNodeRecord wildNode)
        {
            if (wildNode == null)
            {
                return;
            }

            BuildChapterLocationInfoLine(parent, Tr("TXT_UI_CHAPTER_POSSIBLE_DROPS") + "  " + Tr("TXT_UI_CHAPTER_DROP_RANDOM_GEAR"), "nav_bag");
        }

        private static Color ResolveChapterLocationSceneColor(ChapterMapNodeRecord node)
        {
            if (node != null && node.NodeType == "Village")
            {
                return new Color(0.34f, 0.24f, 0.12f, 0.96f);
            }

            if (node != null && node.NodeType == "Dungeon")
            {
                return new Color(0.20f, 0.14f, 0.22f, 0.96f);
            }

            return new Color(0.15f, 0.24f, 0.12f, 0.96f);
        }

        private string ResolveChapterTaskStatusTextId(string status)
        {
            if (status == ChapterService.StatusActive)
            {
                return "TXT_UI_CHAPTER_TASK_ACTIVE";
            }

            if (status == ChapterService.StatusAvailable)
            {
                return "TXT_UI_CHAPTER_TASK_AVAILABLE";
            }

            if (status == ChapterService.StatusCompleted)
            {
                return "TXT_UI_CHAPTER_TASK_COMPLETED";
            }

            return "TXT_UI_CHAPTER_TASK_LOCKED";
        }

        private static Vector2 ResolveChapterMapAnchor(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            return new Vector2(Mathf.Clamp01(node.MapX / 100f), Mathf.Clamp01(node.MapY / 100f));
        }

        private static Vector2 ResolveChapterWorldOverviewAnchor(ChapterDefinitionRecord chapter)
        {
            if (chapter == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            var index = Mathf.Clamp(chapter.SortOrder - 1, 0, 11);
            var column = index % 4;
            var row = index / 4;
            return new Vector2(0.14f + column * 0.24f, 0.77f - row * 0.27f);
        }

        private static Color ResolveChapterNodeColor(ChapterMapNodeRecord node, bool unlocked)
        {
            if (!unlocked)
            {
                return new Color(0.30f, 0.30f, 0.26f, 0.50f);
            }

            if (node.NodeType == "Village")
            {
                return new Color(0.42f, 0.285f, 0.115f, 0.82f);
            }

            if (node.NodeType == "Dungeon")
            {
                return new Color(0.34f, 0.20f, 0.38f, 0.78f);
            }

            return new Color(0.18f, 0.30f, 0.13f, 0.78f);
        }

        private void BuildChapterCurrentObjectiveMarker(RectTransform node)
        {
            var marker = CreatePanel(node, "CurrentObjectiveMarker", AccentColor);
            marker.anchorMin = new Vector2(0.43f, 0.80f);
            marker.anchorMax = new Vector2(0.57f, 0.94f);
            marker.offsetMin = Vector2.zero;
            marker.offsetMax = Vector2.zero;
            marker.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildAutoTowerWorldMapFrame(RectTransform parent)
        {
            var topTrim = CreatePanel(parent, "WorldMapTopTrim", new Color(0.88f, 0.60f, 0.26f, 0.28f));
            topTrim.anchorMin = new Vector2(0f, 1f);
            topTrim.anchorMax = new Vector2(1f, 1f);
            topTrim.pivot = new Vector2(0.5f, 1f);
            topTrim.anchoredPosition = Vector2.zero;
            topTrim.sizeDelta = new Vector2(0f, 4f);
            topTrim.GetComponent<Image>().raycastTarget = false;

            var innerShade = CreatePanel(parent, "WorldMapInnerStageShadow", new Color(0.035f, 0.022f, 0.014f, 0.16f));
            innerShade.anchorMin = new Vector2(0f, 0.92f);
            innerShade.anchorMax = new Vector2(1f, 1f);
            innerShade.offsetMin = Vector2.zero;
            innerShade.offsetMax = Vector2.zero;
            innerShade.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildAutoTowerWorldMapIdleWash(RectTransform parent)
        {
            var wash = CreatePanel(parent, "WorldMapIdleWash", new Color(0.86f, 0.70f, 0.43f, 0.16f));
            Stretch(wash);
            wash.GetComponent<Image>().raycastTarget = false;

            var calmShade = CreatePanel(parent, "WorldMapIdleCalmShade", new Color(0.08f, 0.055f, 0.030f, 0.08f));
            Stretch(calmShade);
            calmShade.GetComponent<Image>().raycastTarget = false;

            var topShade = CreatePanel(parent, "WorldMapIdleTopShade", new Color(0.06f, 0.04f, 0.025f, 0.10f));
            topShade.anchorMin = new Vector2(0f, 0.72f);
            topShade.anchorMax = new Vector2(1f, 1f);
            topShade.offsetMin = Vector2.zero;
            topShade.offsetMax = Vector2.zero;
            topShade.GetComponent<Image>().raycastTarget = false;

            var bottomShade = CreatePanel(parent, "WorldMapIdleBottomShade", new Color(0.04f, 0.03f, 0.02f, 0.10f));
            bottomShade.anchorMin = new Vector2(0f, 0f);
            bottomShade.anchorMax = new Vector2(1f, 0.24f);
            bottomShade.offsetMin = Vector2.zero;
            bottomShade.offsetMax = Vector2.zero;
            bottomShade.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildWorldMapAdventureDiaryHint(RectTransform parent)
        {
            if (!IsAdventureDiaryUnlocked())
            {
                return;
            }

            var hint = CreatePanel(parent, "WorldMapAdventureDiaryHint", new Color(0.045f, 0.034f, 0.021f, 0.90f));
            hint.anchorMin = new Vector2(0.03f, 0.03f);
            hint.anchorMax = new Vector2(0.97f, 0.16f);
            hint.offsetMin = Vector2.zero;
            hint.offsetMax = Vector2.zero;
            ApplyBattleCardShape(hint, new Color(0.045f, 0.034f, 0.021f, 0.90f));
            var layout = hint.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 8, 8);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var icon = AddIconImage(hint, "tower", 42f);
            SetLayout(icon.rectTransform, 42f, 42f, 0f, 0f);
            var text = AddCompactText(hint, FormatAdventureDiaryCurrentGoal(), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, -1f, 1f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 15;
            text.resizeTextMaxSize = 22;
            AddTextOutline(text);
        }

        private void BuildAutoTowerWorldMapBackground(RectTransform parent)
        {
            var bg = CreatePanel(parent, "WorldMapBackground", new Color(0.12f, 0.26f, 0.14f, 1f));
            Stretch(bg);
            var image = bg.GetComponent<Image>();
            image.raycastTarget = false;

            var sprite = LoadWorldMapModuleBackgroundSprite();
            if (sprite != null)
            {
                ApplyWorldMapBackgroundImage(image, sprite);
                return;
            }

            AddAutoTowerWorldMapFallbackRegions(bg);
        }

        private Sprite LoadWorldMapModuleBackgroundSprite()
        {
            if (HasChapterWorldMap())
            {
                if (chapterWorldMapShowingOverview)
                {
                    return LoadChapterWorldOverviewMapSprite();
                }

                var overview = runtime.GetCurrentChapterOverview();
                var chapterSprite = LoadChapterMapSprite(overview?.Chapter);
                if (chapterSprite != null)
                {
                    return chapterSprite;
                }
            }

            return LoadAutoTowerWorldMapSprite();
        }

        private static void ApplyWorldMapBackgroundImage(Image image, Sprite sprite)
        {
            if (image == null || sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = Color.white;
        }

        private void AddAutoTowerWorldMapFallbackRegions(RectTransform parent)
        {
            AddAutoTowerWorldMapRegion(parent, "RegionWater", new Vector2(0.00f, 0.00f), new Vector2(0.33f, 0.34f), new Color(0.08f, 0.29f, 0.42f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionForest", new Vector2(0.04f, 0.54f), new Vector2(0.38f, 0.98f), new Color(0.08f, 0.32f, 0.16f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionHills", new Vector2(0.68f, 0.48f), new Vector2(1.00f, 1.00f), new Color(0.34f, 0.31f, 0.22f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionDark", new Vector2(0.68f, 0.00f), new Vector2(1.00f, 0.45f), new Color(0.16f, 0.10f, 0.22f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionRoad", new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.52f), new Color(0.45f, 0.34f, 0.17f, 1f));
        }

        private Sprite LoadAutoTowerWorldMapSprite()
        {
            if (autoTowerWorldMapSprite != null)
            {
                return autoTowerWorldMapSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/WorldMap/auto_tower_world_map_formal");
            if (texture == null)
            {
                return null;
            }

            autoTowerWorldMapSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return autoTowerWorldMapSprite;
        }

        private Sprite LoadChapterWorldOverviewMapSprite()
        {
            if (chapterWorldOverviewMapSprite != null)
            {
                return chapterWorldOverviewMapSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/WorldMap/chapter_world_map_story");
            if (texture == null)
            {
                return null;
            }

            chapterWorldOverviewMapSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return chapterWorldOverviewMapSprite;
        }

        private Sprite LoadChapterMapSprite(ChapterDefinitionRecord chapter)
        {
            if (chapter == null)
            {
                return null;
            }

            if (chapter.ChapterId == "chapter_forest_01")
            {
                return LoadChapterForestMapSprite();
            }

            return null;
        }

        private Sprite LoadChapterForestMapSprite()
        {
            if (chapterForestMapSprite != null)
            {
                return chapterForestMapSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/WorldMap/chapter_forest_01_map_story");
            if (texture == null)
            {
                return null;
            }

            chapterForestMapSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return chapterForestMapSprite;
        }

        private float GetAutoTowerWorldMapAspectRatio()
        {
            var sprite = LoadAutoTowerWorldMapSprite();
            if (sprite != null && sprite.rect.height > 0f)
            {
                return sprite.rect.width / sprite.rect.height;
            }

            return 940f / 728f;
        }

        private void AddAutoTowerWorldMapRegion(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var region = CreatePanel(parent, name, color);
            region.anchorMin = min;
            region.anchorMax = max;
            region.offsetMin = Vector2.zero;
            region.offsetMax = Vector2.zero;
            region.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildAutoTowerWorldMapTowerNodes(RectTransform parent)
        {
            if (runtime == null || runtime.Store == null || runtime.State == null)
            {
                return;
            }

            foreach (var tower in runtime.Store.AutoTowerDefinitions)
            {
                if (tower == null)
                {
                    continue;
                }

                BuildWorldMapTowerNode(parent, tower);
            }
        }

        private void BuildAutoTowerWorldMapLockedFog(RectTransform parent)
        {
            if (runtime == null || runtime.Store == null || runtime.State == null)
            {
                return;
            }

            foreach (var tower in runtime.Store.AutoTowerDefinitions)
            {
                if (tower == null || runtime.AutoTowers.IsUnlocked(runtime.State, tower))
                {
                    continue;
                }

                BuildAutoTowerLockedFog(parent, tower);
            }
        }

        private void BuildAutoTowerLockedFog(RectTransform parent, AutoTowerDefinitionRecord tower)
        {
            var anchor = ResolveAutoTowerMapAnchor(tower);
            AddAutoTowerLockedFogLayer(parent, "LockedFogShadow_" + tower.Id, anchor, ResolveAutoTowerFogOffset(tower) + new Vector2(0f, -8f), ResolveAutoTowerFogSize(tower) * 1.08f, new Color(0.10f, 0.12f, 0.12f, 0.42f));
            AddAutoTowerLockedFogLayer(parent, "LockedFog_" + tower.Id, anchor, ResolveAutoTowerFogOffset(tower), ResolveAutoTowerFogSize(tower), new Color(0.62f, 0.67f, 0.64f, 0.66f));
            AddAutoTowerLockedFogLayer(parent, "LockedFogLight_" + tower.Id, anchor, ResolveAutoTowerFogOffset(tower) + new Vector2(-18f, 15f), ResolveAutoTowerFogSize(tower) * 0.72f, new Color(0.82f, 0.86f, 0.82f, 0.28f));
        }

        private void AddAutoTowerLockedFogLayer(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var fog = CreatePanel(parent, name, new Color(1f, 1f, 1f, 1f));
            fog.anchorMin = anchor;
            fog.anchorMax = anchor;
            fog.pivot = new Vector2(0.5f, 0.5f);
            fog.anchoredPosition = position;
            fog.sizeDelta = size;

            var image = fog.GetComponent<Image>();
            image.sprite = LoadAutoTowerWorldMapFogSprite();
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = color;
            image.raycastTarget = false;
        }

        private void BuildWorldMapTowerNode(RectTransform parent, AutoTowerDefinitionRecord tower)
        {
            var unlocked = runtime.AutoTowers.IsUnlocked(runtime.State, tower);
            var current = runtime.State.CurrentAutoTowerId == tower.Id;

            var node = CreatePanel(parent, "AutoTowerNode_" + tower.Id, new Color(0f, 0f, 0f, 0.01f));
            node.anchorMin = ResolveAutoTowerMapAnchor(tower);
            node.anchorMax = node.anchorMin;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(current ? 170f : 140f, current ? 150f : 122f);
            node.anchoredPosition = Vector2.zero;
            AddCardButton(node, delegate
            {
                if (unlocked)
                {
                    if (runtime.SwitchAutoTower(tower.Id, out var reason))
                    {
                        AddLog(runtime.Language.Get(tower.NameTextId) + " " + Tr("TXT_UI_AUTO_TOWER_CURRENT"), false);
                        SaveGameSilently();
                    }
                    else
                    {
                        AddLog(reason, true);
                    }

                    RefreshAll();
                    return;
                }

                AddLog(FormatAutoTowerLockReason(tower), true);
            });

            if (current)
            {
                BuildAutoTowerCurrentMarker(node);
            }
        }

        private Sprite LoadAutoTowerWorldMapFogSprite()
        {
            if (autoTowerWorldMapFogSprite != null)
            {
                return autoTowerWorldMapFogSprite;
            }

            const int width = 56;
            const int height = 34;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                }
            }

            FillPixelFogOval(texture, 1, 9, 24, 14, new Color(1f, 1f, 1f, 0.68f));
            FillPixelFogOval(texture, 12, 5, 28, 20, new Color(1f, 1f, 1f, 0.82f));
            FillPixelFogOval(texture, 29, 8, 24, 15, new Color(1f, 1f, 1f, 0.72f));
            FillPixelFogOval(texture, 6, 17, 42, 10, new Color(1f, 1f, 1f, 0.54f));
            FillPixelFogOval(texture, 8, 4, 36, 8, new Color(1f, 1f, 1f, 0.42f));
            DitherPixelFog(texture);
            texture.Apply(false, true);

            autoTowerWorldMapFogSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            return autoTowerWorldMapFogSprite;
        }

        private static void FillPixelFogOval(Texture2D texture, int left, int bottom, int width, int height, Color color)
        {
            var radiusX = width * 0.5f;
            var radiusY = height * 0.5f;
            var centerX = left + radiusX;
            var centerY = bottom + radiusY;

            for (var y = bottom; y < bottom + height; y++)
            {
                for (var x = left; x < left + width; x++)
                {
                    var dx = (x + 0.5f - centerX) / radiusX;
                    var dy = (y + 0.5f - centerY) / radiusY;
                    if (dx * dx + dy * dy <= 1f)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void DitherPixelFog(Texture2D texture)
        {
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    var color = texture.GetPixel(x, y);
                    if (color.a <= 0f)
                    {
                        continue;
                    }

                    var pattern = (x * 7 + y * 11) % 9;
                    color.a *= pattern < 2 ? 0.72f : 1f;
                    texture.SetPixel(x, y, color);
                }
            }
        }

        private static Vector2 ResolveAutoTowerFogOffset(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return Vector2.zero;
            }

            if (tower.Id == "tower_fire_dragon")
            {
                return new Vector2(0f, 18f);
            }

            if (tower.Id == "tower_wind_punisher")
            {
                return new Vector2(0f, 6f);
            }

            if (tower.Id == "tower_light_fortress")
            {
                return new Vector2(8f, 0f);
            }

            if (tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(8f, -4f);
            }

            return Vector2.zero;
        }

        private static Vector2 ResolveAutoTowerFogSize(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return new Vector2(270f, 170f);
            }

            if (tower.Id == "tower_fire_dragon" || tower.Id == "tower_wind_punisher")
            {
                return new Vector2(310f, 188f);
            }

            if (tower.Id == "tower_dark" || tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(300f, 176f);
            }

            return new Vector2(270f, 164f);
        }

        private static Vector2 ResolveAutoTowerMapAnchor(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            if (tower.Id == "tower_origin")
            {
                return new Vector2(0.50f, 0.49f);
            }

            if (tower.Id == "tower_water")
            {
                return new Vector2(0.12f, 0.46f);
            }

            if (tower.Id == "tower_fire")
            {
                return new Vector2(0.39f, 0.76f);
            }

            if (tower.Id == "tower_wind")
            {
                return new Vector2(0.18f, 0.76f);
            }

            if (tower.Id == "tower_light")
            {
                return new Vector2(0.64f, 0.75f);
            }

            if (tower.Id == "tower_dark")
            {
                return new Vector2(0.66f, 0.25f);
            }

            if (tower.Id == "tower_water_giant")
            {
                return new Vector2(0.28f, 0.22f);
            }

            if (tower.Id == "tower_fire_dragon")
            {
                return new Vector2(0.41f, 0.79f);
            }

            if (tower.Id == "tower_wind_punisher")
            {
                return new Vector2(0.87f, 0.73f);
            }

            if (tower.Id == "tower_light_fortress")
            {
                return new Vector2(0.72f, 0.43f);
            }

            if (tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(0.88f, 0.28f);
            }

            return new Vector2(Mathf.Clamp01(tower.MapNodeX / 100f), Mathf.Clamp01(tower.MapNodeY / 100f));
        }

        private void BuildAutoTowerCurrentMarker(RectTransform node)
        {
            AddLandmarkBlock(node, "CurrentFlagPole", new Vector2(0.50f, 0.58f), new Vector2(0.53f, 0.96f), new Color(0.08f, 0.055f, 0.025f, 1f));
            AddLandmarkBlock(node, "CurrentFlag", new Vector2(0.53f, 0.78f), new Vector2(0.80f, 0.94f), AccentColor);
            AddLandmarkBlock(node, "CurrentFlagTip", new Vector2(0.76f, 0.78f), new Vector2(0.86f, 0.86f), Color.Lerp(AccentColor, Color.black, 0.16f));
        }

        private RectTransform AddLandmarkBlock(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var block = CreatePanel(parent, name, color);
            block.anchorMin = min;
            block.anchorMax = max;
            block.offsetMin = Vector2.zero;
            block.offsetMax = Vector2.zero;
            var image = block.GetComponent<Image>();
            if (image != null)
            {
                image.raycastTarget = false;
            }

            return block;
        }

        private string FormatAutoTowerLockReason(AutoTowerDefinitionRecord tower)
        {
            if (tower == null || tower.UnlockType != "TowerStage")
            {
                return Tr("TXT_UI_AUTO_TOWER_LOCKED");
            }

            var sourceName = tower.UnlockTowerId;
            if (runtime.Store.AutoTowerDefinitionById.TryGetValue(tower.UnlockTowerId, out var source))
            {
                sourceName = runtime.Language.Get(source.NameTextId);
            }

            return string.Format(Tr("TXT_UI_AUTO_TOWER_LOCK_REASON"), sourceName, tower.UnlockStage);
        }
    }
}
