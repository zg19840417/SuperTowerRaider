using System;
using System.Collections.Generic;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Chapters
{
    public sealed class ChapterService
    {
        public const string FoodItemId = "item_food";
        public const string StatusLocked = "Locked";
        public const string StatusAvailable = "Available";
        public const string StatusActive = "Active";
        public const string StatusCompleted = "Completed";

        private readonly GameDataStore store;

        public ChapterService(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public ChapterOverview GetOverview(PlayerRuntimeState state, long nowUnixSeconds)
        {
            EnsureChapterState(state, nowUnixSeconds);
            var chapter = GetCurrentChapter(state);
            var overview = new ChapterOverview
            {
                Chapter = chapter,
                Food = GetFood(state),
                FoodMax = GetFoodMax(),
            };

            if (chapter == null)
            {
                return overview;
            }

            if (store.ChapterTasksByChapterId.TryGetValue(chapter.ChapterId, out var tasks))
            {
                foreach (var task in tasks)
                {
                    overview.Tasks.Add(new ChapterTaskView
                    {
                        Record = task,
                        Status = GetTaskStatus(state, task),
                        CurrentCount = FindTaskProgress(state, task.TaskId)?.CurrentCount ?? 0,
                    });
                }
            }

            if (store.ChapterMapNodesByChapterId.TryGetValue(chapter.ChapterId, out var nodes))
            {
                foreach (var node in nodes)
                {
                    overview.Nodes.Add(new ChapterNodeView
                    {
                        Record = node,
                        Unlocked = IsNodeUnlocked(state, node),
                        CurrentObjective = IsCurrentObjective(state, node),
                    });
                }
            }

            return overview;
        }

        public void EnsureChapterState(PlayerRuntimeState state, long nowUnixSeconds)
        {
            if (state == null)
            {
                return;
            }

            state.ChapterTaskProgress = state.ChapterTaskProgress ?? new List<ChapterTaskProgressState>();
            state.ChapterWildNodeProgress = state.ChapterWildNodeProgress ?? new List<ChapterWildNodeProgressState>();
            state.ChapterDungeonProgress = state.ChapterDungeonProgress ?? new List<ChapterDungeonProgressState>();
            state.StackableItems = state.StackableItems ?? new List<StackableItemState>();

            if (string.IsNullOrWhiteSpace(state.CurrentChapterId) || !store.ChapterDefinitionById.ContainsKey(state.CurrentChapterId))
            {
                state.CurrentChapterId = store.ChapterDefinitions.Length > 0 ? store.ChapterDefinitions[0].ChapterId : string.Empty;
            }

            RecoverFood(state, nowUnixSeconds);
            EnsureTaskProgress(state);
        }

        public ChapterDefinitionRecord GetCurrentChapter(PlayerRuntimeState state)
        {
            if (state == null || string.IsNullOrWhiteSpace(state.CurrentChapterId))
            {
                return null;
            }

            store.ChapterDefinitionById.TryGetValue(state.CurrentChapterId, out var chapter);
            return chapter;
        }

        public bool IsChapterUnlocked(PlayerRuntimeState state, ChapterDefinitionRecord chapter)
        {
            if (state == null || chapter == null || !chapter.Enabled)
            {
                return false;
            }

            var current = GetCurrentChapter(state);
            if (current != null && current.SortOrder >= chapter.SortOrder)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(chapter.UnlockType) || chapter.UnlockType == "Default")
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(chapter.UnlockTaskId))
            {
                return IsTaskCompleted(state, chapter.UnlockTaskId);
            }

            if (!string.IsNullOrWhiteSpace(chapter.UnlockChapterId) && store.ChapterDefinitionById.TryGetValue(chapter.UnlockChapterId, out var requiredChapter))
            {
                return IsChapterCompleted(state, requiredChapter);
            }

            return false;
        }

        public ChapterActionResult SwitchChapter(PlayerRuntimeState state, string chapterId, long nowUnixSeconds)
        {
            EnsureChapterState(state, nowUnixSeconds);
            if (string.IsNullOrWhiteSpace(chapterId) || !store.ChapterDefinitionById.TryGetValue(chapterId, out var chapter))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            if (!IsChapterUnlocked(state, chapter))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_LOCKED");
            }

            state.CurrentChapterId = chapter.ChapterId;
            EnsureChapterState(state, nowUnixSeconds);
            return ChapterActionResult.Ok("TXT_UI_CHAPTER_SWITCHED", chapter.NameTextId);
        }

        public ChapterActionResult VisitNode(PlayerRuntimeState state, string nodeId, long nowUnixSeconds)
        {
            EnsureChapterState(state, nowUnixSeconds);
            if (!store.ChapterMapNodeById.TryGetValue(nodeId, out var node) || !IsNodeUnlocked(state, node))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_LOCKED");
            }

            TryAdvanceTask(state, "VisitNode", node.NodeId);
            return ChapterActionResult.Ok("TXT_UI_CHAPTER_ACTION_VISITED", node.NameTextId);
        }

        public ChapterActionResult AcceptTask(PlayerRuntimeState state, string taskId, long nowUnixSeconds)
        {
            EnsureChapterState(state, nowUnixSeconds);
            if (!store.ChapterTaskById.TryGetValue(taskId, out var task))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            var progress = FindTaskProgress(state, task.TaskId);
            if (progress == null || progress.Status != StatusAvailable)
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_TASK_ACCEPT_UNAVAILABLE");
            }

            progress.Status = StatusActive;
            return ChapterActionResult.Ok("TXT_UI_CHAPTER_TASK_ACCEPTED", task.TitleTextId);
        }

        public ChapterActionResult CompleteWildNode(PlayerRuntimeState state, string wildNodeId, long nowUnixSeconds)
        {
            EnsureChapterState(state, nowUnixSeconds);
            if (!store.ChapterWildNodeById.TryGetValue(wildNodeId, out var wildNode))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            var node = FindNodeByRef(wildNodeId);
            if (node == null || !IsNodeUnlocked(state, node))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_LOCKED");
            }

            var progress = FindWildProgress(state, wildNodeId);
            if (progress == null)
            {
                progress = new ChapterWildNodeProgressState { WildNodeId = wildNodeId };
                state.ChapterWildNodeProgress.Add(progress);
            }

            progress.ClearedBossCount++;
            TryAdvanceTask(state, "ClearWildBoss", wildNodeId);
            return ChapterActionResult.Ok("TXT_UI_CHAPTER_ACTION_WILD_DONE", wildNode.NameTextId);
        }

        public ChapterActionResult CompleteDungeon(PlayerRuntimeState state, string dungeonId, long nowUnixSeconds)
        {
            EnsureChapterState(state, nowUnixSeconds);
            if (!store.ChapterDungeonById.TryGetValue(dungeonId, out var dungeon))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            var node = FindNodeByRef(dungeonId);
            if (node == null || !IsNodeUnlocked(state, node))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_LOCKED");
            }

            var progress = FindDungeonProgress(state, dungeonId);
            var cost = progress == null || !progress.FirstCleared ? dungeon.FirstClearFoodCost : dungeon.FoodCost;
            if (!SpendFood(state, cost, nowUnixSeconds))
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_NO_FOOD");
            }

            if (progress == null)
            {
                progress = new ChapterDungeonProgressState { DungeonId = dungeonId };
                state.ChapterDungeonProgress.Add(progress);
            }

            progress.FirstCleared = true;
            progress.SweepUnlocked = dungeon.SweepEnabled;
            progress.ClearCount++;
            TryAdvanceTask(state, "ClearDungeon", dungeonId);
            return ChapterActionResult.Ok("TXT_UI_CHAPTER_ACTION_DUNGEON_DONE", dungeon.NameTextId);
        }

        public int GetFood(PlayerRuntimeState state)
        {
            return Math.Max(0, FindStackableItem(state, FoodItemId)?.Count ?? 0);
        }

        public int GetFoodMax()
        {
            return store.TryGetConfigInt("FoodMax", out var value) ? Math.Max(1, value) : 120;
        }

        private bool SpendFood(PlayerRuntimeState state, int amount, long nowUnixSeconds)
        {
            if (amount <= 0)
            {
                return true;
            }

            RecoverFood(state, nowUnixSeconds);
            var item = FindStackableItem(state, FoodItemId);
            if (item == null || item.Count < amount)
            {
                return false;
            }

            item.Count -= amount;
            state.FoodUpdatedUnixSeconds = nowUnixSeconds;
            return true;
        }

        private void RecoverFood(PlayerRuntimeState state, long nowUnixSeconds)
        {
            var max = GetFoodMax();
            var item = FindStackableItem(state, FoodItemId);
            if (item == null)
            {
                item = new StackableItemState { ItemId = FoodItemId, Count = max };
                state.StackableItems.Add(item);
            }

            item.Count = Math.Max(0, Math.Min(max, item.Count));
            if (state.FoodUpdatedUnixSeconds <= 0 || item.Count >= max)
            {
                state.FoodUpdatedUnixSeconds = nowUnixSeconds;
                return;
            }

            var minutes = store.TryGetConfigInt("FoodRecoverMinutes", out var value) ? Math.Max(1, value) : 6;
            var secondsPerFood = minutes * 60;
            var elapsed = Math.Max(0, nowUnixSeconds - state.FoodUpdatedUnixSeconds);
            var recovered = (int)(elapsed / secondsPerFood);
            if (recovered <= 0)
            {
                return;
            }

            item.Count = Math.Min(max, item.Count + recovered);
            state.FoodUpdatedUnixSeconds += (long)recovered * secondsPerFood;
            if (item.Count >= max)
            {
                state.FoodUpdatedUnixSeconds = nowUnixSeconds;
            }
        }

        private void EnsureTaskProgress(PlayerRuntimeState state)
        {
            var chapter = GetCurrentChapter(state);
            if (chapter == null || !store.ChapterTasksByChapterId.TryGetValue(chapter.ChapterId, out var tasks))
            {
                return;
            }

            foreach (var task in tasks)
            {
                if (FindTaskProgress(state, task.TaskId) != null)
                {
                    continue;
                }

                var status = task.AcceptMode == "Auto" && RequirementsCompleted(state, task)
                    ? StatusActive
                    : StatusLocked;
                state.ChapterTaskProgress.Add(new ChapterTaskProgressState { TaskId = task.TaskId, Status = status, CurrentCount = 0 });
            }

            ActivateUnlockedTasks(state, tasks);
        }

        private void ActivateUnlockedTasks(PlayerRuntimeState state, List<ChapterTaskRecord> tasks)
        {
            foreach (var task in tasks)
            {
                var progress = FindTaskProgress(state, task.TaskId);
                if (progress == null || progress.Status == StatusCompleted || progress.Status == StatusActive)
                {
                    continue;
                }

                if (RequirementsCompleted(state, task))
                {
                    progress.Status = task.AcceptMode == "Manual" ? StatusAvailable : StatusActive;
                }
            }
        }

        private bool TryAdvanceTask(PlayerRuntimeState state, string objectiveType, string objectiveRefId)
        {
            var chapter = GetCurrentChapter(state);
            if (chapter == null || !store.ChapterTasksByChapterId.TryGetValue(chapter.ChapterId, out var tasks))
            {
                return false;
            }

            var advanced = false;
            foreach (var task in tasks)
            {
                if (task.ObjectiveType != objectiveType || task.ObjectiveRefId != objectiveRefId)
                {
                    continue;
                }

                var progress = FindTaskProgress(state, task.TaskId);
                if (progress == null || progress.Status != StatusActive)
                {
                    continue;
                }

                progress.CurrentCount++;
                if (progress.CurrentCount >= Math.Max(1, task.TargetCount))
                {
                    progress.Status = StatusCompleted;
                    advanced = true;
                }
            }

            if (advanced)
            {
                ActivateUnlockedTasks(state, tasks);
            }

            return advanced;
        }

        private bool IsNodeUnlocked(PlayerRuntimeState state, ChapterMapNodeRecord node)
        {
            return node != null && (string.IsNullOrWhiteSpace(node.UnlockTaskId) || IsTaskCompleted(state, node.UnlockTaskId));
        }

        private bool IsCurrentObjective(PlayerRuntimeState state, ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                return false;
            }

            foreach (var progress in state.ChapterTaskProgress)
            {
                if (progress == null || progress.Status != StatusActive || !store.ChapterTaskById.TryGetValue(progress.TaskId, out var task))
                {
                    continue;
                }

                if (task.ObjectiveType == "VisitNode" && task.ObjectiveRefId == node.NodeId)
                {
                    return true;
                }

                if ((task.ObjectiveType == "ClearWildBoss" || task.ObjectiveType == "ClearDungeon") && task.ObjectiveRefId == node.RefId)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsTaskCompleted(PlayerRuntimeState state, string taskId)
        {
            return FindTaskProgress(state, taskId)?.Status == StatusCompleted;
        }

        private bool IsChapterCompleted(PlayerRuntimeState state, ChapterDefinitionRecord chapter)
        {
            if (chapter == null)
            {
                return false;
            }

            if (!store.ChapterTasksByChapterId.TryGetValue(chapter.ChapterId, out var tasks) || tasks.Count == 0)
            {
                var current = GetCurrentChapter(state);
                return current != null && current.SortOrder >= chapter.SortOrder;
            }

            foreach (var task in tasks)
            {
                if (task == null)
                {
                    continue;
                }

                if (!IsTaskCompleted(state, task.TaskId))
                {
                    return false;
                }
            }

            return true;
        }

        private string GetTaskStatus(PlayerRuntimeState state, ChapterTaskRecord task)
        {
            var progress = FindTaskProgress(state, task.TaskId);
            return progress == null ? StatusLocked : progress.Status;
        }

        private bool RequirementsCompleted(PlayerRuntimeState state, ChapterTaskRecord task)
        {
            foreach (var requiredTaskId in store.SplitIds(task.RequiredTaskIds))
            {
                if (!IsTaskCompleted(state, requiredTaskId))
                {
                    return false;
                }
            }

            return true;
        }

        private ChapterMapNodeRecord FindNodeByRef(string refId)
        {
            if (string.IsNullOrWhiteSpace(refId))
            {
                return null;
            }

            foreach (var node in store.ChapterMapNodes)
            {
                if (node != null && node.RefId == refId)
                {
                    return node;
                }
            }

            return null;
        }

        private static ChapterTaskProgressState FindTaskProgress(PlayerRuntimeState state, string taskId)
        {
            foreach (var progress in state.ChapterTaskProgress)
            {
                if (progress != null && progress.TaskId == taskId)
                {
                    return progress;
                }
            }

            return null;
        }

        private static ChapterWildNodeProgressState FindWildProgress(PlayerRuntimeState state, string wildNodeId)
        {
            foreach (var progress in state.ChapterWildNodeProgress)
            {
                if (progress != null && progress.WildNodeId == wildNodeId)
                {
                    return progress;
                }
            }

            return null;
        }

        private static ChapterDungeonProgressState FindDungeonProgress(PlayerRuntimeState state, string dungeonId)
        {
            foreach (var progress in state.ChapterDungeonProgress)
            {
                if (progress != null && progress.DungeonId == dungeonId)
                {
                    return progress;
                }
            }

            return null;
        }

        private static StackableItemState FindStackableItem(PlayerRuntimeState state, string itemId)
        {
            if (state?.StackableItems == null)
            {
                return null;
            }

            foreach (var item in state.StackableItems)
            {
                if (item != null && item.ItemId == itemId)
                {
                    return item;
                }
            }

            return null;
        }
    }

    public sealed class ChapterOverview
    {
        public ChapterDefinitionRecord Chapter;
        public int Food;
        public int FoodMax;
        public List<ChapterTaskView> Tasks = new List<ChapterTaskView>();
        public List<ChapterNodeView> Nodes = new List<ChapterNodeView>();
    }

    public sealed class ChapterTaskView
    {
        public ChapterTaskRecord Record;
        public string Status;
        public int CurrentCount;
    }

    public sealed class ChapterNodeView
    {
        public ChapterMapNodeRecord Record;
        public bool Unlocked;
        public bool CurrentObjective;
    }

    public sealed class ChapterActionResult
    {
        public bool Success;
        public string ReasonTextId;
        public string TargetNameTextId;

        public static ChapterActionResult Ok(string reasonTextId, string targetNameTextId)
        {
            return new ChapterActionResult { Success = true, ReasonTextId = reasonTextId, TargetNameTextId = targetNameTextId };
        }

        public static ChapterActionResult Fail(string reasonTextId)
        {
            return new ChapterActionResult { Success = false, ReasonTextId = reasonTextId };
        }
    }
}
