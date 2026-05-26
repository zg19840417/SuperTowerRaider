using System;
using System.Collections;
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
        private Sprite autoTowerWorldMapFogSprite;
        private string chapterTaskModalStatus;
        private Coroutine chapterWildBattleCoroutine;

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

            BuildChapterWorldMapHeader(parent, overview);
            BuildChapterWorldMapTaskButton(parent);
            BuildChapterWorldMapTaskPanel(parent, overview);
            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null)
                {
                    BuildChapterWorldMapNode(parent, node);
                }
            }
        }

        private void BuildChapterWorldMapHeader(RectTransform parent, ChapterOverview overview)
        {
            var header = CreatePanel(parent, "ChapterWorldMapHeader", new Color(0.12f, 0.075f, 0.038f, 0.78f));
            header.anchorMin = new Vector2(0.03f, 0.88f);
            header.anchorMax = new Vector2(0.35f, 0.97f);
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;
            ApplyBattleCardShape(header, new Color(0.12f, 0.075f, 0.038f, 0.78f));

            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 5, 5);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = true;

            var title = AddCompactText(header, runtime.Language.Get(overview.Chapter.NameTextId), 29, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, -1f, 1f, 1f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);
        }

        private void BuildChapterWorldMapTaskButton(RectTransform parent)
        {
            var button = CreateCompactTextButton(parent, Tr("TXT_UI_CHAPTER_TASKS"), 128f, 58f, AccentColor, ShowChapterTaskModal);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.97f, 0.79f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void BuildChapterWorldMapTaskPanel(RectTransform parent, ChapterOverview overview)
        {
            var panel = CreatePanel(parent, "ChapterWorldMapTaskPanel", new Color(0.13f, 0.080f, 0.040f, 0.80f));
            panel.anchorMin = new Vector2(0.50f, 0.05f);
            panel.anchorMax = new Vector2(0.96f, 0.23f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            ApplyBattleCardShape(panel, new Color(0.13f, 0.080f, 0.040f, 0.80f));

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            var active = FindChapterTaskView(overview, ChapterService.StatusActive);
            if (active == null || active.Record == null)
            {
                return;
            }

            var title = AddCompactText(panel, runtime.Language.Get(active.Record.TitleTextId), 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 36f, 1f, 0f);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);

            var progressRow = CreateContainer(panel, "ChapterTaskProgressRow");
            SetLayout(progressRow, -1f, 48f, 1f, 0f);
            var rowLayout = progressRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(0, 0, 0, 0);
            rowLayout.spacing = 12f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;

            var desc = AddCompactText(progressRow, runtime.Language.Get(active.Record.DescTextId), 24, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            SetLayout(desc.rectTransform, -1f, -1f, 1f, 1f);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(desc);

            var progress = AddCompactText(progressRow, FormatChapterTaskProgress(active), 24, FontStyle.Bold, AccentColor, TextAnchor.UpperRight);
            SetLayout(progress.rectTransform, 82f, -1f, 0f, 1f);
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

        private void BuildChapterWorldMapNode(RectTransform parent, ChapterNodeView view)
        {
            var node = view.Record;
            var root = CreatePanel(parent, "ChapterNode_" + node.NodeId, new Color(0f, 0f, 0f, 0.01f));
            root.anchorMin = ResolveChapterMapAnchor(node);
            root.anchorMax = root.anchorMin;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = view.CurrentObjective ? new Vector2(212f, 122f) : new Vector2(188f, 108f);
            root.anchoredPosition = Vector2.zero;

            var nodeColor = ResolveChapterNodeColor(node, view.Unlocked);
            var body = CreatePanel(root, "Body", nodeColor);
            body.anchorMin = new Vector2(0.07f, 0.18f);
            body.anchorMax = new Vector2(0.93f, 0.82f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            ApplyBattleCardShape(body, nodeColor);
            body.GetComponent<Image>().raycastTarget = false;

            var label = AddCompactText(root, view.Unlocked ? runtime.Language.Get(node.NameTextId) : Tr("TXT_UI_CHAPTER_NODE_LOCKED"), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = new Vector2(0.10f, 0.48f);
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
                level.rectTransform.anchorMin = new Vector2(0.10f, 0.24f);
                level.rectTransform.anchorMax = new Vector2(0.90f, 0.42f);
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

            if (!view.Unlocked)
            {
                AddAutoTowerLockedFogLayer(root, "ChapterNodeFog", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 82f), new Color(0.72f, 0.77f, 0.74f, 0.48f));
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
                var result = runtime.VisitChapterNode(node.NodeId);
                if (result.Success)
                {
                    SaveGameSilently();
                }

                ShowChapterTaskModal();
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

            var panel = CreatePanel(modalLayer, "ChapterTaskPanel", PanelColor);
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
            var section = CreatePanel(parent, "ChapterTaskSection_" + status, new Color(0.07f, 0.05f, 0.03f, 0.88f));
            SetLayout(section, -1f, 0f, 1f, 1f);
            ApplyBattleCardShape(section, new Color(0.07f, 0.05f, 0.03f, 0.88f));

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
            if (modalLayer == null || !runtime.Store.ChapterWildNodeById.TryGetValue(node.RefId, out var wildNode))
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            OpenModalLayer();
            BuildChapterLocationModal(
                runtime.Language.Get(wildNode.NameTextId),
                Tr("TXT_UI_CHAPTER_WILD_DETAIL"),
                runtime.Language.Get(wildNode.DescTextId),
                new[]
                {
                    string.Format(Tr("TXT_UI_CHAPTER_RECOMMENDED_LEVEL"), wildNode.RecommendedLevelMin, wildNode.RecommendedLevelMax),
                    string.Format(Tr("TXT_UI_CHAPTER_TARGET_SLOT"), FormatChapterEquipmentSlot(wildNode.TargetEquipmentSlot)),
                },
                Tr("TXT_UI_CHAPTER_START_WILD"),
                delegate
                {
                    HideDetailModal();
                    StartChapterWildBattle(wildNode);
                });
        }

        private void StartChapterWildBattle(ChapterWildNodeRecord wildNode)
        {
            if (wildNode == null || chapterWildBattleCoroutine != null || battlePlaying || activeBattle != null)
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            chapterWildBattleCoroutine = StartCoroutine(ChapterWildBattleDriver(wildNode));
        }

        private IEnumerator ChapterWildBattleDriver(ChapterWildNodeRecord wildNode)
        {
            TowerRunResult run;
            try
            {
                run = runtime.CreateChapterWildBattle(wildNode.WildNodeId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Chapter wild battle failed: " + ex.Message);
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                chapterWildBattleCoroutine = null;
                yield break;
            }

            activePanel = MainPanel.Tower;
            autoMonsterRunning = false;
            pendingMonsterTravel = false;
            activeBattle = run;
            towerBottomDefaultContent = EnableMainWorldMap
                ? TowerBottomDefaultContent.WorldMap
                : TowerBottomDefaultContent.Empty;
            ClearBattleCharacterDetailForBattleTransition();
            ClearPersistentCorpseLootDrops();
            CaptureBattleHpSnapshot(run.Battle);
            ResetBattleRuntimeStats(run.Battle);
            bossBattleActive = false;
            battlePlaying = true;
            battlePreparing = true;
            battleInterrupted = false;
            battleTimeLimitReached = false;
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
            if (lastBattlePlayerWon)
            {
                var result = runtime.SettleChapterWildBattle(wildNode.WildNodeId, run.Battle);
                AddLog(FormatChapterActionResult(result), !result.Success);
                SaveGameSilently();
                RefreshStatus();
                yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), null, 1.8f);
            }
            else
            {
                var defeatNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_LOSE"), null, 1.8f));
                yield return AnimateBattleDefeatFade();
                yield return defeatNotice;
            }

            activeBattle = null;
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            bossBattleActive = false;
            battlePlaying = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            displayRound = 0;
            chapterWildBattleCoroutine = null;
            RefreshAutoTowerUi();
        }

        private void ShowChapterDungeonModal(ChapterMapNodeRecord node)
        {
            if (modalLayer == null || !runtime.Store.ChapterDungeonById.TryGetValue(node.RefId, out var dungeon))
            {
                AddLog(Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE"), false);
                return;
            }

            OpenModalLayer();
            BuildChapterLocationModal(
                runtime.Language.Get(dungeon.NameTextId),
                Tr("TXT_UI_CHAPTER_DUNGEON_DETAIL"),
                runtime.Language.Get(dungeon.DescTextId),
                new[]
                {
                    string.Format(Tr("TXT_UI_CHAPTER_RECOMMENDED_LEVEL"), dungeon.RecommendedLevelMin, dungeon.RecommendedLevelMax),
                    string.Format(Tr("TXT_UI_CHAPTER_FOOD_COST"), dungeon.FoodCost),
                },
                Tr("TXT_UI_CHAPTER_START_DUNGEON"),
                delegate
                {
                    var result = runtime.CompleteChapterDungeon(dungeon.DungeonId);
                    AddLog(FormatChapterActionResult(result), !result.Success);
                    if (result.Success)
                    {
                        SaveGameSilently();
                    }

                    HideDetailModal();
                    RefreshAll();
                });
        }

        private void BuildChapterLocationModal(string title, string subtitle, string desc, string[] lines, string actionLabel, UnityEngine.Events.UnityAction action)
        {
            var mask = CreatePanel(modalLayer, "ChapterLocationMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "ChapterLocationPanel", PanelColor);
            panel.anchorMin = new Vector2(0.07f, 0.19f);
            panel.anchorMax = new Vector2(0.93f, 0.81f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 20, 20);
            layout.spacing = 10f;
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

            var subtitleText = AddCompactText(panel, subtitle, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(subtitleText.rectTransform, -1f, 38f, 1f, 0f);
            AddTextOutline(subtitleText);

            var body = AddCompactText(panel, desc, 24, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            SetLayout(body.rectTransform, -1f, 88f, 1f, 0f);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;

            foreach (var line in lines)
            {
                var info = AddCompactText(panel, line, 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
                SetLayout(info.rectTransform, -1f, 34f, 1f, 0f);
            }

            var actions = CreateContainer(panel, "ChapterLocationActions");
            SetLayout(actions, -1f, 70f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            CreateCompactTextButton(actions, Tr("TXT_UI_CHAPTER_CLOSE"), -1f, 66f, CardColor, HideDetailModal);
            CreateCompactTextButton(actions, actionLabel, -1f, 66f, AccentColor, action);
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

        private static Color ResolveChapterNodeColor(ChapterMapNodeRecord node, bool unlocked)
        {
            if (!unlocked)
            {
                return new Color(0.24f, 0.24f, 0.21f, 0.66f);
            }

            if (node.NodeType == "Village")
            {
                return new Color(0.40f, 0.275f, 0.115f, 0.88f);
            }

            if (node.NodeType == "Dungeon")
            {
                return new Color(0.30f, 0.17f, 0.34f, 0.86f);
            }

            return new Color(0.20f, 0.34f, 0.14f, 0.86f);
        }

        private void BuildChapterCurrentObjectiveMarker(RectTransform node)
        {
            var marker = CreatePanel(node, "CurrentObjectiveMarker", AccentColor);
            marker.anchorMin = new Vector2(0.42f, 0.82f);
            marker.anchorMax = new Vector2(0.58f, 0.98f);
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

            var sprite = LoadAutoTowerWorldMapSprite();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = Color.white;
                return;
            }

            AddAutoTowerWorldMapFallbackRegions(bg);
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

            var texture = Resources.Load<Texture2D>("UI/WorldMap/auto_tower_world_map");
            if (texture == null)
            {
                return null;
            }

            autoTowerWorldMapSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return autoTowerWorldMapSprite;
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
