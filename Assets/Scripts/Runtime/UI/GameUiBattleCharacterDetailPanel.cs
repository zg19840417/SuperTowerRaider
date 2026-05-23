using System;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private bool TryBuildBattleCharacterDetailPanel(RectTransform parent)
        {
            if (parent == null || string.IsNullOrWhiteSpace(selectedBattleDetailUnitId))
            {
                return false;
            }

            var character = FindBattleUnit(selectedBattleDetailUnitId, BattleSide.Player)
                ?? FindBattleUnit(selectedBattleDetailUnitId, BattleSide.Enemy);
            if (character == null)
            {
                selectedBattleDetailUnitId = string.Empty;
                return false;
            }

            BuildBattleCharacterDetailPanel(parent, character);
            return true;
        }

        private void BuildBattleCharacterDetailPanel(RectTransform parent, CharacterInstance character)
        {
            battleCharacterDetailPanel = CreatePanel(parent, "BattleCharacterDetailPanel", PanelColor);
            var layoutElement = battleCharacterDetailPanel.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            battleCharacterDetailPanel.anchorMin = Vector2.zero;
            battleCharacterDetailPanel.anchorMax = Vector2.one;
            battleCharacterDetailPanel.pivot = new Vector2(0.5f, 0.5f);
            battleCharacterDetailPanel.offsetMin = Vector2.zero;
            battleCharacterDetailPanel.offsetMax = Vector2.zero;
            battleCharacterDetailPanel.SetAsLastSibling();

            BuildCharacterSummaryDetailModule(
                battleCharacterDetailPanel,
                character,
                IsCurrentPlayerCharacter(character),
                HideBattleCharacterDetailPanel);
        }

        private void ShowBattleCharacterDetail(BattleDisplayUnit unit)
        {
            if (unit == null)
            {
                return;
            }

            var character = FindBattleUnit(unit.UnitId, unit.Side);
            if (character == null)
            {
                return;
            }

            if (selectedBattleDetailUnitId == unit.UnitId && battleCharacterDetailPanel != null)
            {
                HideBattleCharacterDetailPanel();
                return;
            }

            if (selectedBattleDetailUnitId != unit.UnitId)
            {
                ClearSelectedCharacterDetailInfo();
            }

            selectedBattleDetailUnitId = unit.UnitId;
            towerBottomDefaultContent = ShouldShowTowerBottomWorldMap()
                ? TowerBottomDefaultContent.WorldMap
                : TowerBottomDefaultContent.Empty;
            if (battleStatsPanelVisible)
            {
                battleStatsPanelVisible = false;
                SaveBattleStatsTagPreference(false);
                UpdateBattleStatsTagVisual();
            }

            if (battleStatsPanel != null)
            {
                if (battleStatsRenderCoroutine != null)
                {
                    StopCoroutine(battleStatsRenderCoroutine);
                    battleStatsRenderCoroutine = null;
                }

                Destroy(battleStatsPanel.gameObject);
                battleStatsPanel = null;
            }

            if (battleCharacterDetailPanel != null)
            {
                Destroy(battleCharacterDetailPanel.gameObject);
                battleCharacterDetailPanel = null;
            }

            if (battleStatsPanelHost != null)
            {
                ClearChildren(battleStatsPanelHost);
                BuildBattleCharacterDetailPanel(battleStatsPanelHost, character);
                return;
            }

            RefreshAll();
        }

        private void LearnCharacterSkills(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
                if (character.Level < CharacterSkillService.GetInscriptionSlotUnlockLevel(slot.SlotIndex))
                {
                    slot.Unlocked = false;
                    slot.InscriptionInstanceId = string.Empty;
                    slot.TemplateId = string.Empty;
                }
            }

            SaveGameSilently();
            AddLog("已刷新装备栏位状态", false);
            RefreshAll();
        }

        private void ShowRoleTriTagTip(CharacterInstance character, RectTransform source)
        {
            if (modalLayer == null || character == null || source == null)
            {
                return;
            }

            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "TriTagTipMask", new Color(0f, 0f, 0f, 0.06f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var tip = CreatePanel(modalLayer, "TriTagTip", new Color(0.105f, 0.075f, 0.045f, 0.97f));
            tip.GetComponent<Image>().raycastTarget = false;
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 1f);
            var elementId = ResolveCharacterElement(character);
            var professionId = ResolveCharacterProfession(character);
            var elementDescText = ElementAdvantageDescription(elementId);
            var professionDescText = ProfessionInnateDescription(professionId);
            var tipWidth = 480f;
            var horizontalPadding = 48f;
            var verticalPadding = 28f;
            var rowHeight = 26f;
            var spacing = 4f;
            var descLineSpacing = 1.35f;
            var descWidth = tipWidth - horizontalPadding;
            var elementDescHeight = CalculateWrappedTextHeight(elementDescText, 17, FontStyle.Normal, descLineSpacing, descWidth);
            var professionDescHeight = CalculateWrappedTextHeight(professionDescText, 17, FontStyle.Normal, descLineSpacing, descWidth);
            var contentHeight = verticalPadding + rowHeight * 3f + elementDescHeight + professionDescHeight + spacing * 4f;
            var tipHeight = Mathf.Max(178f, contentHeight);
            tip.sizeDelta = new Vector2(tipWidth, tipHeight);
            tip.anchoredPosition = ResolveRoleTriTagTipPosition(source, tip.sizeDelta);
            var layout = tip.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 14, 14);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            var level = AddText(tip, "等级：" + character.Level, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            level.raycastTarget = false;
            SetLayout(level.rectTransform, -1f, rowHeight, 1f, 0f);
            var element = AddText(tip, "元素：" + ElementDisplayName(elementId), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            element.raycastTarget = false;
            SetLayout(element.rectTransform, -1f, rowHeight, 1f, 0f);
            var elementDesc = AddText(tip, elementDescText, 17, FontStyle.Normal, MutedTextColor, TextAnchor.UpperLeft);
            elementDesc.raycastTarget = false;
            elementDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            elementDesc.verticalOverflow = VerticalWrapMode.Overflow;
            elementDesc.lineSpacing = descLineSpacing;
            SetFixedHeightLayout(elementDesc.rectTransform, elementDescHeight);
            var profession = AddText(tip, "职业：" + ProfessionDisplayName(professionId), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            profession.raycastTarget = false;
            SetLayout(profession.rectTransform, -1f, rowHeight, 1f, 0f);
            var professionDesc = AddText(tip, professionDescText, 17, FontStyle.Normal, MutedTextColor, TextAnchor.UpperLeft);
            professionDesc.raycastTarget = false;
            professionDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            professionDesc.verticalOverflow = VerticalWrapMode.Overflow;
            professionDesc.lineSpacing = descLineSpacing;
            SetFixedHeightLayout(professionDesc.rectTransform, professionDescHeight);
            tip.SetAsLastSibling();
        }

        private static float CalculateWrappedTextHeight(string text, int fontSize, FontStyle fontStyle, float lineSpacing, float width)
        {
            var font = ResolveUiFont();
            if (font == null)
            {
                return 54f;
            }

            var settings = new TextGenerationSettings
            {
                textAnchor = TextAnchor.UpperLeft,
                color = Color.white,
                generationExtents = new Vector2(Mathf.Max(1f, width), 1000f),
                pivot = Vector2.zero,
                richText = false,
                font = font,
                fontSize = fontSize,
                fontStyle = fontStyle,
                verticalOverflow = VerticalWrapMode.Overflow,
                horizontalOverflow = HorizontalWrapMode.Wrap,
                lineSpacing = lineSpacing,
                scaleFactor = 1f,
            };
            var generator = new TextGenerator();
            var height = generator.GetPreferredHeight(text ?? string.Empty, settings);
            return Mathf.Max(24f, Mathf.Ceil(height) + 8f);
        }

        private Vector2 ResolveRoleTriTagTipPosition(RectTransform source, Vector2 tipSize)
        {
            var root = modalLayer == null ? null : modalLayer;
            if (root == null || source == null)
            {
                return new Vector2(0f, 120f);
            }

            var worldCorners = new Vector3[4];
            source.GetWorldCorners(worldCorners);
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldCorners[0]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var localPoint);
            var rootRect = root.rect;
            var x = Mathf.Clamp(localPoint.x - tipSize.x * 0.34f, rootRect.xMin + tipSize.x * 0.5f + 12f, rootRect.xMax - tipSize.x * 0.5f - 12f);
            var statPanelTopY = rootRect.yMin + rootRect.height * 0.35f - 4f;
            var y = Mathf.Clamp(statPanelTopY + tipSize.y + 6f, rootRect.yMin + tipSize.y + 12f, rootRect.yMax - 12f);
            return new Vector2(x, y);
        }

        private static string ElementAdvantageDescription(string element)
        {
            element = NormalizeElement(element);
            var target = element == "Fire" ? "风"
                : element == "Water" ? "火"
                : element == "Wind" ? "水"
                : element == "Light" ? "暗"
                : "光";
            return "攻击" + target + "属性目标：+20%伤害\n受" + target + "属性目标攻击：-20%伤害";
        }

        private string ProfessionInnateDescription(string profession)
        {
            if (profession == "AllRound")
            {
                return Tr("TXT_UI_PROFESSION_DESC_ALLROUND");
            }

            if (profession == "Defense")
            {
                return Tr("TXT_UI_PROFESSION_DESC_DEFENSE");
            }

            if (profession == "Support")
            {
                return Tr("TXT_UI_PROFESSION_DESC_SUPPORT");
            }

            return Tr("TXT_UI_PROFESSION_DESC_ATTACK");
        }

        private void HideBattleCharacterDetailPanel()
        {
            selectedBattleDetailUnitId = string.Empty;
            if (battleCharacterDetailPanel == null)
            {
                return;
            }

            Destroy(battleCharacterDetailPanel.gameObject);
            battleCharacterDetailPanel = null;
            if (battleStatsPanelHost != null && activePanel == MainPanel.Tower)
            {
                towerBottomDefaultContent = EnableMainWorldMap
                    ? TowerBottomDefaultContent.WorldMap
                    : TowerBottomDefaultContent.Empty;
                ClearChildren(battleStatsPanelHost);
                if (ShouldShowTowerBottomWorldMap())
                {
                    var stage = runtime.GetCurrentAutoTowerStage();
                    BuildWorldMapModule(battleStatsPanelHost, stage);
                }

                AddMainSectionFrame(battleStatsPanelHost);
            }
        }

        private void ClearBattleCharacterDetailForBattleTransition()
        {
            selectedBattleDetailUnitId = string.Empty;
            ClearSelectedCharacterDetailInfo();
            if (battleCharacterDetailPanel == null)
            {
                return;
            }

            Destroy(battleCharacterDetailPanel.gameObject);
            battleCharacterDetailPanel = null;
        }

    }
}


