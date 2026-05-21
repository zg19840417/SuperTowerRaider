using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Dungeons;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildDungeonPanel(RectTransform parent)
        {
            AddSectionHeader(parent, Tr("TXT_UI_ADVENTURE"), "nav_explore");
            if (selectedAdventureView == AdventureView.TowerChapterList || selectedAdventureView == AdventureView.TowerPrepare)
            {
                selectedAdventureView = AdventureView.Map;
            }

            if (selectedAdventureView == AdventureView.DungeonPrepare)
            {
                if (!runtime.Store.DungeonDefinitionById.TryGetValue(selectedDungeonId, out var selected))
                {
                    selectedAdventureView = AdventureView.Map;
                    selectedDungeonId = "dungeon_ancient_rock_throne";
                }
                else
                {
                    BuildDungeonPreparePanel(parent, selected);
                    return;
                }
            }

            if (selectedAdventureView == AdventureView.Territory)
            {
                BuildTerritoryPanel(parent);
                return;
            }

            BuildPresentWorldMap(parent);
        }

        private void BuildPresentWorldMap(RectTransform parent)
        {
            var map = CreatePanel(parent, "PresentWorldMap", new Color(0.16f, 0.20f, 0.13f, 1f));
            SetLayout(map, -1f, -1f, 1f, 1f);
            map.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            AddCardButton(map, delegate { });

            BuildWorldMapBackground(map);
            BuildWorldMapRoute(map, new Vector2(0.50f, 0.84f), new Vector2(0.22f, 0.71f), 0.30f);
            BuildWorldMapRoute(map, new Vector2(0.50f, 0.84f), new Vector2(0.76f, 0.70f), 0.30f);
            BuildWorldMapRoute(map, new Vector2(0.22f, 0.71f), new Vector2(0.26f, 0.55f), 0.18f);
            BuildWorldMapRoute(map, new Vector2(0.76f, 0.70f), new Vector2(0.73f, 0.55f), 0.18f);
            BuildWorldMapRoute(map, new Vector2(0.26f, 0.55f), new Vector2(0.24f, 0.39f), 0.18f);
            BuildWorldMapRoute(map, new Vector2(0.73f, 0.55f), new Vector2(0.75f, 0.38f), 0.18f);
            BuildWorldMapRoute(map, new Vector2(0.24f, 0.39f), new Vector2(0.50f, 0.25f), 0.30f);
            BuildWorldMapRoute(map, new Vector2(0.75f, 0.38f), new Vector2(0.50f, 0.25f), 0.30f);

            BuildWorldMapTitle(map);
            BuildWorldMapNode(map, "主城", "home", new Vector2(0.50f, 0.84f), new Vector2(210f, 96f), AccentColor, delegate
            {
                activePanel = MainPanel.Tower;
                RefreshAll();
            });
            BuildWorldMapNode(map, "试炼之塔", "tower", new Vector2(0.22f, 0.71f), new Vector2(214f, 96f), CardColor, delegate
            {
                activePanel = MainPanel.Tower;
                RefreshAll();
            });
            BuildWorldMapNode(map, "过去时空", "tower_gate", new Vector2(0.76f, 0.70f), new Vector2(214f, 96f), new Color(0.44f, 0.25f, 0.13f, 1f), delegate
            {
                selectedAdventureView = AdventureView.Territory;
                RefreshAll();
            });

            BuildWorldMapDungeonNode(map, "水之塔", "role_water_defense", "dungeon_element_water_tower", new Vector2(0.26f, 0.55f), new Color(0.16f, 0.36f, 0.48f, 1f));
            BuildWorldMapDungeonNode(map, "火之塔", "role_fire_attack", "dungeon_element_fire_tower", new Vector2(0.73f, 0.55f), new Color(0.48f, 0.18f, 0.11f, 1f));
            BuildWorldMapDungeonNode(map, "风之塔", "role_wind_support", "dungeon_element_wind_tower", new Vector2(0.24f, 0.39f), new Color(0.20f, 0.42f, 0.20f, 1f));
            BuildWorldMapDungeonNode(map, "古岩王座", "tower_flag", "dungeon_ancient_rock_throne", new Vector2(0.75f, 0.38f), CardColor);
            BuildWorldMapDungeonNode(map, "赤焰深渊", "role_fire_attack", "dungeon_crimson_abyss", new Vector2(0.24f, 0.23f), new Color(0.47f, 0.15f, 0.09f, 1f));
            BuildWorldMapDungeonNode(map, "冥魂圣所", "fusion", "dungeon_soul_sanctum", new Vector2(0.74f, 0.22f), new Color(0.27f, 0.18f, 0.34f, 1f));

            BuildWorldMapNode(map, "未来时空", "tower_gate", new Vector2(0.50f, 0.10f), new Vector2(220f, 96f), new Color(0.12f, 0.30f, 0.46f, 1f), delegate
            {
                AddLog("未来时空入口暂未开放", false);
            });
        }

        private void BuildWorldMapTitle(RectTransform parent)
        {
            var title = CreatePanel(parent, "PresentWorldMapTitle", new Color(0.09f, 0.06f, 0.035f, 0.88f));
            title.anchorMin = new Vector2(0.5f, 1f);
            title.anchorMax = new Vector2(0.5f, 1f);
            title.pivot = new Vector2(0.5f, 1f);
            title.sizeDelta = new Vector2(420f, 66f);
            title.anchoredPosition = new Vector2(0f, -18f);

            var layout = title.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 8, 8);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            AddIconImage(title, "nav_explore", 44f);
            var text = AddText(title, "当前世界地图", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 20;
            text.resizeTextMaxSize = 28;
            SetLayout(text.rectTransform, -1f, 50f, 1f, 0f);
        }

        private void BuildWorldMapBackground(RectTransform parent)
        {
            BuildWorldMapLand(parent, "WorldLandNorth", new Vector2(0.50f, 0.72f), new Vector2(630f, 360f), new Color(0.34f, 0.48f, 0.21f, 1f));
            BuildWorldMapLand(parent, "WorldLandCenter", new Vector2(0.50f, 0.45f), new Vector2(700f, 440f), new Color(0.43f, 0.36f, 0.18f, 1f));
            BuildWorldMapLand(parent, "WorldLandSouth", new Vector2(0.50f, 0.20f), new Vector2(620f, 330f), new Color(0.30f, 0.26f, 0.25f, 1f));
        }

        private void BuildWorldMapLand(RectTransform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var land = CreatePanel(parent, name, color);
            land.anchorMin = anchor;
            land.anchorMax = anchor;
            land.pivot = new Vector2(0.5f, 0.5f);
            land.sizeDelta = size;
            land.anchoredPosition = Vector2.zero;
            land.localRotation = Quaternion.Euler(0f, 0f, anchor.x < 0.5f ? -7f : 7f);
            var image = land.GetComponent<Image>();
            image.sprite = CreateCircleSprite(color, new Color(0.12f, 0.08f, 0.04f, 1f));
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }

        private void BuildWorldMapRoute(RectTransform parent, Vector2 from, Vector2 to, float widthScale)
        {
            var route = CreatePanel(parent, "WorldMapRoute", new Color(0.10f, 0.07f, 0.035f, 0.62f));
            route.anchorMin = from;
            route.anchorMax = from;
            route.pivot = new Vector2(0f, 0.5f);
            var delta = new Vector2((to.x - from.x) * 720f, (to.y - from.y) * 1120f);
            route.sizeDelta = new Vector2(Mathf.Max(80f, delta.magnitude * widthScale), 10f);
            route.anchoredPosition = Vector2.zero;
            route.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            route.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildWorldMapDungeonNode(RectTransform parent, string label, string iconKey, string dungeonId, Vector2 anchor, Color color)
        {
            BuildWorldMapNode(parent, label, iconKey, anchor, new Vector2(214f, 98f), color, delegate
            {
                OpenWorldMapDungeon(dungeonId);
            });
        }

        private void BuildWorldMapNode(RectTransform parent, string label, string iconKey, Vector2 anchor, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var node = CreatePanel(parent, "WorldMapNode_" + label, color);
            node.anchorMin = anchor;
            node.anchorMax = anchor;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = size;
            node.anchoredPosition = Vector2.zero;
            AddCardButton(node, onClick);

            var layout = node.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;

            AddIconImage(node, iconKey, 44f);
            var text = AddText(node, label, 20, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 13;
            text.resizeTextMaxSize = 20;
            SetLayout(text.rectTransform, -1f, 72f, 1f, 0f);
        }

        private void OpenWorldMapDungeon(string dungeonId)
        {
            if (!runtime.Store.DungeonDefinitionById.ContainsKey(dungeonId))
            {
                AddLog("玩法入口不存在：" + dungeonId);
                return;
            }

            selectedDungeonId = dungeonId;
            selectedAdventureView = AdventureView.DungeonPrepare;
            selectedDungeonStage = GetDefaultDungeonStage(dungeonId);
            RefreshAll();
        }

        private void BuildMainTowerAdventureEntry(RectTransform parent)
        {
            var stage = runtime.State.CurrentStage;
            var row = CreatePanel(parent, "MainTowerAdventureEntry", CardColor);
            SetLayout(row, -1f, 58f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            AddCardButton(row, delegate
            {
                selectedDungeonId = "tower_main";
                selectedAdventureView = AdventureView.TowerChapterList;
                RefreshAll();
            });
            AddIconImage(row, "tower", 42f);
            var text = AddText(row, Tr("TXT_UI_MAIN_STORY_CHAPTERS") + "  " + Tr("TXT_UI_CURRENT_STAGE_VALUE", stage), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildTowerChapterListPanel(RectTransform parent)
        {
            selectedDungeonId = "tower_main";
            var state = runtime.State;
            var currentStage = Math.Max(1, state.CurrentStage);
            var panel = CreatePanel(parent, "TowerChapterList", CardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildAdventureBackRow(panel, Tr("TXT_UI_MAIN_STORY_CHAPTERS"), delegate
            {
                selectedAdventureView = AdventureView.Map;
                RefreshAll();
            });

            AddText(panel, Tr("TXT_UI_TOWER_CHAPTER_LIST_HINT"), 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);

            var list = CreatePanel(panel, "TowerChapterRows", TransparentColor);
            SetLayout(list, -1f, -1f, 1f, 1f);
            var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 8f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = false;

            var maxStage = ResolveTowerMaxStage();
            var startStage = Math.Max(1, currentStage - 2);
            var endStage = Math.Min(maxStage, Math.Max(currentStage + 2, 5));
            var stageSetId = GameDataStore.ResolveStageSetId(runtime.AutoTowers.GetCurrentTower(runtime.State));
            for (var stageId = startStage; stageId <= endStage; stageId++)
            {
                var stageKey = GameDataStore.BuildTowerStageKey(stageSetId, stageId);
                if (!runtime.Store.TowerStageBySetAndId.TryGetValue(stageKey, out var stage))
                {
                    continue;
                }

                BuildTowerChapterRow(list, stage, stageId == currentStage, stageId < currentStage);
            }
        }

        private void BuildAdventureBackRow(RectTransform parent, string title, UnityEngine.Events.UnityAction onBack)
        {
            var row = CreateContainer(parent, title + "Header");
            SetLayout(row, -1f, 54f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            CreateCompactTextButton(row, "<", 58f, 50f, EmptyCardColor, onBack);
            var text = AddText(row, title, 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 50f, 1f, 0f);
        }

        private void BuildTowerChapterRow(RectTransform parent, TowerStageRecord stage, bool current, bool cleared)
        {
            var row = CreatePanel(parent, "TowerChapterRow", current ? AccentColor : cleared ? EmptyCardColor : CardColor);
            SetLayout(row, -1f, 78f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            if (current)
            {
                AddCardButton(row, delegate
                {
                    selectedAdventureView = AdventureView.TowerPrepare;
                    RefreshAll();
                });
            }

            AddIconImage(row, current ? "tower_gate" : "tower_flag", 46f);
            var count = TowerStageRoute.GetSubStageCount(stage.StageId);
            var status = current ? Tr("TXT_UI_AVAILABLE") : cleared ? Tr("TXT_UI_CLEARED") : Tr("TXT_UI_LOCKED");
            var title = GetStageDisplayTitle(stage) + "  " + Tr("TXT_UI_CONTINUOUS_SUBSTAGES_VALUE", count) + "  " + status;
            var text = AddText(row, title, 23, FontStyle.Bold, current ? BackgroundColor : TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 56f, 1f, 0f);
        }

        private void BuildTowerPreparePanel(RectTransform parent)
        {
            var state = runtime.State;
            var stage = runtime.GetCurrentAutoTowerStage();
            var panel = CreatePanel(parent, "TowerPrepare", CardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildAdventureBackRow(panel, Tr("TXT_UI_PRE_BATTLE"), delegate
            {
                selectedAdventureView = AdventureView.TowerChapterList;
                RefreshAll();
            });

            AddText(panel, GetStageDisplayTitle(stage) + "  " + Tr("TXT_UI_STAGE_VALUE", state.CurrentStage), 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            BuildTowerStageSummary(panel, stage);
            BuildTowerPreBattleLineup(panel);
            BuildTowerTeamSummary(panel);
            AddText(panel, Tr("TXT_UI_DIFFICULTY_DROP_RESERVED"), 21, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);

            var actions = CreateContainer(panel, "TowerActions");
            SetLayout(actions, -1f, 62f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            if (dungeonBattlePlaying)
            {
                CreateCompactTextButton(actions, "战斗中", -1f, 56f, EmptyCardColor, delegate { });
            }
            else
            {
                CreateCompactTextButton(actions, Tr("TXT_UI_PLACEHOLDER_SPECIAL_BUTTON"), -1f, 56f, EmptyCardColor, delegate { });
                CreateCompactTextButton(actions, Tr("TXT_UI_PLACEHOLDER_ASSIST_BUTTON"), -1f, 56f, EmptyCardColor, delegate { });
                CreateCompactTextButton(actions, Tr("TXT_UI_START_BATTLE"), -1f, 56f, AccentColor, StartTowerStageRun);
            }

            if (lastTowerStageRunResult != null)
            {
                BuildTowerStageResultPanel(panel, lastTowerStageRunResult);
            }
        }

        private void BuildTowerStageSummary(RectTransform parent, TowerStageRecord stage)
        {
            var count = TowerStageRoute.GetSubStageCount(runtime.State.CurrentStage);
            var row = CreatePanel(parent, "TowerStageSummary", EmptyCardColor);
            SetLayout(row, -1f, 70f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            AddIconImage(row, "tower", 42f);
            var text = AddText(row, GetStageDisplayTitle(stage) + "  " + Tr("TXT_UI_CONTINUOUS_SUBSTAGES_BOSS_HINT", count), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 54f, 1f, 0f);
        }

        private void BuildTowerPreBattleLineup(RectTransform parent)
        {
            var row = CreatePanel(parent, "TowerPreBattleLineup", EmptyCardColor);
            SetLayout(row, -1f, 98f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;

            AddText(row, Tr("TXT_UI_PLAYER_SIDE"), 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            var players = GetTowerTeamMembers();
            for (var i = 0; i < Math.Min(5, players.Count); i++)
            {
                BuildSmallCharacterIcon(row, players[i]);
            }

            var versus = AddText(row, Tr("TXT_UI_VERSUS"), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(versus.rectTransform, 58f, 72f, 0f, 0f);

            AddText(row, Tr("TXT_UI_ENEMY_PREVIEW"), 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            var enemyCount = Math.Min(5, TowerStageRoute.GetSubStageCount(runtime.State.CurrentStage));
            for (var i = 0; i < enemyCount; i++)
            {
                var cell = CreatePanel(row, "TowerEnemyPreview", CardColor);
                SetLayout(cell, 54f, 54f, 0f, 0f);
                AddIconImage(cell, i == enemyCount - 1 ? "tower_gate" : "battle", 34f);
            }
        }

        private void BuildTowerTeamSummary(RectTransform parent)
        {
            var team = GetTowerTeamMembers();
            var row = CreatePanel(parent, "TowerTeam", EmptyCardColor);
            SetLayout(row, -1f, 82f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            AddText(row, "队伍", 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            foreach (var member in team)
            {
                var cell = CreatePanel(row, "TowerTeamMember", CardColor);
                SetLayout(cell, 58f, 58f, 0f, 0f);
                AddIconImage(cell, RoleIconKey(member.Element, member.Profession), 38f);
            }

            if (team.Count == 0)
            {
                var empty = AddText(row, "未配置，请到队伍页签调整主线阵型", 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
                SetLayout(empty.rectTransform, -1f, 58f, 1f, 0f);
            }
        }

        private List<SuperTower.Runtime.Characters.CharacterInstance> GetTowerTeamMembers()
        {
            var team = new List<SuperTower.Runtime.Characters.CharacterInstance>();
            foreach (var character in runtime.State.Characters)
            {
                if (character != null && character.TeamSlot > 0)
                {
                    team.Add(character);
                }
            }

            team.Sort((left, right) => left.TeamSlot.CompareTo(right.TeamSlot));
            return team;
        }

        private void BuildSmallCharacterIcon(RectTransform parent, SuperTower.Runtime.Characters.CharacterInstance character)
        {
            var cell = CreatePanel(parent, "SmallCharacterIcon", CardColor);
            SetLayout(cell, 54f, 54f, 0f, 0f);
            AddIconImage(cell, RoleIconKey(character.Element, character.Profession), 34f);
        }

        private void BuildTowerStageResultPanel(RectTransform parent, TowerStageRunResult result)
        {
            var panel = CreatePanel(parent, "TowerStageResult", PanelColor);
            SetLayout(panel, -1f, 228f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var title = "战果  " + result.CompletedSubStages + "/" + Math.Max(1, result.Records.Count);
            AddText(panel, title + "  " + (result.Win ? "通关" : Tr(result.StopReason)), 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            AddText(panel, FormatDungeonRewards(result.TotalRewards), 20, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);

            var actions = CreateContainer(panel, "TowerStageResultActions");
            SetLayout(actions, -1f, 50f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            CreateCompactTextButton(actions, "战斗记录", -1f, 48f, CardColor, delegate { ShowTowerStageBattleRecord(result); });
        }

        private void BuildDungeonEntry(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var unlocked = runtime.State.LegionReputation >= dungeon.UnlockLegionReputation;
            var row = CreatePanel(parent, "DungeonEntry", unlocked ? CardColor : EmptyCardColor);
            SetLayout(row, -1f, 58f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            AddCardButton(row, delegate
            {
                selectedDungeonId = dungeon.Id;
                selectedAdventureView = AdventureView.DungeonPrepare;
                selectedDungeonStage = GetDefaultDungeonStage(dungeon.Id);
                RefreshAll();
            });
            AddIconImage(row, DungeonIconKey(dungeon), 42f);
            var name = runtime.Language.Get(dungeon.NameTextId);
            var subtitle = unlocked ? DungeonSubtitle(dungeon) : "声望 " + dungeon.UnlockLegionReputation + " 解锁";
            var text = AddText(row, name + "  " + subtitle, 24, FontStyle.Bold, unlocked ? TextColor : MutedTextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildDungeonPreparePanel(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var panel = CreatePanel(parent, "DungeonPrepare", CardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var maxStage = Math.Max(1, dungeon.MaxStage);
            selectedDungeonStage = Mathf.Clamp(selectedDungeonStage, 1, maxStage);
            var stageKey = dungeon.Id + ":" + selectedDungeonStage;
            runtime.Store.DungeonStageByKey.TryGetValue(stageKey, out var stage);

            BuildAdventureBackRow(panel, runtime.Language.Get(dungeon.NameTextId), delegate
            {
                selectedAdventureView = AdventureView.Map;
                RefreshAll();
            });

            AddText(panel, runtime.Language.Get(dungeon.NameTextId) + " 第" + selectedDungeonStage + "层", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            BuildDungeonStageSelector(panel, dungeon);
            BuildDungeonTeamSummary(panel, dungeon);

            var detail = stage == null ? "层数数据缺失" : DungeonStageDetail(dungeon, stage);
            AddText(panel, detail, 21, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);

            var actions = CreateContainer(panel, "DungeonActions");
            SetLayout(actions, -1f, 62f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            if (dungeon.RewardMode == "Repeat")
            {
                if (dungeonBattlePlaying && lastDungeonRunResult != null && lastDungeonRunResult.DungeonId == dungeon.Id)
                {
                    CreateCompactTextButton(actions, dungeonStopRequested ? "停止中" : "停止", -1f, 56f, EmptyCardColor, RequestStopDungeonRun);
                }
                else
                {
                    CreateCompactTextButton(actions, "单次", -1f, 56f, AccentColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 1); });
                    CreateCompactTextButton(actions, "10次", -1f, 56f, CardColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 10); });
                    CreateCompactTextButton(actions, "30次", -1f, 56f, CardColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 30); });
                }
            }
            else
            {
                if (dungeonBattlePlaying && lastDungeonRunResult != null && lastDungeonRunResult.DungeonId == dungeon.Id)
                {
                    CreateCompactTextButton(actions, dungeonStopRequested ? "停止中" : "停止", -1f, 56f, EmptyCardColor, RequestStopDungeonRun);
                }
                else
                {
                    CreateCompactTextButton(actions, "挑战", -1f, 56f, AccentColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 1); });
                }
            }

            if (lastDungeonRunResult != null && lastDungeonRunResult.DungeonId == dungeon.Id)
            {
                BuildDungeonLootPanel(panel, lastDungeonRunResult);
            }
        }

        private void BuildDungeonStageSelector(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var row = CreateContainer(parent, "DungeonStageSelector");
            SetLayout(row, -1f, 48f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            CreateCompactTextButton(row, "<", 58f, 44f, CardColor, delegate
            {
                selectedDungeonStage = Math.Max(1, selectedDungeonStage - 1);
                RefreshAll();
            });
            var unlockedMax = GetDefaultDungeonStage(dungeon.Id);
            var label = AddText(row, "已开放 " + unlockedMax + "/" + dungeon.MaxStage, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(label.rectTransform, -1f, 44f, 1f, 0f);
            CreateCompactTextButton(row, ">", 58f, 44f, CardColor, delegate
            {
                selectedDungeonStage = Math.Min(Math.Max(1, dungeon.MaxStage), selectedDungeonStage + 1);
                RefreshAll();
            });
        }

        private void BuildDungeonTeamSummary(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var team = runtime.GetTeamPreset(dungeon.TeamPresetId);
            var row = CreatePanel(parent, "DungeonTeam", EmptyCardColor);
            SetLayout(row, -1f, 82f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            AddText(row, "队伍", 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            foreach (var member in team)
            {
                var cell = CreatePanel(row, "DungeonTeamMember", CardColor);
                SetLayout(cell, 58f, 58f, 0f, 0f);
                AddIconImage(cell, RoleIconKey(member.Element, member.Profession), 38f);
            }
            if (team.Count == 0)
            {
                var empty = AddText(row, "未配置，请到队伍页签保存该玩法队伍", 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
                SetLayout(empty.rectTransform, -1f, 58f, 1f, 0f);
            }
        }

        private void BuildDungeonLootPanel(RectTransform parent, DungeonRunResult result)
        {
            var panel = CreatePanel(parent, "DungeonLoot", PanelColor);
            SetLayout(panel, -1f, 264f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildDungeonLootHeader(panel, result);
            BuildDungeonLootRewardGrid(panel, result);

            if (dungeonBattlePlaying)
            {
                AddText(panel, dungeonStopRequested ? "停止请求已提交，本轮结束后停止" : "连续挑战进行中", 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            }

            var actions = CreateContainer(panel, "DungeonLootActions");
            SetLayout(actions, -1f, 50f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            if (dungeonBattlePlaying)
            {
                CreateCompactTextButton(actions, dungeonStopRequested ? "停止中" : "停止", -1f, 48f, EmptyCardColor, RequestStopDungeonRun);
            }

            CreateCompactTextButton(actions, "战斗记录", -1f, 48f, CardColor, delegate { ShowDungeonBattleRecord(result); });
        }

        private void BuildDungeonLootHeader(RectTransform parent, DungeonRunResult result)
        {
            var header = CreatePanel(parent, "DungeonLootHeader", EmptyCardColor);
            SetLayout(header, -1f, 70f, 1f, 0f);

            var completed = Mathf.Clamp(result.CompletedRuns, 0, Math.Max(1, result.Records.Count));
            var total = Math.Max(1, result.Records.Count);
            var title = AddText(header, "战利品  " + completed + "/" + total, 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            title.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            title.rectTransform.offsetMin = new Vector2(12f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;

            var statusLine = Tr(result.StopReason) + "  " + result.WinRuns + "胜/" + result.FailedRuns + "负  体力-" + result.StaminaSpent;
            var statusText = AddText(header, statusLine, 20, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            statusText.rectTransform.anchorMin = new Vector2(0.42f, 0.50f);
            statusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusText.rectTransform.offsetMin = Vector2.zero;
            statusText.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var bar = CreatePanel(header, "DungeonLootProgressBar", BackgroundColor);
            bar.anchorMin = new Vector2(0f, 0.13f);
            bar.anchorMax = new Vector2(1f, 0.42f);
            bar.offsetMin = new Vector2(12f, 0f);
            bar.offsetMax = new Vector2(-12f, 0f);
            var fill = CreatePanel(bar, "Fill", AccentColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(completed / (float)total), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        private void BuildDungeonLootRewardGrid(RectTransform parent, DungeonRunResult result)
        {
            var grid = CreatePanel(parent, "DungeonLootRewardGrid", new Color(0.10f, 0.075f, 0.045f, 1f));
            SetLayout(grid, -1f, 94f, 1f, 0f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = new Vector2(8f, 8f);
            layout.cellSize = new Vector2(134f, 36f);

            var rewards = BuildDungeonRewardItems(result.TotalRewards);
            if (rewards.Count == 0)
            {
                BuildDungeonRewardCell(grid, "暂无奖励", "bag", CardColor, "");
                return;
            }

            var count = Math.Min(10, rewards.Count);
            for (var i = 0; i < count; i++)
            {
                var reward = rewards[i];
                BuildDungeonRewardCell(grid, reward.Label, reward.IconKey, reward.Color, reward.CountText);
            }
        }

        private List<DungeonRewardItemView> BuildDungeonRewardItems(RewardResult rewards)
        {
            var items = new List<DungeonRewardItemView>();
            if (rewards == null)
            {
                return items;
            }

            if (rewards.Diamond > 0)
            {
                items.Add(new DungeonRewardItemView("钻石", "diamond", new Color(0.36f, 0.88f, 1f, 1f), GameUiDisplayRules.FormatLargeNumber(rewards.Diamond)));
            }

            if (rewards.Gold > 0)
            {
                items.Add(new DungeonRewardItemView("金币", "gold", AccentColor, GameUiDisplayRules.FormatLargeNumber(rewards.Gold)));
            }

            foreach (var reward in rewards.Inscriptions)
            {
                var inscription = reward == null ? null : reward.Inscription;
                if (inscription == null)
                {
                    continue;
                }

                items.Add(new DungeonRewardItemView(
                    FormatInscriptionName(inscription),
                    ResolveInscriptionBookIconKey(inscription),
                    QualityColor(inscription.QualityId),
                    "1"));
            }

            return items;
        }

        private static void AddRewards(RewardResult total, RewardResult add)
        {
            if (total == null || add == null)
            {
                return;
            }

            total.Gold += add.Gold;
            total.Diamond += add.Diamond;
            total.Exp += add.Exp;
            total.StageAdvanced = total.StageAdvanced || add.StageAdvanced;
            total.CharacterBagFull = total.CharacterBagFull || add.CharacterBagFull;
            total.InscriptionBagFull = total.InscriptionBagFull || add.InscriptionBagFull;
            total.Inscriptions.AddRange(add.Inscriptions);
            total.Characters.AddRange(add.Characters);
            total.FamilyPrestiges.AddRange(add.FamilyPrestiges);
        }

        private void BuildDungeonRewardCell(RectTransform parent, string label, string iconKey, Color color, string countText)
        {
            var cell = CreatePanel(parent, "DungeonRewardCell", CardColor);
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 4);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;

            var icon = CreatePanel(cell, "Icon", color);
            SetLayout(icon, 28f, 28f, 0f, 0f);
            var image = icon.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }

            var text = AddText(cell, string.IsNullOrWhiteSpace(countText) ? label : label + " x" + countText, 16, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = 16;
            SetLayout(text.rectTransform, 92f, 28f, 0f, 0f);
        }

        private int GetDefaultDungeonStage(string dungeonId)
        {
            var next = Math.Max(1, DungeonRunService.GetHighestClearedStage(runtime.State, dungeonId) + 1);
            return runtime.Store.DungeonDefinitionById.TryGetValue(dungeonId, out var dungeon) && dungeon.MaxStage > 0
                ? Math.Min(next, dungeon.MaxStage)
                : next;
        }

        private string DungeonSubtitle(DungeonDefinitionRecord dungeon)
        {
            if (dungeon.DungeonType == "ElementTower")
            {
                return "逐层挑战";
            }

            return dungeon.RewardMode == "Repeat" ? "单次 / 10次 / 30次" : "副本入口";
        }

        private string DungeonIconKey(DungeonDefinitionRecord dungeon)
        {
            if (dungeon.Id.Contains("crimson"))
            {
                return "role_fire_attack";
            }

            if (dungeon.Id.Contains("soul"))
            {
                return "fusion";
            }

            if (dungeon.Id.Contains("water"))
            {
                return "role_water_defense";
            }

            if (dungeon.Id.Contains("wind"))
            {
                return "role_wind_support";
            }

            return "tower";
        }

        private string DungeonStageDetail(DungeonDefinitionRecord dungeon, DungeonStageRecord stage)
        {
            if (dungeon.RewardMode == "Repeat")
            {
                return "首领等级 " + stage.DisplayLevel + "，体力 " + stage.StaminaCost + "，胜利掉落 1 本印记";
            }

            var diamond = stage.StageIndex % 5 == 0 ? 200 : 50;
            return "首领等级 " + stage.DisplayLevel + "，不消耗体力，首次通关 " + GameUiDisplayRules.FormatLargeNumber(diamond) + " 钻石 + " + GameUiDisplayRules.FormatLargeNumber((stage.StageIndex + 9) * 20) + " 金币";
        }

        private void StartDungeonRun(string dungeonId, int stageIndex, int count)
        {
            if (dungeonBattlePlaying || battlePlaying)
            {
                AddLog("当前战斗进行中，请稍后再试");
                return;
            }

            var result = runtime.CreateDungeonRunPlan(dungeonId, stageIndex, count);
            lastDungeonRunResult = result;
            dungeonStopRequested = false;
            if (!result.Success)
            {
                AddLog("副本失败：" + Tr(result.StopReason));
                RefreshAll();
                return;
            }

            AddLog("副本开始：" + result.Records.Count + "轮", false);
            RefreshAll();
            if (dungeonBattleCoroutine != null)
            {
                StopCoroutine(dungeonBattleCoroutine);
            }

            dungeonBattleCoroutine = StartCoroutine(PlayDungeonRunResult(result));
        }

        private void StartTowerStageRun()
        {
            if (dungeonBattlePlaying || battlePlaying)
            {
                AddLog("当前战斗进行中，请稍后再试");
                return;
            }

            var result = runtime.CreateTowerStageRunPlan();
            lastTowerStageRunResult = result;
            if (!result.Success)
            {
                AddLog("主线挑战失败：" + Tr(result.StopReason));
                RefreshAll();
                return;
            }

            AddLog("主线塔开始：第" + result.StageId + "层", false);
            RefreshAll();
            if (dungeonBattleCoroutine != null)
            {
                StopCoroutine(dungeonBattleCoroutine);
            }

            dungeonBattleCoroutine = StartCoroutine(PlayTowerStageRunResult(result));
        }

        private void RequestStopDungeonRun()
        {
            if (!dungeonBattlePlaying)
            {
                return;
            }

            dungeonStopRequested = true;
            AddLog("已请求停止副本，当前轮结束后停止", false);
            RefreshAll();
        }

        private string FormatDungeonRewards(RewardResult rewards)
        {
            if (rewards == null)
            {
                return "暂无奖励";
            }

            var parts = new List<string>();
            if (rewards.Diamond > 0)
            {
                parts.Add("钻石 x" + GameUiDisplayRules.FormatLargeNumber(rewards.Diamond));
            }

            if (rewards.Gold > 0)
            {
                parts.Add("金币 x" + GameUiDisplayRules.FormatLargeNumber(rewards.Gold));
            }

            foreach (var reward in rewards.Inscriptions)
            {
                var inscription = reward == null ? null : reward.Inscription;
                if (inscription == null)
                {
                    continue;
                }

                parts.Add(FormatInscriptionName(inscription) + " x1");
            }

            return parts.Count == 0 ? "暂无奖励" : string.Join("  ", parts);
        }

        private void ShowDungeonBattleRecord(DungeonRunResult result)
        {
            ShowSimpleModal("战斗记录", BuildDungeonBattleRecordText(result));
        }

        private string BuildDungeonBattleRecordText(DungeonRunResult result)
        {
            if (result == null || result.Records.Count == 0)
            {
                return "暂无记录";
            }

            var builder = new StringBuilder();
            foreach (var record in result.Records)
            {
                builder.Append(record.RunIndex);
                builder.Append("/");
                builder.Append(record.TotalRuns);
                builder.Append("  ");
                builder.Append(record.Win ? "胜利" : "失败");
                builder.Append("  小关 ");
                builder.Append(record.LastSubStage);
                builder.Append("/5  ");
                builder.Append(FormatDungeonRewards(record.Rewards));
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private void ShowTowerStageBattleRecord(TowerStageRunResult result)
        {
            ShowSimpleModal("战斗记录", BuildTowerStageBattleRecordText(result));
        }

        private string BuildTowerStageBattleRecordText(TowerStageRunResult result)
        {
            if (result == null || result.Records.Count == 0)
            {
                return "暂无记录";
            }

            var builder = new StringBuilder();
            foreach (var record in result.Records)
            {
                builder.Append("第");
                builder.Append(record.SubStageIndex);
                builder.Append("小关  ");
                builder.Append(record.Boss ? "首领" : "小关");
                builder.Append("  ");
                builder.Append(record.Battle != null && record.Battle.Status == BattleResultStatus.PlayerWin ? "胜利" : "失败");
                builder.Append("  ");
                builder.Append(FormatDungeonRewards(record.Rewards));
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private IEnumerator PlayDungeonRunResult(DungeonRunResult result)
        {
            if (result == null || result.Records == null || result.Records.Count == 0)
            {
                yield break;
            }

            autoMonsterRunning = false;
            dungeonBattlePlaying = true;
            activePanel = MainPanel.Tower;
            RefreshAll();

            foreach (var record in result.Records)
            {
                if (dungeonStopRequested && result.CompletedRuns > 0)
                {
                    result.StopReason = "玩家停止";
                    break;
                }

                if (record == null || record.Battles == null)
                {
                    continue;
                }

                if (!runtime.BeginDungeonRun(result, out var beginReason))
                {
                    result.StopReason = beginReason;
                    AddLog("副本停止：" + Tr(beginReason));
                    break;
                }

                RefreshStatus();
                RefreshAll();

                for (var i = 0; i < record.Battles.Count; i++)
                {
                    var battle = record.Battles[i];
                    var setup = record.Setups != null && i < record.Setups.Count ? record.Setups[i] : null;
                    if (battle == null || setup == null)
                    {
                        continue;
                    }

                    var run = new TowerRunResult
                    {
                        Setup = setup,
                        Battle = battle,
                        Rewards = i == record.Battles.Count - 1 ? record.Rewards : null,
                    };

                    yield return PlayResolvedBattle(run, setup.EncounterType == TowerStageRoute.EncounterBoss, run.Rewards);
                    if (battle.Status != BattleResultStatus.PlayerWin)
                    {
                        break;
                    }
                }

                runtime.SettleDungeonRunRecord(result, record);
                if (record.Win && HasHudRewards(record.Rewards))
                {
                    yield return ShowBattleHudNotice("获得奖励", record.Rewards, 1.25f);
                }

                AddLog("副本进度：" + result.CompletedRuns + "/" + result.Records.Count + "，" + result.WinRuns + "胜 " + result.FailedRuns + "负", false);
                SaveGameSilently();
                RefreshStatus();
                RefreshAll();

                if (dungeonStopRequested)
                {
                    result.StopReason = "玩家停止";
                    break;
                }
            }

            activeBattle = null;
            battlePlaying = false;
            bossBattleActive = false;
            dungeonBattlePlaying = false;
            dungeonStopRequested = false;
            dungeonBattleCoroutine = null;
            StartDungeonResultCountdown();
            SaveGameSilently();
            RefreshAll();
            EnsureTowerAutomationRunning();
        }

        private IEnumerator PlayTowerStageRunResult(TowerStageRunResult result)
        {
            if (result == null || result.Records == null || result.Records.Count == 0)
            {
                yield break;
            }

            autoMonsterRunning = false;
            dungeonBattlePlaying = true;
            activePanel = MainPanel.Tower;
            runtime.BeginTowerStageRun();
            RefreshAll();

            foreach (var record in result.Records)
            {
                if (record == null || record.Battle == null || record.Setup == null)
                {
                    continue;
                }

                var run = new TowerRunResult
                {
                    Setup = record.Setup,
                    Battle = record.Battle,
                };

                yield return PlayResolvedBattle(run, record.Boss, null);
                var rewards = record.Boss
                    ? runtime.SettleBossBattle(record.Battle)
                    : runtime.SettleMonsterBattle(record.Battle);
                record.Rewards = rewards;
                run.Rewards = rewards;
                AddRewards(result.TotalRewards, rewards);
                result.CompletedSubStages = record.SubStageIndex;
                SaveGameSilently();
                RefreshStatus();
                if (HasHudRewards(rewards))
                {
                    yield return ShowBattleHudNotice("获得奖励", rewards, 1.25f);
                }

                if (record.Battle.Status != BattleResultStatus.PlayerWin)
                {
                    result.Win = false;
                    result.StopReason = "挑战失败";
                    break;
                }

                if (record.Boss)
                {
                    result.Win = true;
                    result.StopReason = "挑战完成";
                    break;
                }
            }

            activeBattle = null;
            battlePlaying = false;
            bossBattleActive = false;
            dungeonBattlePlaying = false;
            dungeonBattleCoroutine = null;
            activePanel = MainPanel.Tower;
            SaveGameSilently();
            RefreshAll();
            EnsureTowerAutomationRunning();
        }

        private int ResolveTowerMaxStage()
        {
            var maxStage = 1;
            if (runtime != null && runtime.Store != null && runtime.Store.TowerStages != null)
            {
                foreach (var stage in runtime.Store.TowerStages)
                {
                    if (stage != null)
                    {
                        maxStage = Math.Max(maxStage, stage.StageId);
                    }
                }
            }

            return maxStage;
        }

        private IEnumerator PlayResolvedBattle(TowerRunResult run, bool boss, RewardResult rewards)
        {
            yield return PlayResolvedBattle(run, boss, rewards, false);
        }

        private IEnumerator PlayResolvedBattle(TowerRunResult run, bool boss, RewardResult rewards, bool keepTimer)
        {
            if (run == null || run.Battle == null)
            {
                yield break;
            }

            activeBattle = run;
            ClearPersistentCorpseLootDrops();
            CaptureBattleHpSnapshot(run.Battle);
            ResetBattleRuntimeStats(run.Battle);
            bossBattleActive = boss;
            battlePlaying = true;
            battlePreparing = true;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            if (!keepTimer || battleTimerRemaining <= 0f)
            {
                battleTimerRemaining = BattleTimeLimitSeconds;
            }
            displayRound = BattlePrepareSeconds;
            RefreshAutoTowerUi();
            EnsureActiveBattleViews(run.Battle);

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

            var timedOut = battleTimeLimitReached;
            var playerWon = !timedOut && run.Battle.Status == BattleResultStatus.PlayerWin;
            lastBattlePlayerWon = playerWon;
            lastBattleWasBoss = boss;
            RefreshStatus();
            if (!playerWon)
            {
                var defeatNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_LOSE"), null, 1.8f));
                yield return AnimateBattleDefeatFade();
                yield return defeatNotice;
            }
            else
            {
                yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), rewards, 1.8f);
            }

            ClearPersistentCorpseLootDrops();
            activeBattle = null;
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            bossBattleActive = false;
            battlePlaying = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = keepTimer && timedOut;
            if (!keepTimer)
            {
                battleTimerRemaining = 0f;
            }
            displayRound = 0;
            RefreshAutoTowerUi();
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(TowerTravelSeconds));
        }

        private void StartDungeonResultCountdown()
        {
            dungeonResultCountdownActive = true;
            dungeonResultCountdownRemaining = 180f;
        }

        private void CancelDungeonResultCountdown()
        {
            if (!dungeonResultCountdownActive)
            {
                return;
            }

            dungeonResultCountdownActive = false;
            dungeonResultCountdownRemaining = 0f;
        }

        private void UpdateDungeonResultCountdown()
        {
            if (!dungeonResultCountdownActive || dungeonBattlePlaying)
            {
                return;
            }

            dungeonResultCountdownRemaining -= Time.deltaTime;
            if (dungeonResultCountdownRemaining > 0f)
            {
                return;
            }

            dungeonResultCountdownActive = false;
            dungeonResultCountdownRemaining = 0f;
            activePanel = MainPanel.Tower;
            lastDungeonRunResult = null;
            RefreshAll();
        }
    }
}
