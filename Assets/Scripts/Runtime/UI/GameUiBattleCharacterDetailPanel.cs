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
            battleCharacterDetailPanel = CreateUiSurfacePanel(parent, "BattleCharacterDetailPanel", PanelColor);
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
            SelectRoleTriTagDetail(character);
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
            var keepPlayerDetail = IsSelectedBattleDetailPlayerUnit();
            if (!keepPlayerDetail)
            {
                selectedBattleDetailUnitId = string.Empty;
                ClearSelectedCharacterDetailInfo();
            }

            DestroyBattleCharacterDetailPanelInstance();
        }

        private bool IsSelectedBattleDetailPlayerUnit()
        {
            if (string.IsNullOrWhiteSpace(selectedBattleDetailUnitId))
            {
                return false;
            }

            return selectedBattleDetailUnitId.StartsWith("player:", System.StringComparison.Ordinal);
        }

        private void DestroyBattleCharacterDetailPanelInstance()
        {
            if (battleCharacterDetailPanel == null)
            {
                return;
            }

            Destroy(battleCharacterDetailPanel.gameObject);
            battleCharacterDetailPanel = null;
        }
    }
}


