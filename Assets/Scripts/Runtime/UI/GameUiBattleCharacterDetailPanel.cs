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
            AddLog("已刷新印记槽状态", false);
            RefreshAll();
        }

        private void ShowRoleTriTagTip(CharacterInstance character, RectTransform source)
        {
            if (modalLayer == null || character == null || source == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);
            var mask = CreatePanel(modalLayer, "TriTagTipMask", new Color(0f, 0f, 0f, 0.06f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var tip = CreatePanel(modalLayer, "TriTagTip", new Color(0.105f, 0.075f, 0.045f, 0.97f));
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 1f);
            tip.sizeDelta = new Vector2(480f, 178f);
            tip.anchoredPosition = ResolveRoleTriTagTipPosition(source, tip.sizeDelta);
            tip.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var layout = tip.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 8, 8);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var level = AddText(tip, "等级：" + character.Level, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(level.rectTransform, -1f, 22f, 1f, 0f);
            var elementId = ResolveCharacterElement(character);
            var element = AddText(tip, "元素：" + ElementDisplayName(elementId), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(element.rectTransform, -1f, 22f, 1f, 0f);
            var elementDesc = AddText(tip, ElementAdvantageDescription(elementId), 17, FontStyle.Normal, MutedTextColor, TextAnchor.UpperLeft);
            elementDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            elementDesc.verticalOverflow = VerticalWrapMode.Truncate;
            elementDesc.lineSpacing = 1.02f;
            SetLayout(elementDesc.rectTransform, -1f, 34f, 1f, 0f);
            var professionId = ResolveCharacterProfession(character);
            var profession = AddText(tip, "职业：" + ProfessionDisplayName(professionId), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(profession.rectTransform, -1f, 22f, 1f, 0f);
            var professionDesc = AddText(tip, ProfessionInnateDescription(professionId), 17, FontStyle.Normal, MutedTextColor, TextAnchor.UpperLeft);
            professionDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            professionDesc.verticalOverflow = VerticalWrapMode.Truncate;
            professionDesc.lineSpacing = 1.02f;
            SetLayout(professionDesc.rectTransform, -1f, 26f, 1f, 0f);
            tip.SetAsLastSibling();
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
            return "攻击" + target + "属性目标：+30%伤害\n受" + target + "属性目标攻击：-30%伤害";
        }

        private static string ProfessionInnateDescription(string profession)
        {
            if (profession == "AllRound")
            {
                return "拥有攻击、辅助和坦克定位规则";
            }

            if (profession == "Defense")
            {
                return "坦克定位，更容易被敌人攻击";
            }

            if (profession == "Support")
            {
                return "效果命中+15%";
            }

            return "暴击几率+15%";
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
        }

    }
}


