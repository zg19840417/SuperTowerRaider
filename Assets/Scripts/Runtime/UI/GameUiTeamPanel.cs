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
            tutorialTeamDragSourceRect = null;
            tutorialTeamFrontMiddleTargetRect = null;

            var splitRoot = CreatePanel(parent, "TeamSplitRoot", PanelColor);
            SetLayout(splitRoot, -1f, -1f, 1f, 1f);

            var formationSection = CreateTeamSection(splitRoot, "FormationSection");
            formationSection.anchorMin = new Vector2(0f, 0.5f);
            formationSection.anchorMax = new Vector2(1f, 1f);
            formationSection.offsetMin = new Vector2(0f, 1f);
            formationSection.offsetMax = Vector2.zero;
            BuildTeamPresetTabs(formationSection);
            var board = CreatePanel(formationSection, "FormationBattlefield", new Color(0.075f, 0.052f, 0.034f, 0.96f));
            SetLayout(board, -1f, -1f, 1f, 1f);
            BuildTeamBattlefieldBoard(board);

            var standbySection = CreateTeamSection(splitRoot, "StandbySection");
            standbySection.anchorMin = Vector2.zero;
            standbySection.anchorMax = new Vector2(1f, 0.5f);
            standbySection.offsetMin = Vector2.zero;
            standbySection.offsetMax = new Vector2(0f, -1f);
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

            var standbyBoard = CreateCharacterRosterGrid(standbySection, "TeamStandbyCharacterList");
            foreach (var character in standbyCharacters)
            {
                BuildTeamStandbyCharacterCard(standbyBoard, character);
            }
        }

        private void BuildTeamPresetTabs(RectTransform parent)
        {
            var scroll = new GameObject("TeamPresetTabs", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, TeamPresetTabsHeight, 1f, 0f);
            AddImage(scroll, new Color(0.12f, 0.085f, 0.052f, 0.94f));

            var viewport = CreatePanel(scrollRect, "Viewport", TransparentColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var options = GetTeamPresetOptions();
            var tabs = CreateContainer(viewport, "Content");
            tabs.anchorMin = new Vector2(0f, 0.5f);
            tabs.anchorMax = new Vector2(0f, 0.5f);
            tabs.pivot = new Vector2(0f, 0.5f);
            tabs.anchoredPosition = Vector2.zero;
            tabs.sizeDelta = new Vector2(options.Count * 92f + Math.Max(0, options.Count - 1) * 6f + 16f, TeamPresetTabsHeight);
            var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 6f;
            tabLayout.padding = new RectOffset(8, 8, 5, 5);
            tabLayout.childControlHeight = true;
            tabLayout.childControlWidth = false;
            tabLayout.childForceExpandWidth = false;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = tabs;
            scrollComponent.horizontal = true;
            scrollComponent.vertical = false;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 28f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.18f;

            foreach (var option in options)
            {
                var presetId = option.Item1;
                var selected = selectedTeamPresetId == presetId;
                CreateCompactTextButton(tabs, option.Item2, 92f, 46f, selected ? AccentColor : CardColor, delegate
                {
                    selectedTeamPresetId = presetId;
                    RefreshAll();
                });
            }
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

        private RectTransform CreateTeamSection(RectTransform parent, string name)
        {
            var section = CreatePanel(parent, name, TransparentColor);
            Stretch(section);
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
            var slot = CreatePanel(
                parent,
                row == RuntimeGameRules.RowFront && column == 2 ? "TutorialTeamFrontMiddleTarget" : "FormationSlot",
                TransparentColor);
            if (row == RuntimeGameRules.RowFront && column == 2)
            {
                tutorialTeamFrontMiddleTargetRect = slot;
            }

            var anchor = TeamBattlefieldSlotAnchor(row, column);
            slot.anchorMin = anchor;
            slot.anchorMax = anchor;
            slot.pivot = new Vector2(0.5f, 0.5f);
            slot.sizeDelta = new Vector2(PlaneBattleUnitWidth, PlaneBattleUnitHeight);
            slot.anchoredPosition = new Vector2(0f, PlaneBattleUnitVerticalOffset);
            AddTeamSlotDropTarget(slot, row, column);

            BuildTeamFormationSlotPad(slot, row, column, character == null);
            BuildTeamFormationDropFeedback(slot, row, column, character == null);
            if (character == null)
            {
                BuildTeamEmptyFormationHint(slot, row, column);
                return;
            }

            var unit = BuildCharacterDisplayUnit(character);
            BuildTeamFormationPawn(slot, unit, character, row, column);
        }

        private void BuildTeamStandbyCharacterCard(RectTransform parent, CharacterInstance character)
        {
            var unit = BuildCharacterDisplayUnit(character);
            unit.RosterReferenceText = BuildRoleRosterReferenceText(character);
            var selected = character != null && character.InstanceId == selectedTeamStandbyCharacterId;
            var card = BuildCharacterRosterCard(parent, unit, delegate { SelectTeamStandbyCharacter(character); }, selected);
            if (character.TeamSlot <= 0 && IsCurrentTutorialTeamDragSource(character))
            {
                card.name = "TutorialTeamDragSource";
                tutorialTeamDragSourceRect = card;
            }

            AddTeamDragSource(card, character.InstanceId);
        }

        private bool IsCurrentTutorialTeamDragSource(CharacterInstance character)
        {
            if (character == null || runtime == null || runtime.State == null || activePanel != MainPanel.Team)
            {
                return false;
            }

            var step = ResolveTutorialStep();
            return step > 0
                && GetTutorialAction(step).Kind == TutorialActionKind.MoveCharacterToFrontMiddle
                && character.ModelId == TutorialCharacterModelId(step);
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
            var backRowAnchor = PlaneBattleUnitAnchor(BattleSide.Player, RuntimeGameRules.RowBack, 2);
            var frontRowAnchor = PlaneBattleUnitAnchor(BattleSide.Player, RuntimeGameRules.RowFront, 2);
            BuildTeamBattlefieldBand(parent, "BackRowBand", backRowAnchor.x, new Color(0.18f, 0.13f, 0.08f, 0.54f));
            BuildTeamBattlefieldBand(parent, "FrontRowBand", frontRowAnchor.x, new Color(0.24f, 0.17f, 0.09f, 0.64f));
            for (var column = 1; column <= 3; column++)
            {
                var lane = CreatePanel(parent, "BattlefieldLane", new Color(1f, 0.84f, 0.42f, 0.08f));
                lane.anchorMin = new Vector2(PlaneBattlePlayerSideMinX, TeamBattlefieldLaneAnchorY(column) - 0.01f);
                lane.anchorMax = new Vector2(PlaneBattlePlayerSideMaxX, TeamBattlefieldLaneAnchorY(column) + 0.01f);
                lane.offsetMin = Vector2.zero;
                lane.offsetMax = Vector2.zero;
                lane.GetComponent<Image>().raycastTarget = false;
            }
        }

        private void BuildTeamBattlefieldBand(RectTransform parent, string name, float anchorX, Color color)
        {
            var band = CreatePanel(parent, name, color);
            band.anchorMin = new Vector2(anchorX - 0.16f, 0.06f);
            band.anchorMax = new Vector2(anchorX + 0.16f, 0.86f);
            band.offsetMin = Vector2.zero;
            band.offsetMax = Vector2.zero;
            band.GetComponent<Image>().raycastTarget = false;
        }

        private static Vector2 TeamBattlefieldSlotAnchor(string row, int column)
        {
            return PlaneBattleUnitAnchor(BattleSide.Player, row, column);
        }

        private static float TeamBattlefieldLaneAnchorY(int column)
        {
            return PlaneBattleLaneY(Mathf.Clamp(column, 1, 3) - 1);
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

        private void BuildTeamFormationDropFeedback(RectTransform parent, string row, int column, bool empty)
        {
            var tutorialTarget = IsCurrentTutorialFrontMiddleTarget(row, column);
            var groundLight = CreatePanel(parent, "FormationDropGroundLight", tutorialTarget
                ? new Color(1f, 0.78f, 0.20f, 0.32f)
                : new Color(1f, 0.78f, 0.20f, empty ? 0.18f : 0.10f));
            groundLight.anchorMin = new Vector2(0.20f, 0.06f);
            groundLight.anchorMax = new Vector2(0.80f, 0.20f);
            groundLight.offsetMin = Vector2.zero;
            groundLight.offsetMax = Vector2.zero;
            var groundImage = groundLight.GetComponent<Image>();
            groundImage.sprite = CreateCircleSprite(groundImage.color, new Color(1f, 0.90f, 0.48f, tutorialTarget ? 0.54f : 0.24f));
            groundImage.raycastTarget = false;

            if (!tutorialTarget)
            {
                return;
            }

            var targetGlow = CreatePanel(parent, "TutorialFormationTargetGlow", new Color(1f, 0.86f, 0.30f, 0.14f));
            targetGlow.anchorMin = new Vector2(0.10f, 0.02f);
            targetGlow.anchorMax = new Vector2(0.90f, 0.86f);
            targetGlow.offsetMin = Vector2.zero;
            targetGlow.offsetMax = Vector2.zero;
            var glowImage = targetGlow.GetComponent<Image>();
            glowImage.sprite = CreateCircleBorderSprite(96, 8);
            glowImage.raycastTarget = false;

            var bottomLight = CreatePanel(parent, "TutorialFormationBottomLight", new Color(1f, 0.78f, 0.22f, 0.58f));
            bottomLight.anchorMin = new Vector2(0.18f, 0.02f);
            bottomLight.anchorMax = new Vector2(0.82f, 0.02f);
            bottomLight.pivot = new Vector2(0.5f, 0f);
            bottomLight.offsetMin = new Vector2(0f, 0f);
            bottomLight.offsetMax = new Vector2(0f, 8f);
            bottomLight.GetComponent<Image>().raycastTarget = false;
        }

        private bool IsCurrentTutorialFrontMiddleTarget(string row, int column)
        {
            if (runtime == null || runtime.State == null || activePanel != MainPanel.Team)
            {
                return false;
            }

            var step = ResolveTutorialStep();
            return step > 0
                && GetTutorialAction(step).Kind == TutorialActionKind.MoveCharacterToFrontMiddle
                && row == RuntimeGameRules.RowFront
                && column == 2;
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
            if (IsCurrentTutorialTeamDragSource(character))
            {
                pawnRoot.name = "TutorialTeamDragSource";
                tutorialTeamDragSourceRect = pawnRoot;
            }

            AddTeamDragSource(pawnRoot, character.InstanceId);
            AddTeamSlotDropTarget(pawnRoot, row, column);

            var pawn = CreateContainer(pawnRoot, "Pawn");
            pawn.anchorMin = new Vector2(0.05f, 0.02f);
            pawn.anchorMax = new Vector2(0.95f, 0.90f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            if (!BuildSpriteBattlePawn(pawn, unit, PlaneBattleSpriteSize, CharacterRosterPawnBottomAnchorY, true))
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
            begin.callback.AddListener(delegate(BaseEventData data) { BeginTeamCharacterDrag(characterInstanceId, data as PointerEventData); });
            trigger.triggers.Add(begin);

            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(delegate(BaseEventData data) { UpdateTeamCharacterDrag(characterInstanceId, data as PointerEventData); });
            trigger.triggers.Add(drag);

            var end = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            end.callback.AddListener(delegate(BaseEventData _) { EndTeamCharacterDrag(); });
            trigger.triggers.Add(end);
        }

        private void BeginTeamCharacterDrag(string characterInstanceId, PointerEventData eventData)
        {
            draggingTeamCharacterId = characterInstanceId;
            CreateTeamDragGhost(characterInstanceId, eventData);
        }

        private void UpdateTeamCharacterDrag(string characterInstanceId, PointerEventData eventData)
        {
            if (string.IsNullOrWhiteSpace(draggingTeamCharacterId))
            {
                CreateTeamDragGhost(characterInstanceId, eventData);
            }

            draggingTeamCharacterId = characterInstanceId;
            MoveTeamDragGhost(eventData);
        }

        private void EndTeamCharacterDrag()
        {
            draggingTeamCharacterId = null;
            DestroyTeamDragGhost();
        }

        private void CreateTeamDragGhost(string characterInstanceId, PointerEventData eventData)
        {
            DestroyTeamDragGhost();
            var character = FindCharacterByInstanceId(characterInstanceId);
            if (character == null || contentRoot == null)
            {
                return;
            }

            teamDragGhost = CreateContainer(contentRoot, "TeamDragGhost");
            teamDragGhost.anchorMin = new Vector2(0.5f, 0.5f);
            teamDragGhost.anchorMax = new Vector2(0.5f, 0.5f);
            teamDragGhost.pivot = new Vector2(0.5f, 0.5f);
            teamDragGhost.sizeDelta = new Vector2(PlaneBattleUnitWidth, PlaneBattleUnitHeight);
            teamDragGhost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var unit = BuildCharacterDisplayUnit(character);
            var pawn = CreateContainer(teamDragGhost, "Pawn");
            pawn.anchorMin = new Vector2(0.05f, 0.02f);
            pawn.anchorMax = new Vector2(0.95f, 0.92f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            if (!BuildSpriteBattlePawn(pawn, unit, PlaneBattleSpriteSize, CharacterRosterPawnBottomAnchorY, true))
            {
                BuildPlanePawnShadow(pawn, unit);
                BuildProceduralBattlePawn(pawn, unit);
            }

            teamDragGhost.localScale = Vector3.one * 1.08f;
            MoveTeamDragGhost(eventData);
            teamDragGhost.SetAsLastSibling();
        }

        private void MoveTeamDragGhost(PointerEventData eventData)
        {
            if (teamDragGhost == null || contentRoot == null || eventData == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(contentRoot, eventData.position, eventData.pressEventCamera, out var localPoint))
            {
                teamDragGhost.anchoredPosition = localPoint + new Vector2(0f, 28f);
            }
        }

        private void DestroyTeamDragGhost()
        {
            if (teamDragGhost != null)
            {
                Destroy(teamDragGhost.gameObject);
                teamDragGhost = null;
            }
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
                DestroyTeamDragGhost();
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
                DestroyTeamDragGhost();
                return;
            }
            else
            {
                result = dragging.TeamSlot > 0
                    ? runtime.SwapTeamSlot(dragging.InstanceId, target.InstanceId)
                    : runtime.DeployCharacter(dragging.InstanceId, target.TeamSlot, row, column);
            }

            draggingTeamCharacterId = null;
            DestroyTeamDragGhost();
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
