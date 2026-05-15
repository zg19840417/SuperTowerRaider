using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Teams;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildTeamPanel(RectTransform parent)
        {
            BuildTeamPresetPanel(parent);

            var formationSection = CreateTeamSection(parent, "FormationSection", TeamFormationSectionHeight, 0f);
            AddPlainSectionHeader(formationSection, "阵型");
            var board = CreatePanel(formationSection, "FormationBattlefield", new Color(0.075f, 0.052f, 0.034f, 0.96f));
            SetLayout(board, -1f, -1f, 1f, 1f);
            BuildTeamBattlefieldBoard(board);

            var standbySection = CreateTeamSection(parent, "StandbySection", TeamStandbySectionHeight, 0f);
            AddPlainSectionHeader(standbySection, "待选角色");
            var standbyCharacters = new List<CharacterInstance>();
            foreach (var character in runtime.State.Characters)
            {
                standbyCharacters.Add(character);
            }

            standbyCharacters.Sort(CompareTeamStandbyCharacters);
            if (standbyCharacters.Count == 0)
            {
                BuildEmptyCard(standbySection, "暂无待选角色", "", "team", 220f);
                return;
            }

            var standbyBoard = CreateTeamStandbyScroll(standbySection, "StandbyCharacterRow", standbyCharacters.Count);
            foreach (var character in standbyCharacters)
            {
                BuildCharacterCard(standbyBoard, character);
            }
        }

        private void BuildTeamPresetPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "TeamPresetPanel", PanelColor);
            SetLayout(panel, -1f, 164f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            AddText(panel, "玩法队伍", 26, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);

            var tabs = CreateContainer(panel, "TeamPresetTabs");
            SetLayout(tabs, -1f, 48f, 1f, 0f);
            var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 6f;
            tabLayout.childControlHeight = true;
            tabLayout.childControlWidth = true;
            tabLayout.childForceExpandWidth = true;

            foreach (var option in GetTeamPresetOptions())
            {
                var presetId = option.Item1;
                var selected = selectedTeamPresetId == presetId;
                CreateCompactTextButton(tabs, option.Item2, -1f, 46f, selected ? AccentColor : CardColor, delegate
                {
                    selectedTeamPresetId = presetId;
                    RefreshAll();
                });
            }

            var actions = CreateContainer(panel, "TeamPresetActions");
            SetLayout(actions, -1f, 52f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlHeight = true;
            actionLayout.childControlWidth = true;
            actionLayout.childForceExpandWidth = true;

            if (selectedTeamPresetId == "team_main")
            {
                AddText(actions, "主线使用当前阵型；副本和属性塔可保存独立队伍。", 21, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                return;
            }

            var presetTeam = runtime.GetTeamPreset(selectedTeamPresetId);
            AddText(actions, "当前预设 " + presetTeam.Count + "/5", 21, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            CreateCompactTextButton(actions, "保存当前阵型", -1f, 50f, AccentColor, SaveSelectedTeamPreset);
            CreateCompactTextButton(actions, "解除队伍", -1f, 50f, CardColor, ClearSelectedTeamPreset);
        }

        private List<Tuple<string, string>> GetTeamPresetOptions()
        {
            return new List<Tuple<string, string>>
            {
                new Tuple<string, string>("team_main", "主线"),
                new Tuple<string, string>("team_dungeon_rock", "古岩"),
                new Tuple<string, string>("team_dungeon_crimson", "赤焰"),
                new Tuple<string, string>("team_dungeon_soul", "冥魂"),
                new Tuple<string, string>("team_tower_water", "水塔"),
                new Tuple<string, string>("team_tower_fire", "火塔"),
                new Tuple<string, string>("team_tower_wind", "风塔"),
                new Tuple<string, string>("team_territory_beginner", "初始"),
                new Tuple<string, string>("team_territory_water", "里水"),
                new Tuple<string, string>("team_territory_fire", "里火"),
                new Tuple<string, string>("team_territory_wind", "里风"),
                new Tuple<string, string>("team_territory_rock", "古岩"),
                new Tuple<string, string>("team_territory_crimson", "赤焰"),
                new Tuple<string, string>("team_territory_soul", "冥魂"),
            };
        }

        private void SaveSelectedTeamPreset()
        {
            var slots = new List<TeamPresetSlotState>();
            foreach (var character in runtime.State.Characters)
            {
                if (character == null || character.TeamSlot <= 0)
                {
                    continue;
                }

                slots.Add(new TeamPresetSlotState
                {
                    CharacterInstanceId = character.InstanceId,
                    TeamSlot = character.TeamSlot,
                    Row = character.Row,
                    Column = character.Column,
                });
            }

            var result = runtime.SaveTeamPreset(selectedTeamPresetId, slots);
            AddLog(result.Success ? "已保存玩法队伍" : "保存失败：" + result.Reason);
            if (result.Success)
            {
                SaveGameSilently();
            }

            RefreshAll();
        }

        private void ClearSelectedTeamPreset()
        {
            var result = runtime.ClearTeamPreset(selectedTeamPresetId);
            AddLog(result.Success ? "已解除玩法队伍" : "解除失败：" + result.Reason);
            if (result.Success)
            {
                SaveGameSilently();
            }

            RefreshAll();
        }

        private RectTransform CreateTeamSection(RectTransform parent, string name, float preferredHeight, float flexibleHeight)
        {
            var section = CreatePanel(parent, name, TransparentColor);
            SetLayout(section, -1f, preferredHeight, 1f, flexibleHeight);
            var layout = section.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return section;
        }

        private void BuildCharacterSlot(RectTransform parent, string row, int column, CharacterInstance character)
        {
            var slot = CreatePanel(parent, "FormationSlot", TransparentColor);
            var anchor = TeamBattlefieldSlotAnchor(row, column);
            slot.anchorMin = anchor;
            slot.anchorMax = anchor;
            slot.pivot = new Vector2(0.5f, 0.5f);
            slot.sizeDelta = new Vector2(TeamBattlefieldPawnWidth, TeamBattlefieldPawnHeight);
            slot.anchoredPosition = new Vector2(0f, TeamBattlefieldPawnVerticalOffset);
            AddTeamSlotDropTarget(slot, row, column);

            BuildTeamFormationSlotPad(slot, row, column, character == null);
            if (character == null)
            {
                BuildTeamEmptyFormationHint(slot, row, column);
                return;
            }

            var unit = BuildCharacterDisplayUnit(character);
            BuildTeamFormationPawn(slot, unit, character, row, column);
        }

        private void BuildCharacterCard(RectTransform parent, CharacterInstance character)
        {
            var unit = BuildCharacterDisplayUnit(character);
            var selected = character != null && character.InstanceId == selectedTeamStandbyCharacterId;
            var card = BuildCharacterDisplayCard(parent, unit, delegate { SelectTeamStandbyCharacter(character); }, selected, CharacterCardProfile.TeamStandby);
            SetFixedLayout(card, TeamStandbyCardWidth, TeamStandbyCardHeight);
            AddTeamDragSource(card, character.InstanceId);
        }

        private void SelectTeamStandbyCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            selectedTeamStandbyCharacterId = character.InstanceId;
            RefreshAll();
            ShowCharacterDetail(character);
        }

        private int CompareTeamStandbyCharacters(CharacterInstance left, CharacterInstance right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left == null)
            {
                return 1;
            }

            if (right == null)
            {
                return -1;
            }

            var leftDeployed = left.TeamSlot > 0;
            var rightDeployed = right.TeamSlot > 0;
            if (leftDeployed != rightDeployed)
            {
                return leftDeployed ? -1 : 1;
            }

            if (leftDeployed)
            {
                var slot = left.TeamSlot.CompareTo(right.TeamSlot);
                if (slot != 0)
                {
                    return slot;
                }
            }

            return CompareRolePanelCharacters(left, right);
        }

        private void BuildTeamBattlefieldBoard(RectTransform board)
        {
            BuildTeamBattlefieldBackdrop(board);
            foreach (var row in PlayerBattleRows)
            {
                for (var column = 1; column <= 3; column++)
                {
                    BuildCharacterSlot(board, row, column, FindDeployedCharacter(row, column));
                }
            }
        }

        private void BuildTeamBattlefieldBackdrop(RectTransform parent)
        {
            BuildTeamBattlefieldBand(parent, "BackRowBand", TeamBattlefieldBackRowAnchorX, new Color(0.18f, 0.13f, 0.08f, 0.54f));
            BuildTeamBattlefieldBand(parent, "FrontRowBand", TeamBattlefieldFrontRowAnchorX, new Color(0.24f, 0.17f, 0.09f, 0.64f));
            for (var column = 1; column <= 3; column++)
            {
                var lane = CreatePanel(parent, "BattlefieldLane", new Color(1f, 0.84f, 0.42f, 0.08f));
                lane.anchorMin = new Vector2(0.07f, TeamBattlefieldLaneAnchorY(column) - 0.01f);
                lane.anchorMax = new Vector2(0.93f, TeamBattlefieldLaneAnchorY(column) + 0.01f);
                lane.offsetMin = Vector2.zero;
                lane.offsetMax = Vector2.zero;
                lane.GetComponent<Image>().raycastTarget = false;
            }

            var label = AddText(parent, "后排          前排", 24, FontStyle.Bold, MutedTextColor, TextAnchor.UpperCenter);
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(0.08f, 0.93f);
            label.rectTransform.anchorMax = new Vector2(0.92f, 0.99f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildTeamBattlefieldBand(RectTransform parent, string name, float anchorX, Color color)
        {
            var band = CreatePanel(parent, name, color);
            band.anchorMin = new Vector2(anchorX - 0.18f, 0.06f);
            band.anchorMax = new Vector2(anchorX + 0.18f, 0.91f);
            band.offsetMin = Vector2.zero;
            band.offsetMax = Vector2.zero;
            band.GetComponent<Image>().raycastTarget = false;
        }

        private static Vector2 TeamBattlefieldSlotAnchor(string row, int column)
        {
            return new Vector2(row == "Front" ? TeamBattlefieldFrontRowAnchorX : TeamBattlefieldBackRowAnchorX, TeamBattlefieldLaneAnchorY(column));
        }

        private static float TeamBattlefieldLaneAnchorY(int column)
        {
            return column == 1 ? 0.76f : column == 2 ? 0.50f : 0.24f;
        }

        private void BuildTeamFormationSlotPad(RectTransform parent, string row, int column, bool empty)
        {
            var pad = CreatePanel(parent, "FormationSlotPad", empty ? new Color(0.15f, 0.11f, 0.07f, 0.72f) : new Color(0.22f, 0.15f, 0.08f, 0.72f));
            pad.anchorMin = new Vector2(0.12f, 0.03f);
            pad.anchorMax = new Vector2(0.88f, 0.24f);
            pad.offsetMin = Vector2.zero;
            pad.offsetMax = Vector2.zero;
            AddTeamSlotDropTarget(pad, row, column);
            var image = pad.GetComponent<Image>();
            image.sprite = CreateCircleSprite(image.color, new Color(0.36f, 0.24f, 0.11f, empty ? 0.62f : 0.86f));
            image.raycastTarget = true;
        }

        private void BuildTeamEmptyFormationHint(RectTransform parent, string row, int column)
        {
            var hint = CreatePanel(parent, "FormationEmptyHint", new Color(0f, 0f, 0f, 0.16f));
            hint.anchorMin = new Vector2(0.18f, 0.22f);
            hint.anchorMax = new Vector2(0.82f, 0.58f);
            hint.offsetMin = Vector2.zero;
            hint.offsetMax = Vector2.zero;
            AddTeamSlotDropTarget(hint, row, column);
            var text = AddText(hint, "拖入", 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
        }

        private void BuildTeamFormationPawn(RectTransform parent, BattleDisplayUnit unit, CharacterInstance character, string row, int column)
        {
            var pawnRoot = CreateContainer(parent, "TeamFormationPawn");
            Stretch(pawnRoot);
            AddCardButton(pawnRoot, delegate
            {
                if (IsSelectingTeamReplacement())
                {
                    ReplaceDeployedCharacter(character);
                    return;
                }

                ShowCharacterDetail(character);
            });
            AddTeamDragSource(pawnRoot, character.InstanceId);
            AddTeamSlotDropTarget(pawnRoot, row, column);

            var pawn = CreateContainer(pawnRoot, "Pawn");
            pawn.anchorMin = new Vector2(0.05f, 0.02f);
            pawn.anchorMax = new Vector2(0.95f, 0.90f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            if (!BuildSpriteBattlePawn(pawn, unit, TeamBattlefieldSpriteSize, CharacterRosterPawnBottomAnchorY, true))
            {
                BuildPlanePawnShadow(pawn, unit);
                BuildProceduralBattlePawn(pawn, unit);
            }

            BuildPlaneLevelBadge(pawnRoot, unit, 0.16f, 0.15f, 42f, 16);
            var name = AddCompactText(pawnRoot, unit.Name, 22, FontStyle.Bold, QualityIconColor(unit.Quality), TextAnchor.MiddleCenter);
            name.raycastTarget = false;
            name.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            name.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            name.rectTransform.offsetMin = Vector2.zero;
            name.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(name);

            if (IsSelectingTeamReplacement())
            {
                var overlay = CreatePanel(parent, "ReplacementOverlay", new Color(0.98f, 0.76f, 0.18f, 0.34f));
                Stretch(overlay);
                AddOverlayText(overlay, "替换", 28, FontStyle.Bold, BackgroundColor, TextAnchor.MiddleCenter);
                AddCardButton(overlay, delegate { ReplaceDeployedCharacter(character); });
                AddTeamSlotDropTarget(overlay, row, column);
            }
        }

        private RectTransform CreateTeamStandbyScroll(RectTransform parent, string name, int itemCount)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            AddImage(scroll, TransparentColor);

            var viewport = CreatePanel(scrollRect, "Viewport", EmptyCardColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 0.5f);
            content.anchorMax = new Vector2(0f, 0.5f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(
                TeamStandbyCardWidth * itemCount + TeamStandbyCardGap * Math.Max(0, itemCount - 1) + 20f,
                TeamStandbyCardHeight + 28f);

            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 14, 14);
            layout.spacing = TeamStandbyCardGap;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = true;
            scrollComponent.vertical = false;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 34f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.18f;
            return content;
        }

        private void AddTeamDragSource(RectTransform target, string characterInstanceId)
        {
            if (target == null || string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return;
            }

            var trigger = target.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = target.gameObject.AddComponent<EventTrigger>();
            }

            var begin = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            begin.callback.AddListener(delegate(BaseEventData _) { draggingTeamCharacterId = characterInstanceId; });
            trigger.triggers.Add(begin);

            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(delegate(BaseEventData _) { draggingTeamCharacterId = characterInstanceId; });
            trigger.triggers.Add(drag);

            var end = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            end.callback.AddListener(delegate(BaseEventData _) { draggingTeamCharacterId = null; });
            trigger.triggers.Add(end);
        }

        private void AddTeamSlotDropTarget(RectTransform target, string row, int column)
        {
            if (target == null)
            {
                return;
            }

            var trigger = target.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = target.gameObject.AddComponent<EventTrigger>();
            }

            var drop = new EventTrigger.Entry { eventID = EventTriggerType.Drop };
            drop.callback.AddListener(delegate(BaseEventData _) { DropTeamCharacter(row, column); });
            trigger.triggers.Add(drop);
        }

        private void DropTeamCharacter(string row, int column)
        {
            if (string.IsNullOrWhiteSpace(draggingTeamCharacterId))
            {
                return;
            }

            var dragging = FindCharacterByInstanceId(draggingTeamCharacterId);
            if (dragging == null)
            {
                draggingTeamCharacterId = null;
                return;
            }

            var target = FindDeployedCharacter(row, column);
            TeamOperationResult result;
            if (target == null)
            {
                result = dragging.TeamSlot > 0
                    ? runtime.MoveCharacter(dragging.InstanceId, row, column)
                    : runtime.DeployCharacter(dragging.InstanceId, FindAvailableTeamSlot(row, column), row, column);
            }
            else if (target.InstanceId == dragging.InstanceId)
            {
                draggingTeamCharacterId = null;
                return;
            }
            else
            {
                result = dragging.TeamSlot > 0
                    ? runtime.SwapTeamSlot(dragging.InstanceId, target.InstanceId)
                    : runtime.DeployCharacter(dragging.InstanceId, target.TeamSlot, row, column);
            }

            draggingTeamCharacterId = null;
            HandleTeamOperationResult(result);
        }

        private int FindAvailableTeamSlot(string row, int column)
        {
            var preferred = TeamSlotForPosition(row, column);
            if (preferred > 0 && !runtime.State.Characters.Exists(character => character.TeamSlot == preferred))
            {
                return preferred;
            }

            for (var slot = 1; slot <= 5; slot++)
            {
                if (!runtime.State.Characters.Exists(character => character.TeamSlot == slot))
                {
                    return slot;
                }
            }

            return preferred > 0 ? preferred : 1;
        }

        private static int TeamSlotForPosition(string row, int column)
        {
            if (column < 1 || column > 3)
            {
                return 0;
            }

            return row == "Back" ? 3 + column : column;
        }

    }
}
