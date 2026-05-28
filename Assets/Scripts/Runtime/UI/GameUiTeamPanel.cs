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

            var splitRoot = CreateUiSurfacePanel(parent, "TeamSplitRoot", RoleNotebookBoardColor());
            SetLayout(splitRoot, -1f, -1f, 1f, 1f);

            var formationSection = CreateTeamSection(splitRoot, "FormationSection");
            formationSection.anchorMin = new Vector2(0f, 0.5f);
            formationSection.anchorMax = new Vector2(1f, 1f);
            formationSection.offsetMin = new Vector2(0f, 1f);
            formationSection.offsetMax = Vector2.zero;
            BuildTeamPresetTabs(formationSection);
            var board = CreateUiSurfacePanel(formationSection, "FormationBattlefield", new Color(0.114f, 0.102f, 0.090f, 0.98f));
            SetLayout(board, -1f, -1f, 1f, 1f);
            BuildTeamBattlefieldBoard(board);

            var standbySection = CreateTeamSection(splitRoot, "StandbySection");
            standbySection.anchorMin = Vector2.zero;
            standbySection.anchorMax = new Vector2(1f, 0.5f);
            standbySection.offsetMin = Vector2.zero;
            standbySection.offsetMax = new Vector2(0f, -1f);
            AddTeamStandbyHeader(standbySection);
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
            AddImage(scroll, new Color(0.114f, 0.102f, 0.090f, 0.96f));

            var viewport = CreatePanel(scrollRect, "Viewport", TransparentColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var options = GetTeamPresetOptions();
            var tabs = CreateContainer(viewport, "Content");
            tabs.anchorMin = new Vector2(0f, 0.5f);
            tabs.anchorMax = new Vector2(0f, 0.5f);
            tabs.pivot = new Vector2(0f, 0.5f);
            tabs.anchoredPosition = Vector2.zero;
            var tabsWidth = 16f + Math.Max(0, options.Count - 1) * 6f;
            foreach (var option in options)
            {
                tabsWidth += CalculateTeamPresetTabWidth(option.Item2);
            }

            tabs.sizeDelta = new Vector2(tabsWidth, TeamPresetTabsHeight);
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
                var tabWidth = CalculateTeamPresetTabWidth(option.Item2);
                var tab = CreateCompactTextButton(tabs, option.Item2, tabWidth, 46f, selected ? new Color(0.560f, 0.247f, 0.184f, 0.98f) : new Color(0.190f, 0.158f, 0.130f, 0.92f), delegate
                {
                    selectedTeamPresetId = presetId;
                    RefreshAll();
                });
                SetFixedLayout(tab.GetComponent<RectTransform>(), tabWidth, 46f);
                FitTeamPresetTabText(tab);
            }
        }

        private static float CalculateTeamPresetTabWidth(string label)
        {
            var length = string.IsNullOrEmpty(label) ? 0 : label.Length;
            return Mathf.Clamp(70f + length * 20f, 110f, 220f);
        }

        private static void FitTeamPresetTabText(Button tab)
        {
            if (tab == null)
            {
                return;
            }

            var text = tab.GetComponentInChildren<Text>();
            if (text == null)
            {
                return;
            }

            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(4f, 2f);
            text.rectTransform.offsetMax = new Vector2(-4f, -2f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 20;
        }

        private List<Tuple<string, string>> GetTeamPresetOptions()
        {
            var options = new List<Tuple<string, string>>
            {
                new Tuple<string, string>("team_main", "主线"),
            };

            if (runtime != null && runtime.Store != null && runtime.Store.AutoTowerDefinitions != null)
            {
                foreach (var tower in runtime.Store.AutoTowerDefinitions)
                {
                    if (tower == null || string.IsNullOrWhiteSpace(tower.TeamPresetId))
                    {
                        continue;
                    }

                    options.Add(new Tuple<string, string>(tower.TeamPresetId, Tr(tower.NameTextId)));
                }
            }

            return options;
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
            AddLog(result.Success ? "已保存玩法队伍" : "保存失败：" + FormatTeamReason(result.Reason));
            if (result.Success)
            {
                SaveGameSilently();
            }

            RefreshAll();
        }

        private void ClearSelectedTeamPreset()
        {
            var result = runtime.ClearTeamPreset(selectedTeamPresetId);
            AddLog(result.Success ? "已解除玩法队伍" : "解除失败：" + FormatTeamReason(result.Reason));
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
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return section;
        }

        private void AddTeamStandbyHeader(RectTransform parent)
        {
            var header = CreateUiSurfacePanel(parent, "TeamStandbyHeader", new Color(0.145f, 0.125f, 0.106f, 0.74f));
            SetLayout(header, -1f, TeamSectionHeaderHeight, 1f, 0f);

            var accent = CreatePanel(header, "TeamStandbyHeaderAccent", new Color(0.560f, 0.247f, 0.184f, 0.84f));
            SetUiIgnoreLayout(accent);
            accent.anchorMin = new Vector2(0f, 0.14f);
            accent.anchorMax = new Vector2(0f, 0.86f);
            accent.pivot = new Vector2(0f, 0.5f);
            accent.offsetMin = new Vector2(8f, 0f);
            accent.offsetMax = new Vector2(12f, 0f);
            accent.GetComponent<Image>().raycastTarget = false;

            var label = AddCompactText(header, "待选角色", 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            Stretch(label.rectTransform);
            SetOffset(label.rectTransform, 22f, 0f, -12f, 0f);
            label.raycastTarget = false;
            AddTextOutline(label);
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
            BuildTeamBattlefieldFrame(parent);
            var backRowAnchor = PlaneBattleUnitAnchor(BattleSide.Player, RuntimeGameRules.RowBack, 2);
            var frontRowAnchor = PlaneBattleUnitAnchor(BattleSide.Player, RuntimeGameRules.RowFront, 2);
            BuildTeamBattlefieldBand(parent, "BackRowBand", backRowAnchor.x, new Color(0.145f, 0.125f, 0.106f, 0.58f));
            BuildTeamBattlefieldBand(parent, "FrontRowBand", frontRowAnchor.x, new Color(0.190f, 0.158f, 0.130f, 0.64f));
            for (var column = 1; column <= 3; column++)
            {
                var lane = CreatePanel(parent, "BattlefieldLane", new Color(0.835f, 0.604f, 0.208f, 0.07f));
                lane.anchorMin = new Vector2(PlaneBattlePlayerSideMinX, TeamBattlefieldLaneAnchorY(column) - 0.01f);
                lane.anchorMax = new Vector2(PlaneBattlePlayerSideMaxX, TeamBattlefieldLaneAnchorY(column) + 0.01f);
                lane.offsetMin = Vector2.zero;
                lane.offsetMax = Vector2.zero;
                lane.GetComponent<Image>().raycastTarget = false;
            }
        }

        private void BuildTeamBattlefieldFrame(RectTransform parent)
        {
            var frame = CreatePanel(parent, "TeamBattlefieldIronFrame", new Color(0.025f, 0.020f, 0.014f, 0.26f));
            Stretch(frame);
            SetOffset(frame, 8f, 8f, -8f, -8f);
            var image = frame.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var topRule = CreatePanel(parent, "TeamBattlefieldTopRule", new Color(0.460f, 0.380f, 0.290f, 0.38f));
            topRule.anchorMin = new Vector2(0.08f, 0.88f);
            topRule.anchorMax = new Vector2(0.92f, 0.88f);
            topRule.offsetMin = new Vector2(0f, 0f);
            topRule.offsetMax = new Vector2(0f, 3f);
            topRule.GetComponent<Image>().raycastTarget = false;

            var bottomRule = CreatePanel(parent, "TeamBattlefieldBottomRule", new Color(0.460f, 0.380f, 0.290f, 0.24f));
            bottomRule.anchorMin = new Vector2(0.08f, 0.05f);
            bottomRule.anchorMax = new Vector2(0.92f, 0.05f);
            bottomRule.offsetMin = new Vector2(0f, 0f);
            bottomRule.offsetMax = new Vector2(0f, 2f);
            bottomRule.GetComponent<Image>().raycastTarget = false;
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
            var pad = CreatePanel(parent, "FormationSlotPad", empty ? new Color(0.145f, 0.125f, 0.106f, 0.76f) : new Color(0.245f, 0.204f, 0.168f, 0.78f));
            pad.anchorMin = new Vector2(0.12f, 0.03f);
            pad.anchorMax = new Vector2(0.88f, 0.24f);
            pad.offsetMin = Vector2.zero;
            pad.offsetMax = Vector2.zero;
            AddTeamSlotDropTarget(pad, row, column);
            var image = pad.GetComponent<Image>();
            image.sprite = CreateCircleSprite(image.color, new Color(0.460f, 0.380f, 0.290f, empty ? 0.48f : 0.74f));
            image.raycastTarget = true;
        }

        private void BuildTeamFormationDropFeedback(RectTransform parent, string row, int column, bool empty)
        {
            var tutorialTarget = IsCurrentTutorialFrontMiddleTarget(row, column);
            var groundLight = CreatePanel(parent, "FormationDropGroundLight", tutorialTarget
                ? new Color(0.835f, 0.604f, 0.208f, 0.34f)
                : new Color(0.720f, 0.338f, 0.245f, empty ? 0.16f : 0.10f));
            groundLight.anchorMin = new Vector2(0.20f, 0.06f);
            groundLight.anchorMax = new Vector2(0.80f, 0.20f);
            groundLight.offsetMin = Vector2.zero;
            groundLight.offsetMax = Vector2.zero;
            var groundImage = groundLight.GetComponent<Image>();
            groundImage.sprite = CreateCircleSprite(groundImage.color, new Color(0.835f, 0.604f, 0.208f, tutorialTarget ? 0.54f : 0.20f));
            groundImage.raycastTarget = false;

            if (!tutorialTarget)
            {
                return;
            }

            var targetGlow = CreatePanel(parent, "TutorialFormationTargetGlow", new Color(0.835f, 0.604f, 0.208f, 0.16f));
            targetGlow.anchorMin = new Vector2(0.10f, 0.02f);
            targetGlow.anchorMax = new Vector2(0.90f, 0.86f);
            targetGlow.offsetMin = Vector2.zero;
            targetGlow.offsetMax = Vector2.zero;
            var glowImage = targetGlow.GetComponent<Image>();
            glowImage.sprite = CreateCircleBorderSprite(96, 8);
            glowImage.raycastTarget = false;

            var bottomLight = CreatePanel(parent, "TutorialFormationBottomLight", new Color(0.835f, 0.604f, 0.208f, 0.58f));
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
            var hint = CreatePanel(parent, "FormationEmptyHint", new Color(0.145f, 0.125f, 0.106f, 0.78f));
            hint.anchorMin = new Vector2(0.18f, 0.20f);
            hint.anchorMax = new Vector2(0.82f, 0.62f);
            hint.offsetMin = Vector2.zero;
            hint.offsetMax = Vector2.zero;
            AddTeamSlotDropTarget(hint, row, column);
            var image = hint.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;

            var plus = CreatePanel(hint, "FormationEmptyPlus", new Color(0.720f, 0.650f, 0.520f, 0.42f));
            plus.anchorMin = new Vector2(0.50f, 0.50f);
            plus.anchorMax = new Vector2(0.50f, 0.50f);
            plus.pivot = new Vector2(0.5f, 0.5f);
            plus.sizeDelta = new Vector2(26f, 4f);
            plus.anchoredPosition = new Vector2(0f, 8f);
            plus.GetComponent<Image>().raycastTarget = false;

            var plusVertical = CreatePanel(hint, "FormationEmptyPlusVertical", new Color(0.720f, 0.650f, 0.520f, 0.42f));
            plusVertical.anchorMin = new Vector2(0.50f, 0.50f);
            plusVertical.anchorMax = new Vector2(0.50f, 0.50f);
            plusVertical.pivot = new Vector2(0.5f, 0.5f);
            plusVertical.sizeDelta = new Vector2(4f, 26f);
            plusVertical.anchoredPosition = new Vector2(0f, 8f);
            plusVertical.GetComponent<Image>().raycastTarget = false;

            var text = AddText(hint, "拖入", 18, FontStyle.Bold, MutedTextColor, TextAnchor.LowerCenter);
            Stretch(text.rectTransform);
            SetOffset(text.rectTransform, 0f, 2f, 0f, -2f);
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
                var overlay = CreatePanel(parent, "ReplacementOverlay", new Color(0.720f, 0.338f, 0.245f, 0.34f));
                Stretch(overlay);
                AddOverlayText(overlay, "替换", 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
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
