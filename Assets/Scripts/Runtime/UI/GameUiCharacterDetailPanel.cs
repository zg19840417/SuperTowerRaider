using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private CharacterInstance ResolveSelectedRoleCharacter(List<CharacterInstance> characters)
        {
            if (characters == null || characters.Count == 0)
            {
                selectedRoleCharacterId = string.Empty;
                return null;
            }

            if (!string.IsNullOrWhiteSpace(selectedRoleCharacterId))
            {
                foreach (var character in characters)
                {
                    if (character != null && character.InstanceId == selectedRoleCharacterId)
                    {
                        return character;
                    }
                }
            }

            selectedRoleCharacterId = characters[0].InstanceId;
            return characters[0];
        }

        private void SelectRoleCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            CaptureRoleRosterScrollPosition();
            selectedRoleCharacterId = character.InstanceId;
            ClearSelectedCharacterDetailInfo();
            RefreshAll();
        }

        private void CaptureRoleRosterScrollPosition()
        {
            if (roleRosterScrollRect == null)
            {
                return;
            }

            roleRosterScrollPosition = Mathf.Clamp01(roleRosterScrollRect.verticalNormalizedPosition);
        }

        private void BuildRoleSelectedPanel(RectTransform parent, CharacterInstance character)
        {
            var panel = CreatePanel(parent, "RoleSelectedPanel", PanelColor);
            Stretch(panel);
            BuildCharacterSummaryDetailModule(panel, character, true, null);
        }

        private void BuildCharacterSummaryDetailModule(
            RectTransform panel,
            CharacterInstance character,
            bool showActions,
            UnityEngine.Events.UnityAction closeAction)
        {
            if (character == null)
            {
                AddText(panel, "暂无角色", 34, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                return;
            }

            var left = CreateContainer(panel, "CharacterBaseInfoHost");
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.5f, 1f);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-3f, 0f);
            BuildCharacterBaseInfoModule(left, character, showActions);

            var right = CreatePanel(panel, "CharacterPagedModule", CardColor);
            right.anchorMin = new Vector2(0.5f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(3f, 0f);
            right.offsetMax = Vector2.zero;
            BuildCharacterPagedModule(right, character, showActions, closeAction);
        }

        private void BuildCharacterBaseInfoModule(RectTransform parent, CharacterInstance character, bool showActions)
        {
            var unit = BuildCharacterDisplayUnit(character);
            var bodyColor = CodexCardBodyColor(unit);
            var panel = CreatePanel(parent, "CharacterBaseInfoModule", bodyColor);
            Stretch(panel);
            ApplyBattleCardShape(panel, bodyColor);
            BuildCharacterBaseInfoElementFrame(panel, unit);
            if (!string.IsNullOrWhiteSpace(selectedCharacterDetailInfoKind))
            {
                BuildCharacterDetailInfoOverlay(panel, character, showActions);
                ApplyCharacterBaseInfoTextOutline(panel);
                return;
            }

            BuildCharacterBaseHeader(panel, character);
            BuildCharacterBasePortrait(panel, character);
            BuildCharacterBaseScore(panel, character);
            BuildCharacterBaseStats(panel, character);
            ApplyCharacterBaseInfoTextOutline(panel);
        }

        private void BuildCharacterBaseInfoElementFrame(RectTransform parent, BattleDisplayUnit unit)
        {
            var quality = QualityIconColor(unit.Quality);
            var glowColor = quality;
            glowColor.a = 0.26f;
            var glow = CreatePanel(parent, "CharacterBaseElementGlow", glowColor);
            Stretch(glow);
            SetOffset(glow, 1f, 1f, -1f, -1f);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.raycastTarget = false;

            var borderColor = quality;
            borderColor.a = 0.92f;
            var border = CreatePanel(parent, "CharacterBaseElementBorder", borderColor);
            Stretch(border);
            SetOffset(border, 3f, 3f, -3f, -3f);
            var borderImage = border.GetComponent<Image>();
            borderImage.sprite = GetBattleCardBorderSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.raycastTarget = false;

            var inner = CreatePanel(parent, "CharacterBaseInnerRim", new Color(0.02f, 0.014f, 0.01f, 0.72f));
            Stretch(inner);
            SetOffset(inner, 5f, 5f, -5f, -5f);
            var innerImage = inner.GetComponent<Image>();
            innerImage.sprite = GetBattleCardInnerBorderSprite();
            innerImage.type = Image.Type.Sliced;
            innerImage.raycastTarget = false;
        }

        private static void ApplyCharacterBaseInfoTextOutline(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var texts = parent.GetComponentsInChildren<Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                ApplyCharacterBaseInfoTextOutline(texts[i]);
            }
        }

        private static void ApplyCharacterBaseInfoTextOutline(Text text)
        {
            if (text == null)
            {
                return;
            }

            ApplyUiTextStyle(text, UiTextStyle.StatLabel, UiTextSurface.ElementDark);
        }

        private void BuildCharacterBaseHeader(RectTransform parent, CharacterInstance character)
        {
            var row = CreateContainer(parent, "CharacterBaseHeader");
            row.anchorMin = new Vector2(0f, 0.872f);
            row.anchorMax = new Vector2(1f, 1f);
            row.offsetMin = new Vector2(28f, 0f);
            row.offsetMax = new Vector2(-28f, -6f);

            var title = AddStyledCompactText(row, FullCharacterName(character), 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.ElementDark);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = new Vector2(-74f, 0f);

            BuildRoleTriTag(row, character, 66f, 66f);

            var divider = CreatePanel(parent, "CharacterBaseHeaderDivider", AccentColor);
            divider.anchorMin = new Vector2(0f, 0.872f);
            divider.anchorMax = new Vector2(1f, 0.872f);
            divider.pivot = new Vector2(0.5f, 1f);
            divider.offsetMin = new Vector2(28f, -1f);
            divider.offsetMax = new Vector2(-28f, 1f);
        }

        private void BuildRoleTriTag(RectTransform parent, CharacterInstance character, float width, float height)
        {
            var tag = CreateContainer(parent, "RoleTriTag");
            tag.anchorMin = new Vector2(1f, 0.5f);
            tag.anchorMax = new Vector2(1f, 0.5f);
            tag.pivot = new Vector2(1f, 0.5f);
            tag.sizeDelta = new Vector2(width, height);
            tag.anchoredPosition = Vector2.zero;
            var hitArea = tag.gameObject.AddComponent<Image>();
            hitArea.color = TransparentColor;
            hitArea.raycastTarget = true;
            var unit = BuildCharacterDisplayUnit(character);
            var badgeSize = Math.Min(width, height);
            BuildRoleLevelBadge(tag, unit, new Vector2(0.5f, 0.5f), badgeSize, Mathf.RoundToInt(badgeSize * 0.36f));
            AddCardButton(tag, delegate { ShowRoleTriTagTip(character, tag); });
        }

        private void BuildCharacterBaseScore(RectTransform parent, CharacterInstance character)
        {
            var score = AddStyledCompactText(parent, "评分 " + Mathf.RoundToInt(CalculateDisplayedRatingScore(character)), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleRight, UiTextStyle.EmphasisValue, UiTextSurface.ElementDark);
            score.rectTransform.anchorMin = new Vector2(1f, 0.872f);
            score.rectTransform.anchorMax = new Vector2(1f, 0.872f);
            score.rectTransform.pivot = new Vector2(1f, 1f);
            score.rectTransform.sizeDelta = new Vector2(250f, 42f);
            score.rectTransform.anchoredPosition = new Vector2(-28f, -6f);
            score.transform.SetAsLastSibling();
        }

        private void BuildCharacterBasePortrait(RectTransform parent, CharacterInstance character)
        {
            var frame = CreateContainer(parent, "CharacterBasePortraitFrame");
            frame.anchorMin = new Vector2(0f, 0.35f);
            frame.anchorMax = new Vector2(1f, 0.852f);
            frame.offsetMin = new Vector2(10f, 0f);
            frame.offsetMax = new Vector2(-10f, 0f);

            var pawn = CreateContainer(frame, "CharacterBasePortraitPawn");
            pawn.anchorMin = new Vector2(0.5f, 0.5f);
            pawn.anchorMax = new Vector2(0.5f, 0.5f);
            pawn.pivot = new Vector2(0.5f, 0.5f);
            pawn.sizeDelta = new Vector2(420f, 420f);
            pawn.anchoredPosition = new Vector2(0f, -8f);
            var unit = BuildCharacterDisplayUnit(character);
            if (!BuildSpriteBattlePawn(pawn, unit, 420f, 0f, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }
        }

        private void BuildCharacterBaseStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var levelOnly = CalculateDisplayedLevelOnlyStats(character);
            var showBonus = character == null || string.IsNullOrWhiteSpace(character.EnemyType);
            var baseStats = showBonus ? levelOnly : finalStats;
            var list = CreatePanel(parent, "CharacterBaseStats", CharacterDetailStatsPanelColor());
            list.anchorMin = new Vector2(0f, 0.005f);
            list.anchorMax = new Vector2(1f, 0.35f);
            list.offsetMin = new Vector2(10f, 2f);
            list.offsetMax = new Vector2(-10f, -4f);
            var listImage = list.GetComponent<Image>();
            listImage.sprite = GetBattleCardShapeSprite();
            listImage.type = Image.Type.Sliced;
            BuildCharacterBaseStatLine(list, 0, "生命", baseStats.Hp.ToString(), showBonus ? FormatStatBonus(finalStats.Hp - levelOnly.Hp) : string.Empty);
            BuildCharacterBaseStatLine(list, 1, "攻击", baseStats.Atk.ToString(), showBonus ? FormatStatBonus(finalStats.Atk - levelOnly.Atk) : string.Empty);
            BuildCharacterBaseStatLine(list, 2, "速度", baseStats.Spd.ToString(), showBonus ? FormatStatBonus(finalStats.Spd - levelOnly.Spd) : string.Empty);
            BuildCharacterBaseDualStatLine(
                list,
                3,
                "暴击几率",
                finalStats.CritRate + "%",
                IsFinalPercentStatCapped("CritRate", finalStats.CritRate),
                "效果命中",
                finalStats.Accuracy + "%",
                IsFinalPercentStatCapped("Accuracy", finalStats.Accuracy));
            BuildCharacterBaseDualStatLine(
                list,
                4,
                "暴击伤害",
                finalStats.CritDamage + "%",
                IsFinalPercentStatCapped("CritDamage", finalStats.CritDamage),
                "效果抵抗",
                finalStats.Resistance + "%",
                IsFinalPercentStatCapped("Resistance", finalStats.Resistance));
        }

        private static Color CharacterDetailStatsPanelColor()
        {
            return new Color(0.18f, 0.135f, 0.095f, 0.86f);
        }

        private void BuildCharacterBaseStatLine(RectTransform parent, int rowIndex, string label, string value, string bonus)
        {
            var row = CreateContainer(parent, "CharacterBaseStatLine");
            PositionCharacterBaseStatRow(row, rowIndex);

            BuildCharacterBaseStatCell(row, label, 0.02f, 0.30f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, value, 0.30f, 0.49f, 27, TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterBaseStatCell(row, bonus, 0.55f, 0.78f, 27, new Color(0.65f, 1f, 0.32f, 1f), TextAnchor.MiddleLeft, UiTextStyle.StatBonus);
        }

        private static string FormatStatBonus(int value)
        {
            return (value >= 0 ? "+" : "") + value;
        }

        private void BuildCharacterBaseDualStatLine(RectTransform parent, int rowIndex, string leftLabel, string leftValue, bool leftCapped, string rightLabel, string rightValue, bool rightCapped)
        {
            var row = CreateContainer(parent, "CharacterBaseDualStatLine");
            PositionCharacterBaseStatRow(row, rowIndex);

            BuildCharacterBaseStatCell(row, leftLabel, 0.02f, 0.30f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, leftValue, 0.30f, 0.49f, 27, leftCapped ? StatCapTextColor() : TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterBaseStatCell(row, rightLabel, 0.55f, 0.84f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, rightValue, 0.84f, 0.98f, 27, rightCapped ? StatCapTextColor() : TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
        }

        private bool IsFinalPercentStatCapped(string stat, int value)
        {
            return value >= ResolveFinalPercentStatMax(stat);
        }

        private int ResolveFinalPercentStatMax(string stat)
        {
            var id = "CharacterStatMax" + stat;
            return runtime != null && runtime.Store != null && runtime.Store.TryGetConfigInt(id, out var max) && max > 0
                ? max
                : stat == "CritDamage" ? 999 : 100;
        }

        private static Color StatCapTextColor()
        {
            return new Color(1f, 0.24f, 0.16f, 1f);
        }

        private Text BuildCharacterBaseStatCell(RectTransform parent, string text, float minX, float maxX, int fontSize, Color color, TextAnchor alignment, UiTextStyle style)
        {
            var cell = AddStyledCompactText(parent, text, fontSize, FontStyle.Bold, color, alignment, style, UiTextSurface.ElementDark);
            cell.horizontalOverflow = HorizontalWrapMode.Overflow;
            cell.verticalOverflow = VerticalWrapMode.Overflow;
            cell.rectTransform.anchorMin = new Vector2(minX, 0f);
            cell.rectTransform.anchorMax = new Vector2(maxX, 1f);
            cell.rectTransform.offsetMin = Vector2.zero;
            cell.rectTransform.offsetMax = Vector2.zero;
            return cell;
        }

        private static void PositionCharacterBaseStatRow(RectTransform row, int rowIndex)
        {
            const float rowCount = 5f;
            var rowHeight = 1f / rowCount;
            row.anchorMin = new Vector2(0f, 1f - (rowIndex + 1f) * rowHeight);
            row.anchorMax = new Vector2(1f, 1f - rowIndex * rowHeight);
            row.pivot = new Vector2(0.5f, 0.5f);
            row.offsetMin = new Vector2(18f, 2f);
            row.offsetMax = new Vector2(-18f, -2f);
        }

        private void BuildCharacterDetailInfoOverlay(RectTransform parent, CharacterInstance character, bool showActions)
        {
            var overlay = CreatePanel(parent, "CharacterDetailInfoOverlay", new Color(0.13f, 0.095f, 0.055f, 1f));
            Stretch(overlay);

            var titleFontSize = selectedCharacterDetailInfoKind == "CharacterSkill" ? 26 : 22;
            var title = AddText(overlay, ResolveSelectedCharacterDetailTitle(character), titleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.offsetMin = new Vector2(12f, -46f);
            title.rectTransform.offsetMax = new Vector2(-12f, -8f);

            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                BuildCharacterSkillDetailOverlayBody(overlay, character);
                return;
            }

            var desc = AddText(overlay, ResolveSelectedCharacterDetailDescription(character), 16, FontStyle.Normal, TextColor, TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.lineSpacing = 1.18f;
            desc.rectTransform.anchorMin = new Vector2(0f, 0f);
            desc.rectTransform.anchorMax = new Vector2(1f, 1f);
            desc.rectTransform.offsetMin = new Vector2(14f, 14f);
            desc.rectTransform.offsetMax = new Vector2(-14f, -54f);
        }

        private void BuildCharacterSkillDetailOverlayBody(RectTransform overlay, CharacterInstance character)
        {
            if (character == null || string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
            {
                return;
            }

            var body = CreateDetailScrollContent(overlay, "SkillDetailBody");
            var scroll = body.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                var scrollRect = scroll.GetComponent<RectTransform>();
                scrollRect.anchorMin = new Vector2(0f, 0f);
                scrollRect.anchorMax = new Vector2(1f, 1f);
                scrollRect.offsetMin = new Vector2(14f, 14f);
                scrollRect.offsetMax = new Vector2(-14f, -54f);
                scroll.verticalScrollbar = null;
                scroll.horizontalScrollbar = null;
            }

            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var cap = Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, selectedCharacterDetailSkillIndex));
            var level = Mathf.Clamp(character.GetSkillLevel(selectedCharacterDetailInfoId), 0, cap);
            if (!runtime.Store.SkillById.TryGetValue(selectedCharacterDetailInfoId, out var skill))
            {
                return;
            }

            BuildSkillLevelOneInfoModule(body, skill, level, selectedCharacterDetailSkillIndex);
            BuildSkillLevelChangeBlocks(body, skill, level, selectedCharacterDetailSkillIndex);
            BuildSkillEffectDescriptionModule(body, skill, GetSkillDisplayMaxLevel(skill, selectedCharacterDetailSkillIndex));
        }

        private void AddSkillDetailParagraph(RectTransform parent, string text, Color color)
        {
            AddSkillDetailParagraph(parent, text, color, 26f);
        }

        private Text AddSkillDetailParagraph(RectTransform parent, string text, Color color, float height)
        {
            var label = AddText(parent, ColorizeSkillAttributeKeywords(text), 16, FontStyle.Normal, color, TextAnchor.UpperLeft);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.32f;
            SetFixedHeightLayout(label.rectTransform, height);
            return label;
        }

        private static float EstimateSkillDetailTextHeight(string text, float minHeight, float maxHeight)
        {
            var plain = StripRichText(text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(plain))
            {
                return minHeight;
            }

            var explicitLines = plain.Split('\n').Length;
            var estimatedWrappedLines = Math.Max(1, Mathf.CeilToInt(plain.Length / 11f));
            var lineCount = Math.Max(explicitLines, estimatedWrappedLines);
            return Mathf.Clamp(12f + lineCount * 28f, minHeight, maxHeight);
        }

        private void BuildSkillLevelOneInfoModule(RectTransform parent, SkillRecord skill, int level, int skillIndex)
        {
            if (parent == null || skill == null)
            {
                return;
            }

            var previewLevel = Mathf.Clamp(level <= 0 ? 1 : level, 1, GetSkillDisplayMaxLevel(skill, skillIndex));
            var semanticText = ColorizeSkillEffectNames(BuildCurrentStructuredSkillDescription(skill, previewLevel), skill).Trim();
            var formulaText = BuildSkillFormulaDescription(skill, previewLevel, true).Trim();
            var applicationText = BuildSkillEffectApplicationSummary(skill, previewLevel);
            var currentDesc = BuildOrderedSkillCurrentDescription(formulaText, semanticText, applicationText);

            var descHeight = EstimateSkillDetailTextHeight(currentDesc, 48f, 96f);
            var headerHeight = 30f;
            var moduleSpacing = 12f;
            var moduleVerticalPadding = 8f;
            var moduleHeight = headerHeight + moduleSpacing + descHeight + moduleVerticalPadding * 2f;

            var module = CreateContainer(parent, "SkillLevelOneInfoModule");
            SetFixedHeightLayout(module, moduleHeight);
            var layout = module.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, Mathf.RoundToInt(moduleVerticalPadding), Mathf.RoundToInt(moduleVerticalPadding));
            layout.spacing = moduleSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            BuildSkillCurrentLevelHeader(module, level, skillIndex, skill.SkillCategory == "Active", ResolveSkillCooldown(skill, previewLevel));
            Text descLabel = null;
            if (!string.IsNullOrWhiteSpace(currentDesc))
            {
                descLabel = AddSkillDetailParagraph(module, currentDesc, TextColor, descHeight);
            }

            if (descLabel != null)
            {
                descHeight = ResolveSkillDetailTextHeight(descLabel, descHeight, 48f);
                SetFixedHeightLayout(descLabel.rectTransform, descHeight);
                SetFixedHeightLayout(module, headerHeight + moduleSpacing + descHeight + moduleVerticalPadding * 2f);
            }
        }

        private static string BuildOrderedSkillCurrentDescription(string formulaText, string semanticText, string applicationText)
        {
            var parts = new List<string>();
            var hasFormula = !string.IsNullOrWhiteSpace(formulaText);
            if (hasFormula)
            {
                parts.Add(formulaText.Trim().TrimEnd('。'));
            }

            if (!string.IsNullOrWhiteSpace(semanticText))
            {
                parts.Add(semanticText.Trim().TrimEnd('。'));
            }

            if (!string.IsNullOrWhiteSpace(applicationText))
            {
                parts.Add(applicationText.Trim().TrimEnd('。'));
            }

            if (parts.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(hasFormula ? "，" : "，", parts) + "。";
        }

        private void BuildSkillEffectDescriptionModule(RectTransform parent, SkillRecord skill, int skillLevel)
        {
            if (parent == null || skill == null)
            {
                return;
            }

            var effectText = BuildSkillEffectDescription(skill, skillLevel);
            if (string.IsNullOrWhiteSpace(effectText))
            {
                return;
            }

            var effectHeight = EstimateSkillDetailTextHeight(effectText, 42f, 104f);
            var module = CreateContainer(parent, "SkillEffectDescriptionModule");
            SetFixedHeightLayout(module, effectHeight + 18f);
            var layout = module.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var effectLabel = AddSkillDetailParagraph(module, effectText, TextColor, effectHeight);
            effectHeight = ResolveSkillDetailTextHeight(effectLabel, effectHeight, 42f);
            SetFixedHeightLayout(effectLabel.rectTransform, effectHeight);
            SetFixedHeightLayout(module, effectHeight + 18f);
        }

        private static float ResolveSkillDetailTextHeight(Text label, float fallbackHeight, float minHeight)
        {
            if (label == null)
            {
                return Mathf.Max(minHeight, fallbackHeight);
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(label.rectTransform);
            var width = label.rectTransform.rect.width;
            if (width <= 1f && label.rectTransform.parent is RectTransform parent)
            {
                width = Mathf.Max(1f, parent.rect.width - 2f);
            }

            var preferred = label.preferredHeight;
            if (width > 1f)
            {
                var settings = label.GetGenerationSettings(new Vector2(width, 0f));
                preferred = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text ?? string.Empty, settings) / label.pixelsPerUnit;
            }

            return Mathf.Max(minHeight, fallbackHeight, preferred + 6f);
        }

        private static string StripRichText(string text)
        {
            return GameUiTextRules.StripRichText(text);
        }

        private void BuildSkillCurrentLevelHeader(RectTransform parent, int level, int skillIndex, bool isActive, int cooldown)
        {
            var leftText = level <= 0
                ? "角色" + CharacterSkillService.GetSkillUnlockLevel(skillIndex) + "级时解锁"
                : "等级：" + level;
            var rightText = isActive ? (cooldown > 0 ? "冷却 " + cooldown + " 回合" : "无冷却") : string.Empty;
            AddSkillSplitHeaderLine(parent, leftText, level <= 0 ? LockedTextColor() : AccentColor, rightText, new Color(0.4f, 0.85f, 0.47f, 1f), 28f);
        }

        private void AddSkillSplitHeaderLine(RectTransform parent, string leftText, Color leftColor, string rightText, Color rightColor, float height)
        {
            var row = CreateContainer(parent, "SkillHeaderLine");
            SetFixedHeightLayout(row, height);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var left = AddText(row, leftText ?? string.Empty, 16, FontStyle.Bold, leftColor, TextAnchor.MiddleLeft);
            left.horizontalOverflow = HorizontalWrapMode.Overflow;
            left.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(left.rectTransform, -1f, height, 1f, 0f);

            var right = AddText(row, rightText ?? string.Empty, 16, FontStyle.Bold, rightColor, TextAnchor.MiddleRight);
            right.horizontalOverflow = HorizontalWrapMode.Overflow;
            right.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(right.rectTransform, 112f, height, 0f, 0f);
        }

        private static Color LockedTextColor()
        {
            return new Color(0.56f, 0.51f, 0.41f, 1f);
        }

        private static string FormatSignedValue(int value, string suffix)
        {
            return GameUiTextRules.FormatSignedValue(value, suffix);
        }

        private void BuildRoleSelectedPortrait(RectTransform parent, CharacterInstance character)
        {
            var preview = CreatePanel(parent, "RoleSelectedPortrait", EmptyCardColor);
            SetLayout(preview, 380f, -1f, 0f, 1f);

            var glow = CreateContainer(preview, "PortraitGlow");
            glow.anchorMin = new Vector2(0.5f, 0.46f);
            glow.anchorMax = new Vector2(0.5f, 0.46f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(300f, 220f);
            var glowImage = glow.gameObject.AddComponent<Image>();
            glowImage.sprite = GetPlanePawnShadowSprite();
            var elementColor = ElementIconColor(ResolveCharacterElement(character));
            glowImage.color = new Color(elementColor.r, elementColor.g, elementColor.b, 0.22f);
            glowImage.raycastTarget = false;

            var pawn = CreateContainer(preview, "RolePortraitPawn");
            Stretch(pawn);
            pawn.offsetMin = new Vector2(0f, 24f);
            pawn.offsetMax = new Vector2(0f, -16f);
            var unit = BuildCharacterDisplayUnit(character);
            if (!BuildSpriteBattlePawn(pawn, unit, 430f, 0.02f, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }
        }

        private void BuildRoleSelectedHeader(RectTransform parent, CharacterInstance character)
        {
            var header = CreateContainer(parent, "RoleSelectedHeader");
            SetLayout(header, -1f, 62f, 1f, 0f);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var title = AddText(header, FullCharacterName(character), 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(title.rectTransform, -1f, 58f, 1f, 0f);
        }

        private void BuildRoleSelectedMeta(RectTransform parent, CharacterInstance character)
        {
            var row = CreatePanel(parent, "RoleSelectedMeta", EmptyCardColor);
            SetLayout(row, -1f, 72f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            AddIconImage(row, ElementIconKey(ResolveCharacterElement(character)), 44f);
            AddIconImage(row, ProfessionIconKey(ResolveCharacterProfession(character)), 44f);
            var text = AddText(
                row,
                character.Quality + "  Lv." + character.Level + "  " + ElementDisplayName(ResolveCharacterElement(character)) + " / " + ProfessionDisplayName(ResolveCharacterProfession(character)),
                27,
                FontStyle.Bold,
                TextColor,
                TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 56f, 1f, 0f);
        }

        private void BuildRoleSelectedStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var table = CreatePanel(parent, "RoleSelectedStats", EmptyCardColor);
            SetLayout(table, -1f, 168f, 1f, 0f);
            var grid = table.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.cellSize = new Vector2(286f, 64f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            BuildRoleSummaryCell(table, "生命", finalStats.Hp.ToString(), "stat_hp");
            BuildRoleSummaryCell(table, "攻击", finalStats.Atk.ToString(), "stat_atk");
            BuildRoleSummaryCell(table, "速度", finalStats.Spd.ToString(), "stat_spd");
            BuildRoleSummaryCell(table, "评分", Mathf.RoundToInt(character.RatingScore).ToString(), "fusion");
        }

        private void BuildRoleSummaryCell(RectTransform parent, string label, string value, string iconKey)
        {
            var cell = CreatePanel(parent, "RoleSummaryCell", CardColor);
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            AddIconImage(cell, iconKey, 38f);
            var text = AddText(cell, label + "  " + value, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 48f, 1f, 0f);
        }

        private void BuildRoleSelectedActions(
            RectTransform parent,
            CharacterInstance character,
            bool showActions,
            UnityEngine.Events.UnityAction closeAction)
        {
            var actions = CreateContainer(parent, "RoleSelectedActions");
            SetLayout(actions, -1f, 84f, 1f, 0f);
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;

            CreateCompactTextButton(actions, "详情", 104f, 72f, EmptyCardColor, delegate { ShowCharacterDetail(character); });
            if (!showActions)
            {
                if (closeAction != null)
                {
                    CreateCompactTextButton(actions, "关闭", 104f, 72f, CardColor, closeAction);
                }

                return;
            }

            CreateCompactTextButton(actions, GetTrainingButtonLabel(character), 154f, 72f, AccentColor, delegate { TrainRoleCharacter(character); });
            CreateCompactTextButton(actions, "图鉴", 104f, 72f, CardColor, ShowCodexModal);
        }

        private void BuildCharacterPagedModule(RectTransform parent, CharacterInstance character, bool showActions, UnityEngine.Events.UnityAction closeAction)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var content = CreatePanel(parent, "CharacterDetailGridContent", EmptyCardColor);
            SetLayout(content, -1f, -1f, 1f, 1f);
            BuildCharacterSkillSkillPanel(content, character, showActions);

            BuildCharacterDetailBottomBar(parent, character, showActions, closeAction);
        }

        private void BuildCharacterDetailBottomBar(RectTransform parent, CharacterInstance character, bool showActions, UnityEngine.Events.UnityAction closeAction)
        {
            var actions = CreateContainer(parent, "CharacterDetailActions");
            SetLayout(actions, -1f, 84f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.padding = new RectOffset(0, 0, 8, 0);
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;

            var upgradeLabel = showActions ? GetDetailLevelButtonLabel(character) : "关闭";
            var upgradeAction = showActions
                ? new UnityEngine.Events.UnityAction(delegate { TrainRoleCharacter(character); })
                : closeAction;
            if (upgradeAction == null)
            {
                upgradeAction = delegate { };
            }

            if (!showActions)
            {
                var close = CreateCompactTextButton(actions, "关闭", -1f, 50f, EmptyCardColor, upgradeAction);
                ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
                SetLayout(close.GetComponent<RectTransform>(), -1f, 76f, 1f, 0f);
                return;
            }

            var learn = CreateCompactTextButton(actions, "铭刻印记", -1f, 50f, CardColor, delegate
            {
                ShowSkillCultivationPanel(character, -1);
            });
            ApplyDetailActionButtonFrame(learn.GetComponent<RectTransform>());
            SetLayout(learn.GetComponent<RectTransform>(), -1f, 76f, 1f, 0f);
            var upgrade = CreateCompactTextButton(actions, upgradeLabel, -1f, 50f, showActions ? AccentColor : EmptyCardColor, upgradeAction);
            ApplyDetailActionButtonFrame(upgrade.GetComponent<RectTransform>());
            SetLayout(upgrade.GetComponent<RectTransform>(), -1f, 76f, 1f, 0f);
        }

        private string GetDetailLevelButtonLabel(CharacterInstance character)
        {
            var label = GetTrainingButtonLabel(character);
            if (label.StartsWith("升级 ", StringComparison.Ordinal))
            {
                return "提升等级";
            }

            return "提升等级";
        }

        private RectTransform CreateDetailScrollContent(RectTransform parent, string name)
        {
            var scrollObject = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
            scrollObject.transform.SetParent(parent, false);
            var scrollRect = scrollObject.GetComponent<RectTransform>();
            Stretch(scrollRect);

            var viewport = CreatePanel(scrollRect, name + "Viewport", Color.white);
            Stretch(viewport);
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            var mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var content = CreateContainer(viewport, name + "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        private void BuildCharacterSkillSkillPanel(RectTransform parent, CharacterInstance character, bool allowCultivation)
        {
            var grid = parent.gameObject.AddComponent<SkillSkillGridLayout>();
            grid.MinTitleHeight = 24f;
            grid.CellSpacing = 5f;
            grid.CellScale = 0.95f;
            grid.padding = new RectOffset(0, 0, 0, 0);
            var showInscriptionSlots = character == null || string.IsNullOrWhiteSpace(character.EnemyType);
            grid.IncludeInscription = showInscriptionSlots;

            AddCharacterSkillSectionTitle(parent, "技能");
            for (var i = 0; i < 3; i++)
            {
                var skillId = character.SkillIds != null && i < character.SkillIds.Length ? character.SkillIds[i] : string.Empty;
                BuildCharacterSkillIconCell(parent, character, skillId, i);
            }

            if (showInscriptionSlots)
            {
                AddCharacterSkillSectionTitle(parent, "印记");
                BuildCharacterInscriptionTab(parent, character, allowCultivation);
            }
        }

        private void AddCharacterSkillSectionTitle(RectTransform parent, string label)
        {
            var bar = CreatePanel(parent, "CharacterSkillSectionTitle", new Color(0.15f, 0.105f, 0.055f, 0.96f));
            var title = AddCompactText(bar, label, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);
            title.raycastTarget = false;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);
        }

        private RectTransform CreateDetailGridRow(RectTransform parent, string name)
        {
            var row = CreateContainer(parent, name);
            SetLayout(row, -1f, -1f, 1f, 1f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        private void ApplyDetailGridCellStyle(RectTransform cell)
        {
            var image = cell.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = GetBattleCardShapeSprite();
                image.type = Image.Type.Sliced;
            }

            SetLayout(cell, -1f, -1f, 1f, 1f);
        }

        private void ApplyDetailActionButtonFrame(RectTransform buttonRect)
        {
            var image = buttonRect.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = GetBattleCardShapeSprite();
                image.type = Image.Type.Sliced;
            }

            var outline = buttonRect.gameObject.GetComponent<Outline>();
            if (outline == null)
            {
                outline = buttonRect.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(0.08f, 0.055f, 0.03f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private void BuildCharacterSkillIconCell(RectTransform parent, CharacterInstance character, string skillId, int index)
        {
            var card = CreatePanel(parent, "SkillCell", selectedCharacterDetailInfoKind == "CharacterSkill" && selectedCharacterDetailSkillIndex == index ? AccentColor : CardColor);
            ApplyDetailGridCellStyle(card);
            AddCardButton(card, delegate
            {
                SelectCharacterSkillDetail(skillId, index);
            });

            var cap = character == null ? 0 : Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, index));
            var level = character == null || string.IsNullOrWhiteSpace(skillId) ? 0 : Mathf.Clamp(character.GetSkillLevel(skillId), 0, cap);
            var icon = AddDetailGridCellIcon(card, ResolveSkillIconKey(skillId));
            if (icon != null && level <= 0)
            {
                icon.color = new Color(0.36f, 0.36f, 0.36f, 0.62f);
            }

            if (level > 0)
            {
                AddSkillNameLevelStrip(card, skillId, level);
            }
        }

        private void AddSkillNameLevelStrip(RectTransform parent, string skillId, int level)
        {
            if (parent == null || string.IsNullOrWhiteSpace(skillId) || level <= 0)
            {
                return;
            }

            var strip = CreatePanel(parent, "SkillNameLevelStrip", new Color(0.035f, 0.025f, 0.018f, 0.76f));
            strip.anchorMin = new Vector2(0f, 0f);
            strip.anchorMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0.5f, 0f);
            strip.offsetMin = new Vector2(5f, 5f);
            strip.offsetMax = new Vector2(-5f, 31f);
            strip.GetComponent<Image>().raycastTarget = false;

            var label = BuildSkillNameLevelLabel(skillId, level);
            var fontSize = ResolveSkillNameLevelFontSize(label);
            var text = AddCompactText(strip, label, fontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = fontSize;
            AddTextOutline(text);
        }

        private void BuildCharacterInscriptionTab(RectTransform parent, CharacterInstance character, bool allowCultivation)
        {
            character.EnsureInscriptionSlots();
            var nextLockedSlotIndex = FindNextLockedInscriptionSlotIndex(character);
            for (var i = 1; i <= 9; i++)
            {
                BuildInscriptionSlot(parent, character, i, allowCultivation, i == nextLockedSlotIndex);
            }
        }

        private static void ApplyInscriptionPreviewGridLayout(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<DetailSquareGridLayout>();
            layout.Columns = 3;
            layout.Rows = 3;
            layout.Spacing = 5f;
            layout.padding = new RectOffset(0, 0, 0, 0);
        }

        private static int FindNextLockedInscriptionSlotIndex(CharacterInstance character)
        {
            if (character == null)
            {
                return -1;
            }

            for (var i = 1; i <= 9; i++)
            {
                if (character.Level < CharacterSkillService.GetInscriptionSlotUnlockLevel(i))
                {
                    return i;
                }
            }

            return -1;
        }

        private void BuildInscriptionSlot(RectTransform parent, CharacterInstance character, int slotIndex, bool allowCultivation, bool showLockedHint)
        {
            var state = FindInscriptionSlot(character, slotIndex);
            var slotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slotIndex);
            if (state != null)
            {
                state.SlotType = slotType;
            }

            var unlockLevel = CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex);
            var levelReady = character.Level >= unlockLevel;
            var activated = state != null && state.Unlocked && levelReady;
            var selected = selectedCharacterDetailInfoKind == "Inscription" && selectedCharacterDetailSkillIndex == slotIndex;
            var hiddenLockedSlot = !levelReady && !showLockedHint;
            var slot = CreatePanel(parent, "InscriptionSlot", hiddenLockedSlot ? TransparentColor : selected ? AccentColor : ResolveInscriptionSlotBackgroundColor(slotType, levelReady, activated));
            ApplyDetailGridCellStyle(slot);
            if (!hiddenLockedSlot)
            {
                ApplyInscriptionSlotTypeFrame(slot, slotType, selected, levelReady);
            }

            var inscriptionBookId = FindInscriptionId(character, slotIndex);
            if (!hiddenLockedSlot)
            {
                AddCardButton(slot, delegate
                {
                    SelectCharacterSkillDetail(character, slotIndex, activated);
                });
            }

            if (!levelReady)
            {
                if (!showLockedHint)
                {
                    return;
                }

                var unlockText = AddCompactText(slot, unlockLevel + "级\n解锁", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                unlockText.horizontalOverflow = HorizontalWrapMode.Wrap;
                unlockText.verticalOverflow = VerticalWrapMode.Overflow;
                Stretch(unlockText.rectTransform);
                unlockText.rectTransform.offsetMin = new Vector2(6f, 6f);
                unlockText.rectTransform.offsetMax = new Vector2(-6f, -6f);
                AddTextOutline(unlockText);
                return;
            }

            if (!activated)
            {
                var autoText = AddCompactText(slot, "等级\n解锁", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                autoText.horizontalOverflow = HorizontalWrapMode.Wrap;
                autoText.verticalOverflow = VerticalWrapMode.Overflow;
                Stretch(autoText.rectTransform);
                autoText.rectTransform.offsetMin = new Vector2(6f, 6f);
                autoText.rectTransform.offsetMax = new Vector2(-6f, -6f);
                AddTextOutline(autoText);
                return;
            }

            if (string.IsNullOrWhiteSpace(inscriptionBookId))
            {
                return;
            }

            AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(inscriptionBookId));
        }

        private static Color ResolveInscriptionSlotBackgroundColor(string slotType, bool levelReady, bool activated)
        {
            var color = ResolveInscriptionSlotTypeColor(slotType);
            var alpha = activated ? 0.30f : levelReady ? 0.22f : 0.10f;
            return new Color(
                0.055f + color.r * alpha,
                0.043f + color.g * alpha,
                0.032f + color.b * alpha,
                1f);
        }

        private void ApplyInscriptionSlotTypeFrame(RectTransform slot, string slotType, bool selected, bool levelReady)
        {
            var frame = CreatePanel(slot, "InscriptionSlotTypeFrame", TransparentColor);
            Stretch(frame);
            frame.offsetMin = new Vector2(3f, 3f);
            frame.offsetMax = new Vector2(-3f, -3f);
            var image = frame.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            var typeColor = ResolveInscriptionSlotTypeColor(slotType);
            image.color = selected ? AccentColor : new Color(typeColor.r, typeColor.g, typeColor.b, levelReady ? 0.92f : 0.42f);
            image.raycastTarget = false;
        }

        private static Color ResolveInscriptionSlotTypeColor(string slotType)
        {
            switch (slotType)
            {
                case "Attack":
                    return new Color(0.88f, 0.28f, 0.18f, 1f);
                case "Defense":
                    return new Color(0.22f, 0.58f, 0.95f, 1f);
                case "Support":
                    return new Color(0.25f, 0.82f, 0.36f, 1f);
                case "Universal":
                    return new Color(0.95f, 0.72f, 0.22f, 1f);
                default:
                    return new Color(0.62f, 0.52f, 0.38f, 1f);
            }
        }

        private Image AddDetailGridCellIcon(RectTransform parent, string iconKey)
        {
            return AddDetailGridCellIcon(parent, iconKey, 8f);
        }

        private Image AddDetailGridCellIcon(RectTransform parent, string iconKey, float inset)
        {
            if (parent == null)
            {
                return null;
            }

            var imageObject = new GameObject(iconKey + "DetailIcon", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            var rect = imageObject.GetComponent<RectTransform>();
            Stretch(rect);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            var image = imageObject.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }
            else
            {
                image.color = AccentColor;
            }

            image.raycastTarget = false;
            return image;
        }

        private static int GetInscriptionUnlockLevel(int slotIndex)
        {
            switch (slotIndex)
            {
                case 1: return 5;
                case 2: return 15;
                case 3: return 25;
                case 4: return 35;
                case 5: return 45;
                case 6: return 55;
                case 7: return 65;
                case 8: return 75;
                default: return 85;
            }
        }

        private static string FindInscriptionId(CharacterInstance character, int slotIndex)
        {
            if (character == null)
            {
                return string.Empty;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                {
                    return slot.InscriptionBookId ?? string.Empty;
                }
            }

            return string.Empty;
        }

        private static InscriptionSlotState FindInscriptionSlot(CharacterInstance character, int slotIndex)
        {
            if (character == null)
            {
                return null;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                {
                    return slot;
                }
            }

            return null;
        }

        private void SelectCharacterSkillDetail(string skillId, int SkillIndex)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill" && selectedCharacterDetailSkillIndex == SkillIndex)
            {
                ClearSelectedCharacterDetailInfo();
                RefreshAll();
                return;
            }

            selectedCharacterDetailInfoKind = "CharacterSkill";
            selectedCharacterDetailInfoId = skillId ?? string.Empty;
            selectedCharacterDetailSkillIndex = SkillIndex;
            RefreshAll();
        }

        private void SelectCharacterSkillDetail(CharacterInstance character, int slotIndex, bool unlocked)
        {
            if (selectedCharacterDetailInfoKind == "Inscription" && selectedCharacterDetailSkillIndex == slotIndex)
            {
                ClearSelectedCharacterDetailInfo();
                RefreshAll();
                return;
            }

            selectedCharacterDetailInfoKind = "Inscription";
            selectedCharacterDetailSkillIndex = slotIndex;
            selectedCharacterDetailInfoId = string.Empty;
            if (character != null)
            {
                selectedCharacterDetailInfoId = FindInscriptionId(character, slotIndex);
            }

            if (!unlocked)
            {
                selectedCharacterDetailInfoId = string.Empty;
            }

            RefreshAll();
        }

        private void ClearSelectedCharacterDetailInfo()
        {
            selectedCharacterDetailInfoKind = string.Empty;
            selectedCharacterDetailInfoId = string.Empty;
            selectedCharacterDetailSkillIndex = -1;
        }

        private string ResolveSelectedCharacterDetailTitle(CharacterInstance character)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                return FormatSkillTitleWithType(selectedCharacterDetailInfoId);
            }

            if (selectedCharacterDetailInfoKind == "Inscription")
            {
                if (string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
                {
                    return "印记槽 " + selectedCharacterDetailSkillIndex;
                }

                return FormatInscriptionBookName(selectedCharacterDetailInfoId);
            }

            return FullCharacterName(character);
        }

        private string ResolveSelectedCharacterDetailDescription(CharacterInstance character)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                var cap = Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, selectedCharacterDetailSkillIndex));
                var level = Mathf.Clamp(character.GetSkillLevel(selectedCharacterDetailInfoId), 0, cap);
                if (level <= 0)
                {
                    return "角色" + CharacterSkillService.GetSkillUnlockLevel(selectedCharacterDetailSkillIndex) + "级时解锁\n\n" + GetSkillDetailBody(selectedCharacterDetailInfoId, 0, selectedCharacterDetailSkillIndex);
                }

                return "等级：" + level + "\n\n" + GetSkillDetailBody(selectedCharacterDetailInfoId, level, selectedCharacterDetailSkillIndex);
            }

            if (selectedCharacterDetailInfoKind == "Inscription")
            {
                if (string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
                {
                    var slot = FindInscriptionSlot(character, selectedCharacterDetailSkillIndex);
                    var unlockLevel = CharacterSkillService.GetInscriptionSlotUnlockLevel(selectedCharacterDetailSkillIndex);
                    var levelReady = character.Level >= unlockLevel;
                    if (slot != null && slot.Unlocked && levelReady)
                    {
                        return "当前槽位尚未铭刻印记。";
                    }

                    if (!levelReady)
                    {
                        return "角色" + unlockLevel + "级时解锁。";
                    }

                    return "角色达到" + unlockLevel + "级后自动解锁。";
                }

                return FormatInscriptionSlotDetail(character, selectedCharacterDetailSkillIndex);
            }

            return string.Empty;
        }

        private string FormatSkillTitleWithType(string skillId)
        {
            if (runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                return FormatSkillTypeTag(skill) + " " + GetSkillName(skillId);
            }

            return GetSkillName(skillId);
        }

        private static string FormatSkillTypeTag(SkillRecord skill)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            return skill.SkillCategory == "Active" ? "<color=#F0B13A>[主动]</color>" : "<color=#AFA38B>[被动]</color>";
        }

        private void ShowLearnSkillPlaceholder(CharacterInstance character)
        {
            ShowSkillCultivationPanel(character, -1);
        }

        private void ShowSkillCultivationPanel(CharacterInstance character, int slotIndex)
        {
            if (modalLayer == null || character == null)
            {
                return;
            }

            if (selectedSkillCultivationCharacterId != character.InstanceId || selectedSkillCultivationSlotIndex != slotIndex)
            {
                selectedSkillCultivationBookId = string.Empty;
            }

            selectedSkillCultivationCharacterId = character.InstanceId;
            selectedSkillCultivationSlotIndex = slotIndex;
            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);
            var mask = CreatePanel(modalLayer, "InscriptionWriteMask", new Color(0f, 0f, 0f, 0.50f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var bagSlotSize = CalculateReferenceInscriptionBookBagSlotSize();
            var writeGridWidth = CalculateInscriptionBookWriteGridWidth(bagSlotSize);
            var panelWidth = writeGridWidth + 48f;
            var panel = CreatePanel(modalLayer, "InscriptionWritePanel", PanelColor);
            panel.anchorMin = new Vector2(0.5f, 0.15f);
            panel.anchorMax = new Vector2(0.5f, 0.85f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.offsetMin = new Vector2(panelWidth * -0.5f, 0f);
            panel.offsetMax = new Vector2(panelWidth * 0.5f, 0f);

            var titleArea = CreatePanel(panel, "InscriptionWriteTitleArea", EmptyCardColor);
            titleArea.anchorMin = new Vector2(0f, 1f);
            titleArea.anchorMax = new Vector2(1f, 1f);
            titleArea.pivot = new Vector2(0.5f, 1f);
            titleArea.offsetMin = new Vector2(14f, -72f);
            titleArea.offsetMax = new Vector2(-14f, -12f);
            BuildInscriptionWriteTitle(titleArea);

            var topArea = CreatePanel(panel, "InscriptionWriteTopArea", EmptyCardColor);
            topArea.anchorMin = new Vector2(0f, 1f);
            topArea.anchorMax = new Vector2(1f, 1f);
            topArea.pivot = new Vector2(0.5f, 1f);
            topArea.offsetMin = new Vector2(14f, -392f);
            topArea.offsetMax = new Vector2(-14f, -84f);
            BuildInscriptionWriteTopArea(topArea, character);

            var tabsArea = CreateContainer(panel, "InscriptionWriteTabsArea");
            tabsArea.anchorMin = new Vector2(0f, 0f);
            tabsArea.anchorMax = new Vector2(1f, 0f);
            tabsArea.pivot = new Vector2(0.5f, 0f);
            tabsArea.offsetMin = new Vector2(14f, 110f);
            tabsArea.offsetMax = new Vector2(-14f, 166f);
            BuildInscriptionBookTabs(tabsArea);

            var bagArea = CreatePanel(panel, "InscriptionWriteBagArea", EmptyCardColor);
            bagArea.anchorMin = new Vector2(0f, 0f);
            bagArea.anchorMax = new Vector2(1f, 1f);
            bagArea.anchorMin = new Vector2(0.5f, 0f);
            bagArea.anchorMax = new Vector2(0.5f, 1f);
            bagArea.pivot = new Vector2(0.5f, 0.5f);
            bagArea.offsetMin = new Vector2(writeGridWidth * -0.5f, 190f);
            bagArea.offsetMax = new Vector2(writeGridWidth * 0.5f, -408f);
            BuildInscriptionBookTabList(bagArea, character, bagSlotSize);

            var footerArea = CreatePanel(panel, "InscriptionWriteFooterArea", EmptyCardColor);
            footerArea.anchorMin = new Vector2(0f, 0f);
            footerArea.anchorMax = new Vector2(1f, 0f);
            footerArea.pivot = new Vector2(0.5f, 0f);
            footerArea.offsetMin = new Vector2(14f, 12f);
            footerArea.offsetMax = new Vector2(-14f, 104f);
            BuildInscriptionWriteFooter(footerArea, character);

            if (pendingInscriptionAnimationResult != null && pendingInscriptionAnimationResult.Success)
            {
                StartCoroutine(PlayInscriptionWriteResultAnimation(panel, pendingInscriptionAnimationResult));
                pendingInscriptionAnimationResult = null;
            }
        }

        private void BuildAutoGrowthSection(RectTransform parent, CharacterInstance character)
        {
            var panel = CreatePanel(parent, "AutoGrowthSection", EmptyCardColor);
            SetLayout(panel, -1f, 96f, 1f, 0f);
            var text = AddText(panel, "技能等级与印记槽随角色等级自动提升", 26, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        private void BuildSkillGrowthButton(RectTransform parent, CharacterInstance character, int skillIndex)
        {
            var skillId = character.SkillIds != null && skillIndex < character.SkillIds.Length ? character.SkillIds[skillIndex] : string.Empty;
            var level = string.IsNullOrWhiteSpace(skillId) ? 0 : character.GetSkillLevel(skillId);
            var cap = CharacterSkillService.GetSkillLevelCap(character.Level, skillIndex);
            var label = "技" + (skillIndex + 1) + " Lv." + level + "/" + cap + "\n自动";
            var button = CreateCompactTextButton(parent, label, -1f, 58f, EmptyCardColor, delegate { });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildInscriptionSlotGrowthButton(RectTransform parent, CharacterInstance character, int slotIndex)
        {
            var slot = FindInscriptionSlot(character, slotIndex);
            var levelReady = character.Level >= CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex);
            var unlocked = slot != null && slot.Unlocked;
            var label = "槽" + slotIndex;
            if (unlocked)
            {
                label += "\n已激活";
            }
            else if (!levelReady)
            {
                label += "\n" + CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex) + "级";
            }
            else
            {
                label += "\n自动";
            }

            var button = CreateCompactTextButton(parent, label, -1f, 58f, EmptyCardColor, delegate { });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildSkillRerollSection(RectTransform parent)
        {
            var panel = CreatePanel(parent, "SkillRerollSection", EmptyCardColor);
            SetLayout(panel, -1f, 112f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 12, 12);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var text = AddText(panel, "洗炼\n重新生成该角色技能", 26, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetLayout(text.rectTransform, -1f, 84f, 1f, 0f);
            var button = CreateCompactTextButton(panel, "洗炼", 112f, 72f, CardColor, delegate
            {
                AddLog("洗炼逻辑后续接入");
            });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildInscriptionBookWriteSection(RectTransform parent, CharacterInstance character)
        {
            var panel = CreatePanel(parent, "InscriptionBookWriteSection", EmptyCardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = AddText(panel, "选择印记书", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(header.rectTransform, -1f, 34f, 1f, 0f);

            BuildSelectedInscriptionBookPreview(panel, character);

            var listHost = CreatePanel(panel, "InscriptionBookWriteListHost", PanelColor);
            SetLayout(listHost, -1f, -1f, 1f, 1f);
            var list = CreateDetailScrollContent(listHost, "InscriptionBookWriteList");
            var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.padding = new RectOffset(0, 0, 0, 0);
            listLayout.spacing = 8f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = false;

            var books = runtime.State.InscriptionBookBag ?? new List<InscriptionBookStack>();
            if (books.Count == 0)
            {
                var empty = AddText(list, "当前没有可用印记书", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                SetLayout(empty.rectTransform, -1f, 80f, 1f, 0f);
                return;
            }

            foreach (var book in books)
            {
                BuildInscriptionBookWriteRow(list, book, character);
            }
        }

        private void BuildSelectedInscriptionBookPreview(RectTransform parent, CharacterInstance character)
        {
            var preview = CreatePanel(parent, "SelectedInscriptionBookPreview", CardColor);
            SetLayout(preview, -1f, 64f, 1f, 0f);
            var layout = preview.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var selectedName = string.IsNullOrWhiteSpace(selectedSkillCultivationBookId)
                ? "未选择"
                : FormatInscriptionBookName(selectedSkillCultivationBookId);
            var selectedText = AddText(preview, selectedName, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            selectedText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(selectedText.rectTransform, -1f, 46f, 1f, 0f);

            var landingText = AddText(preview, FormatInscriptionLandingSlots(character, selectedSkillCultivationBookId), 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleRight);
            landingText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(landingText.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildInscriptionBookWriteRow(RectTransform parent, InscriptionBookStack book, CharacterInstance character)
        {
            var selected = book != null && book.InscriptionBookId == selectedSkillCultivationBookId;
            var canLand = GetInscriptionLandingSlotIndexes(character, book == null ? string.Empty : book.InscriptionBookId).Count > 0;
            var row = CreatePanel(parent, "InscriptionBookWriteRow", selected ? AccentColor : canLand ? CardColor : EmptyCardColor);
            SetLayout(row, -1f, 72f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            AddCardButton(row, delegate
            {
                selectedSkillCultivationBookId = book == null ? string.Empty : book.InscriptionBookId;
                RefreshSkillCultivationPanel();
            });

            var qualityId = ResolveInscriptionBookQualityId(book);
            var icon = CreatePanel(row, "InscriptionBookIcon", book == null ? CardColor : QualityColor(qualityId));
            SetLayout(icon, 54f, 54f, 0f, 0f);
            AddText(icon, "书", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            var countText = book != null && book.Count > 1 ? " x" + book.Count : string.Empty;
            var suffix = selected ? "  已选" : canLand ? string.Empty : "  无可落槽";
            var text = AddText(row, FormatInscriptionBookName(book) + countText + "  " + FormatInscriptionBookEffect(book) + suffix, 24, FontStyle.Bold, canLand ? TextColor : MutedTextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 54f, 1f, 0f);
        }

        private void BuildSkillCultivationActions(RectTransform parent)
        {
            var actions = CreateContainer(parent, "SkillCultivationActions");
            SetLayout(actions, -1f, 66f, 1f, 0f);
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            var write = CreateCompactTextButton(actions, "铭刻选中印记", -1f, 58f, string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor, delegate
            {
                if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
                {
                    AddLog("请先选择印记书");
                    return;
                }

                var result = runtime.UseInscriptionBook(selectedSkillCultivationBookId, selectedSkillCultivationCharacterId);
                AddLog(result.Success ? "印记已铭刻" : result.Reason);
                if (result.Success)
                {
                    selectedSkillCultivationBookId = string.Empty;
                    SaveGameSilently();
                    RefreshAll();
                    RefreshSkillCultivationPanel();
                }
            });
            ApplyDetailActionButtonFrame(write.GetComponent<RectTransform>());

            var close = CreateCompactTextButton(actions, "关闭", -1f, 58f, CardColor, HideDetailModal);
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private void BuildInscriptionWriteTitle(RectTransform parent)
        {
            var titlePlate = CreatePanel(parent, "InscriptionWriteTitlePlate", new Color(0.105f, 0.073f, 0.035f, 0.98f));
            Stretch(titlePlate);
            titlePlate.offsetMin = new Vector2(90f, 6f);
            titlePlate.offsetMax = new Vector2(-90f, -6f);
            var plateImage = titlePlate.GetComponent<Image>();
            plateImage.sprite = GetBattleCardShapeSprite();
            plateImage.type = Image.Type.Sliced;

            var title = AddText(titlePlate, "铭刻印记", 38, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);
            AddTextOutline(title);
        }

        private void BuildInscriptionWriteHeader(RectTransform parent, CharacterInstance character)
        {
            var label = AddText(parent, "刻印角色", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(0f, 1f);
            label.rectTransform.pivot = new Vector2(0f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(12f, -16f);
            label.rectTransform.sizeDelta = new Vector2(130f, 34f);
            AddTextOutline(label);

            var cardHost = CreateContainer(parent, "InscriptionWriteCharacterCardHost");
            cardHost.anchorMin = new Vector2(0f, 1f);
            cardHost.anchorMax = new Vector2(0f, 1f);
            cardHost.pivot = new Vector2(0f, 1f);
            cardHost.anchoredPosition = new Vector2(18f, -74f);
            var spec = GetCharacterCardSpec(CharacterCardProfile.Preview);
            cardHost.sizeDelta = new Vector2(spec.Width, spec.Height);
            BuildCharacterRosterCardVisual(cardHost, BuildCharacterDisplayUnit(character), null, CharacterCardProfile.Preview);
        }

        private void BuildInscriptionWriteTopArea(RectTransform parent, CharacterInstance character)
        {
            BuildInscriptionWriteHeader(parent, character);
            BuildInscriptionPreviewGrid(parent, character);
            BuildPendingInscriptionSlot(parent);
        }

        private void BuildInscriptionPreviewGrid(RectTransform parent, CharacterInstance character)
        {
            var host = CreateContainer(parent, "InscriptionPreviewGridHost");
            host.anchorMin = new Vector2(0f, 1f);
            host.anchorMax = new Vector2(0f, 1f);
            host.pivot = new Vector2(0f, 1f);
            host.anchoredPosition = new Vector2(242f, -16f);
            host.sizeDelta = new Vector2(292f, 292f);
            ApplyInscriptionPreviewGridLayout(host);

            var nextLockedSlotIndex = FindNextLockedInscriptionSlotIndex(character);
            for (var slotIndex = 1; slotIndex <= 9; slotIndex++)
            {
                BuildInscriptionSlot(host, character, slotIndex, false, slotIndex == nextLockedSlotIndex);
                if (host.childCount > 0)
                {
                    host.GetChild(host.childCount - 1).name = "PreviewInscriptionSlot" + slotIndex;
                }
            }
        }

        private void BuildPendingInscriptionSlot(RectTransform parent)
        {
            var row = CreatePanel(parent, "PendingInscriptionRow", EmptyCardColor);
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0f);
            row.offsetMin = new Vector2(574f, 36f);
            row.offsetMax = new Vector2(-18f, 210f);
            var frame = CreatePanel(row, "PendingInscriptionFrame", TransparentColor);
            Stretch(frame);
            frame.offsetMin = new Vector2(2f, 2f);
            frame.offsetMax = new Vector2(-2f, -2f);
            var frameImage = frame.GetComponent<Image>();
            frameImage.sprite = GetBattleCardBorderSprite();
            frameImage.type = Image.Type.Sliced;
            frameImage.color = new Color(0.30f, 0.92f, 0.08f, 1f);
            frameImage.raycastTarget = false;

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 20, 20);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var slot = CreatePanel(row, "PendingInscriptionSlot", string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor);
            SetLayout(slot, 134f, 134f, 0f, 0f);
            ApplyDetailGridCellStyle(slot);
            if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
            {
                return;
            }

            AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(selectedSkillCultivationBookId), 10f);
        }

        private void BuildInscriptionBookTabs(RectTransform parent)
        {
            var tabs = CreateContainer(parent, "InscriptionBookTypeTabs");
            Stretch(tabs);
            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            BuildInscriptionBookTabButton(tabs, "Defense", "防御");
            BuildInscriptionBookTabButton(tabs, "Attack", "攻击");
            BuildInscriptionBookTabButton(tabs, "Support", "辅助");
        }

        private void BuildInscriptionBookTabButton(RectTransform parent, string type, string label)
        {
            var selected = selectedInscriptionBookTab == type;
            var button = CreateCompactTextButton(parent, label, -1f, 46f, selected ? AccentColor : CardColor, delegate
            {
                selectedInscriptionBookTab = type;
                RefreshSkillCultivationPanel();
            });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildInscriptionBookTabList(RectTransform parent, CharacterInstance character, float slotSize)
        {
            var grid = CreateDetailScrollContent(parent, "InscriptionBookTabGrid");
            var gridElement = grid.GetComponent<LayoutElement>() ?? grid.gameObject.AddComponent<LayoutElement>();
            gridElement.minHeight = 360f;
            var gridImage = grid.gameObject.AddComponent<Image>();
            gridImage.color = new Color(0.045f, 0.033f, 0.022f, 0.88f);
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            var layout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            layout.Columns = InscriptionBookWriteColumns;
            layout.Spacing = InscriptionBookBagSpacing;
            layout.FixedCellSize = slotSize;
            layout.padding = new RectOffset(0, 0, 0, 0);

            var visibleCount = 0;
            var books = runtime.State.InscriptionBookBag ?? new List<InscriptionBookStack>();
            foreach (var stack in books)
            {
                if (stack == null || !runtime.Store.InscriptionBookById.TryGetValue(stack.InscriptionBookId, out var record) || record.InscriptionType != selectedInscriptionBookTab)
                {
                    continue;
                }

                visibleCount++;
                BuildInscriptionBookGridItem(grid, stack, character);
            }

            var slotCount = Math.Max(10, Mathf.CeilToInt(Math.Max(1, visibleCount) / (float)InscriptionBookWriteColumns) * InscriptionBookWriteColumns);
            for (var index = visibleCount; index < slotCount; index++)
            {
                BuildInscriptionBookGridItem(grid, null, character);
            }
        }

        private void BuildInscriptionBookGridItem(RectTransform parent, InscriptionBookStack stack, CharacterInstance character)
        {
            var selected = stack != null && stack.InscriptionBookId == selectedSkillCultivationBookId;
            var item = CreatePanel(parent, "InscriptionBookGridItem", stack != null ? new Color(0.155f, 0.112f, 0.072f, 1f) : new Color(0.095f, 0.068f, 0.045f, 0.9f));
            var itemImage = item.GetComponent<Image>();
            itemImage.sprite = GetBattleCardShapeSprite();
            itemImage.type = Image.Type.Sliced;
            if (selected)
            {
                var selectedFrame = CreatePanel(item, "SelectedFrame", TransparentColor);
                Stretch(selectedFrame);
                var frameImage = selectedFrame.GetComponent<Image>();
                frameImage.sprite = GetBattleCardBorderSprite();
                frameImage.type = Image.Type.Sliced;
                frameImage.color = AccentColor;
                frameImage.raycastTarget = false;
            }
            if (stack == null)
            {
                return;
            }

            AddCardButton(item, delegate { ShowInscriptionBookPickDetail(character, stack); });
            AddDetailGridCellIcon(item, ResolveInscriptionIconKey(stack.InscriptionBookId), 12f);
            if (stack.Count > 1)
            {
                var count = AddCompactText(item, "x" + stack.Count, 18, FontStyle.Bold, TextColor, TextAnchor.LowerRight);
                Stretch(count.rectTransform);
                count.rectTransform.offsetMin = new Vector2(4f, 4f);
                count.rectTransform.offsetMax = new Vector2(-6f, -4f);
                AddTextOutline(count);
            }
        }

        private void BuildInscriptionWriteFooter(RectTransform parent, CharacterInstance character)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var hint = AddText(parent, "将会<color=#F0B13A>随机</color>铭刻进对应种类的印记槽内", 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(hint.rectTransform, -1f, 28f, 1f, 0f);

            var row = CreateContainer(parent, "InscriptionWriteActionRow");
            SetLayout(row, -1f, 46f, 1f, 0f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 8f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;

            var write = CreateCompactTextButton(row, "铭刻", -1f, 44f, string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor, delegate
            {
                if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
                {
                    AddLog("请先放入印记书");
                    return;
                }

                ShowInscriptionWriteConfirm(character);
            });
            ApplyDetailActionButtonFrame(write.GetComponent<RectTransform>());

            var close = CreateCompactTextButton(row, "关闭", -1f, 44f, CardColor, HideDetailModal);
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private static float CalculateReferenceInscriptionBookBagSlotSize()
        {
            var safeWidth = 1080f - 48f;
            var contentWidth = safeWidth - 8f;
            var bagPanelInnerWidth = contentWidth - InscriptionBookBagPanelHorizontalPadding * 2f;
            var referenceWidth = bagPanelInnerWidth - InscriptionBookBagHorizontalPadding * 2f - Math.Max(0, InscriptionBookBagColumns - 1) * InscriptionBookBagSpacing;
            return referenceWidth / Math.Max(1, InscriptionBookBagColumns);
        }

        private static float CalculateInscriptionBookWriteGridWidth(float slotSize)
        {
            return InscriptionBookWriteColumns * slotSize + Math.Max(0, InscriptionBookWriteColumns - 1) * InscriptionBookBagSpacing;
        }

        private void ShowInscriptionBookPickDetail(CharacterInstance character, InscriptionBookStack stack)
        {
            if (modalLayer == null || character == null || stack == null)
            {
                return;
            }

            var canLand = GetInscriptionLandingSlotIndexes(character, stack.InscriptionBookId).Count > 0;
            modalLayer.gameObject.SetActive(true);
            var overlay = CreateContainer(modalLayer, "InscriptionBookPickOverlay");
            Stretch(overlay);
            var mask = CreatePanel(overlay, "InscriptionBookPickMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            AddCardButton(mask, delegate { Destroy(overlay.gameObject); });

            var panel = CreatePanel(overlay, "InscriptionBookPickPanel", PanelColor);
            panel.anchorMin = new Vector2(0.12f, 0.28f);
            panel.anchorMax = new Vector2(0.88f, 0.72f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var title = AddText(panel, FormatInscriptionBookName(stack), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 42f, 1f, 0f);

            var body = AddText(panel, "数量：" + Math.Max(1, stack.Count) + "\n" + FormatInscriptionBookEffect(stack) + "\n" + FormatInscriptionLandingSlots(character, stack.InscriptionBookId), 24, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(body.rectTransform, -1f, -1f, 1f, 1f);

            if (!canLand)
            {
                var unavailable = AddText(panel, "该角色目前没有这种印记槽可用", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                SetLayout(unavailable.rectTransform, -1f, 42f, 1f, 0f);
            }

            var actions = CreateContainer(panel, "InscriptionBookPickActions");
            SetLayout(actions, -1f, 54f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            if (canLand)
            {
                var put = CreateCompactTextButton(actions, "放入", -1f, 50f, AccentColor, delegate
                {
                    selectedSkillCultivationBookId = stack.InscriptionBookId;
                    Destroy(overlay.gameObject);
                    ShowSkillCultivationPanel(character, -1);
                });
                ApplyDetailActionButtonFrame(put.GetComponent<RectTransform>());
            }

            var close = CreateCompactTextButton(actions, "返回", -1f, 50f, CardColor, delegate { Destroy(overlay.gameObject); });
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private void ShowInscriptionWriteConfirm(CharacterInstance character)
        {
            if (modalLayer == null || character == null || string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
            {
                return;
            }

            var possibleSlots = GetInscriptionLandingSlotIndexes(character, selectedSkillCultivationBookId);
            if (possibleSlots.Count == 0)
            {
                AddLog("该角色目前没有这种印记槽可用");
                return;
            }

            var bookId = selectedSkillCultivationBookId;
            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);
            var mask = CreatePanel(modalLayer, "InscriptionConfirmMask", new Color(0f, 0f, 0f, 0.62f));
            Stretch(mask);

            var panel = CreatePanel(modalLayer, "InscriptionConfirmPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.22f);
            panel.anchorMax = new Vector2(0.92f, 0.78f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var title = AddText(panel, "确认铭刻", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            SetLayout(title.rectTransform, -1f, 40f, 1f, 0f);
            var body = AddText(panel, "本次操作将左侧刻印书随机替换角色已有的刻印槽且不可逆，确认么？", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetLayout(body.rectTransform, -1f, 68f, 1f, 0f);

            BuildInscriptionConfirmPreview(panel, character, bookId);

            var actions = CreateContainer(panel, "InscriptionConfirmActions");
            SetLayout(actions, -1f, 56f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            var ok = CreateCompactTextButton(actions, "确定", -1f, 52f, AccentColor, delegate
            {
                var result = runtime.UseInscriptionBook(bookId, character.InstanceId);
                if (!result.Success)
                {
                    AddLog(result.Reason);
                    ShowSkillCultivationPanel(character, -1);
                    return;
                }

                pendingInscriptionAnimationResult = result;
                SaveGameSilently();
                RefreshAll();
                ShowSkillCultivationPanel(character, -1);
            });
            ApplyDetailActionButtonFrame(ok.GetComponent<RectTransform>());

            var cancel = CreateCompactTextButton(actions, "取消", -1f, 52f, CardColor, delegate { ShowSkillCultivationPanel(character, -1); });
            ApplyDetailActionButtonFrame(cancel.GetComponent<RectTransform>());
        }

        private void BuildInscriptionConfirmPreview(RectTransform parent, CharacterInstance character, string bookId)
        {
            var row = CreateContainer(parent, "InscriptionConfirmPreview");
            SetLayout(row, -1f, 120f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var source = CreatePanel(row, "ConfirmSourceBook", AccentColor);
            SetLayout(source, 76f, 76f, 0f, 0f);
            ApplyDetailGridCellStyle(source);
            AddDetailGridCellIcon(source, ResolveInscriptionIconKey(bookId), 10f);

            var arrow = AddText(row, ">", 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            SetLayout(arrow.rectTransform, 34f, 76f, 0f, 0f);

            foreach (var slotIndexText in GetInscriptionLandingSlotIndexes(character, bookId))
            {
                if (!int.TryParse(slotIndexText, out var slotIndex))
                {
                    continue;
                }

                var slotState = FindInscriptionSlot(character, slotIndex);
                var slot = CreatePanel(row, "ConfirmTargetSlot" + slotIndex, CardColor);
                SetLayout(slot, 58f, 58f, 0f, 0f);
                ApplyDetailGridCellStyle(slot);
                if (slotState != null && !string.IsNullOrWhiteSpace(slotState.InscriptionBookId))
                {
                    AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(slotState.InscriptionBookId), 8f);
                }
                else
                {
                    AddCompactText(slot, "空", 18, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                }
            }
        }

        private IEnumerator PlayInscriptionWriteResultAnimation(RectTransform panel, InventoryOperationResult result)
        {
            var source = FindChildRect(panel, "PendingInscriptionSlot");
            var target = FindChildRect(panel, "PreviewInscriptionSlot" + result.SlotIndex);
            if (source != null)
            {
                var start = source.anchoredPosition;
                for (var i = 0; i < 5; i++)
                {
                    source.anchoredPosition = start + new Vector2(i % 2 == 0 ? -5f : 5f, 0f);
                    yield return new WaitForSeconds(0.045f);
                }

                source.anchoredPosition = start;
            }

            if (source != null && target != null)
            {
                var flyer = CreatePanel(panel, "InscriptionFlyingIcon", AccentColor);
                flyer.sizeDelta = new Vector2(64f, 64f);
                flyer.position = source.position;
                AddDetailGridCellIcon(flyer, ResolveInscriptionIconKey(result.AppliedInscriptionBookId), 8f);
                var startPosition = flyer.position;
                var endPosition = target.position;
                var elapsed = 0f;
                const float duration = 0.42f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    var t = Mathf.Clamp01(elapsed / duration);
                    flyer.position = Vector3.Lerp(startPosition, endPosition, EaseOut(t));
                    yield return null;
                }

                Destroy(flyer.gameObject);
            }

            ShowInscriptionSuccessToast(panel);
            yield return new WaitForSeconds(0.75f);
            selectedSkillCultivationBookId = string.Empty;
            var character = runtime.State.Characters.Find(item => item != null && item.InstanceId == selectedSkillCultivationCharacterId);
            if (character != null)
            {
                ShowSkillCultivationPanel(character, -1);
            }
        }

        private void ShowInscriptionSuccessToast(RectTransform parent)
        {
            var toast = CreatePanel(parent, "InscriptionSuccessToast", new Color(0.035f, 0.025f, 0.018f, 0.78f));
            toast.anchorMin = new Vector2(0.5f, 0.5f);
            toast.anchorMax = new Vector2(0.5f, 0.5f);
            toast.pivot = new Vector2(0.5f, 0.5f);
            toast.anchoredPosition = Vector2.zero;
            toast.sizeDelta = new Vector2(220f, 72f);
            var text = AddText(toast, "铭刻成功", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        private RectTransform FindChildRect(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            foreach (Transform child in root)
            {
                if (child.name == childName)
                {
                    return child as RectTransform;
                }

                var nested = FindChildRect(child, childName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private void RefreshSkillCultivationPanel()
        {
            var character = runtime.State.Characters.Find(item => item != null && item.InstanceId == selectedSkillCultivationCharacterId);
            if (character == null)
            {
                return;
            }

            ShowSkillCultivationPanel(character, selectedSkillCultivationSlotIndex);
        }

        private void TrainRoleCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            var result = runtime.TrainCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("升级失败：" + result.Reason);
                RefreshAll();
                return;
            }

            SaveGameSilently();
            AddLog("升级 Lv." + result.NewLevel + " 金" + result.GoldCost, false);
            RefreshAll();
        }

        private void ResetRoleCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            var result = runtime.ResetCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("重置失败：" + result.Reason);
                RefreshAll();
                return;
            }

            SaveGameSilently();
            AddLog("重置 Lv.1 返金" + result.GoldRefund, false);
            RefreshAll();
        }

        private void BuildRoleCharacterCard(RectTransform parent, CharacterInstance character, bool selected)
        {
            BuildCharacterRosterCard(parent, BuildCharacterDisplayUnit(character), delegate { SelectRoleCharacter(character); }, selected);
        }

        private int CompareRolePanelCharacters(CharacterInstance left, CharacterInstance right)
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

            var level = right.Level.CompareTo(left.Level);
            if (level != 0)
            {
                return level;
            }

            var quality = QualityRank(right.Quality).CompareTo(QualityRank(left.Quality));
            if (quality != 0)
            {
                return quality;
            }

            var element = GetRolePanelElementOrder(ResolveCharacterElement(left))
                .CompareTo(GetRolePanelElementOrder(ResolveCharacterElement(right)));
            if (element != 0)
            {
                return element;
            }

            var modelId = string.CompareOrdinal(left.ModelId, right.ModelId);
            if (modelId != 0)
            {
                return modelId;
            }

            return string.CompareOrdinal(left.InstanceId, right.InstanceId);
        }

        private static int GetRolePanelElementOrder(string element)
        {
            switch (NormalizeElement(element))
            {
                case "Water":
                    return 0;
                case "Fire":
                    return 1;
                case "Wind":
                    return 2;
                case "Light":
                    return 3;
                case "Dark":
                    return 4;
                default:
                    return 5;
            }
        }
    }
}
