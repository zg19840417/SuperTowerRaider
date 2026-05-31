using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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

        private static Color RoleNotebookBoardColor()
        {
            return RoleNotebookBoardBaseColor;
        }

        private static Color RoleNotebookPaperColor(BattleDisplayUnit unit)
        {
            var element = unit == null ? Color.white : ElementIconColor(unit.Element);
            return new Color(
                RoleNotebookPaperBaseColor.r + element.r * 0.025f,
                RoleNotebookPaperBaseColor.g + element.g * 0.020f,
                RoleNotebookPaperBaseColor.b + element.b * 0.016f,
                RoleNotebookPaperBaseColor.a);
        }

        private static Color RoleDetailStoragePanelColor()
        {
            return new Color(0.145f, 0.125f, 0.106f, 0.92f);
        }

        private static Color RoleDetailSectionTitleColor()
        {
            return new Color(0.220f, 0.184f, 0.153f, 0.96f);
        }

        private static Color RoleDetailStorageCellColor()
        {
            return new Color(0.245f, 0.204f, 0.168f, 0.98f);
        }

        private static Color RoleDetailSelectedCellColor()
        {
            return new Color(0.635f, 0.285f, 0.212f, 0.98f);
        }

        private static Color RoleDetailLockedCellColor()
        {
            return new Color(0.190f, 0.158f, 0.130f, 0.76f);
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
            var panel = CreateUiSurfacePanel(parent, "RoleSelectedPanel", RoleNotebookBoardColor());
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

            var right = CreatePanel(panel, "CharacterPagedModule", TransparentColor);
            right.anchorMin = new Vector2(0.5f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(3f, 0f);
            right.offsetMax = Vector2.zero;
            BuildCharacterPagedModule(right, character, showActions, closeAction);
        }

        private void BuildCharacterBaseInfoModule(RectTransform parent, CharacterInstance character, bool showActions)
        {
            var unit = BuildCharacterDisplayUnit(character);
            var bodyColor = RoleNotebookPaperColor(unit);
            var panel = CreateUiSurfacePanel(parent, "CharacterBaseInfoModule", bodyColor);
            Stretch(panel);
            BuildCharacterBaseNotebookDecorations(panel, unit);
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
            glowColor.a = 0.10f;
            var glow = CreatePanel(parent, "CharacterBaseElementGlow", glowColor);
            Stretch(glow);
            SetOffset(glow, 8f, 8f, -8f, -8f);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.raycastTarget = false;

            var borderColor = quality;
            borderColor.a = 0.24f;
            var border = CreatePanel(parent, "CharacterBaseElementBorder", borderColor);
            Stretch(border);
            SetOffset(border, 10f, 10f, -10f, -10f);
            var borderImage = border.GetComponent<Image>();
            borderImage.sprite = GetBattleCardBorderSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.raycastTarget = false;
        }

        private void BuildCharacterBaseNotebookDecorations(RectTransform parent, BattleDisplayUnit unit)
        {
            var element = ElementIconColor(unit.Element);
            var wash = CreatePanel(parent, "CharacterNotebookWash", new Color(element.r, element.g, element.b, 0.07f));
            Stretch(wash);
            SetOffset(wash, 12f, 12f, -12f, -12f);
            wash.GetComponent<Image>().raycastTarget = false;

            var tape = CreatePanel(parent, "CharacterNotebookTape", new Color(0.560f, 0.247f, 0.184f, 0.34f));
            tape.anchorMin = new Vector2(0.10f, 1f);
            tape.anchorMax = new Vector2(0.38f, 1f);
            tape.pivot = new Vector2(0.5f, 1f);
            tape.offsetMin = new Vector2(0f, -18f);
            tape.offsetMax = new Vector2(0f, -8f);
            tape.GetComponent<Image>().raycastTarget = false;

            var sideTab = CreatePanel(parent, "CharacterNotebookSideTab", new Color(element.r, element.g, element.b, 0.30f));
            sideTab.anchorMin = new Vector2(0f, 0.60f);
            sideTab.anchorMax = new Vector2(0f, 0.82f);
            sideTab.pivot = new Vector2(0f, 0.5f);
            sideTab.offsetMin = new Vector2(0f, 0f);
            sideTab.offsetMax = new Vector2(12f, 0f);
            sideTab.GetComponent<Image>().raycastTarget = false;

            tape.SetAsFirstSibling();
            sideTab.SetAsFirstSibling();
            wash.SetAsFirstSibling();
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
            divider.GetComponent<Image>().raycastTarget = false;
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
            score.rectTransform.anchorMin = new Vector2(0.43f, 0.872f);
            score.rectTransform.anchorMax = new Vector2(0.88f, 0.872f);
            score.rectTransform.pivot = new Vector2(1f, 1f);
            score.rectTransform.offsetMin = new Vector2(0f, -48f);
            score.rectTransform.offsetMax = new Vector2(0f, -6f);
            score.resizeTextForBestFit = true;
            score.resizeTextMinSize = 24;
            score.resizeTextMaxSize = 30;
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
            pawn.anchorMin = new Vector2(0f, 0f);
            pawn.anchorMax = new Vector2(1f, 1f);
            pawn.pivot = new Vector2(0.5f, 0.5f);
            pawn.offsetMin = new Vector2(-34f, -42f);
            pawn.offsetMax = new Vector2(34f, 38f);
            var unit = BuildCharacterDisplayUnit(character);
            if (!BuildSpriteBattlePawn(pawn, unit, 420f, 0f, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }

            TryBuildRoleLevelUpFeedback(frame, character);
        }

        private void TryBuildRoleLevelUpFeedback(RectTransform parent, CharacterInstance character)
        {
            if (parent == null
                || character == null
                || string.IsNullOrWhiteSpace(pendingRoleLevelFeedbackCharacterId)
                || pendingRoleLevelFeedbackCharacterId != character.InstanceId)
            {
                return;
            }

            var level = pendingRoleLevelFeedbackLevel;
            var breakthrough = pendingRoleLevelFeedbackBreakthrough;
            pendingRoleLevelFeedbackCharacterId = null;
            pendingRoleLevelFeedbackLevel = 0;
            pendingRoleLevelFeedbackBreakthrough = false;

            var overlay = CreateContainer(parent, "RoleLevelUpFeedback");
            Stretch(overlay);
            overlay.SetAsLastSibling();
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;

            var particles = BuildRoleLevelUpEffectParticles(overlay);
            var absorbedEquipment = breakthrough ? BuildBreakthroughAbsorbEquipmentParticles(overlay) : null;

            var text = AddStyledCompactText(
                overlay,
                BuildRoleLevelUpFeedbackText(level, breakthrough),
                36,
                FontStyle.Bold,
                AccentColor,
                TextAnchor.MiddleCenter,
                UiTextStyle.MainTitle,
                UiTextSurface.ElementDark);
            text.rectTransform.anchorMin = new Vector2(0.08f, 0.5f);
            text.rectTransform.anchorMax = new Vector2(0.92f, 0.5f);
            text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(0f, 64f);
            text.rectTransform.anchoredPosition = new Vector2(0f, 118f);
            text.raycastTarget = false;
            AddTextOutline(text);

            StartCoroutine(AnimateRoleLevelUpFeedback(overlay, group, particles, absorbedEquipment, text.rectTransform));
        }

        private string BuildRoleLevelUpFeedbackText(int level, bool breakthrough)
        {
            var text = breakthrough ? Tr("TXT_UI_BREAKTHROUGH_SUCCESS") : Tr("TXT_UI_LEVEL_UP_SUCCESS");
            return level > 0 ? text + "  Lv." + level : text;
        }

        private List<RoleLevelUpParticle> BuildBreakthroughAbsorbEquipmentParticles(RectTransform parent)
        {
            var result = new List<RoleLevelUpParticle>();
            var colors = new[]
            {
                new Color(0.46f, 0.86f, 0.32f, 0.95f),
                new Color(0.40f, 0.72f, 1f, 0.95f),
                new Color(0.84f, 0.48f, 1f, 0.95f),
                new Color(1f, 0.64f, 0.22f, 0.95f),
                new Color(1f, 0.88f, 0.34f, 0.95f),
                new Color(0.72f, 1f, 0.86f, 0.95f),
            };
            var starts = new[]
            {
                new Vector2(-142f, -86f),
                new Vector2(-142f, 8f),
                new Vector2(-92f, 96f),
                new Vector2(92f, 96f),
                new Vector2(142f, 8f),
                new Vector2(142f, -86f),
            };

            for (var i = 0; i < 6; i++)
            {
                result.Add(CreateBreakthroughEquipmentParticle(parent, "BreakthroughEquipmentAbsorb" + i, starts[i], colors[i], i * 0.055f));
            }

            return result;
        }

        private RoleLevelUpParticle CreateBreakthroughEquipmentParticle(RectTransform parent, string name, Vector2 start, Color color, float delay)
        {
            var rect = CreatePanel(parent, name, color);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(30f, 30f);
            rect.anchoredPosition = start;
            rect.localEulerAngles = new Vector3(0f, 0f, 45f);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = false;
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var shine = CreatePanel(rect, "BreakthroughEquipmentShine", new Color(1f, 1f, 0.72f, 0.88f));
            shine.anchorMin = new Vector2(0.5f, 0.5f);
            shine.anchorMax = new Vector2(0.5f, 0.5f);
            shine.pivot = new Vector2(0.5f, 0.5f);
            shine.sizeDelta = new Vector2(10f, 10f);
            shine.anchoredPosition = Vector2.zero;
            shine.GetComponent<Image>().raycastTarget = false;

            return new RoleLevelUpParticle
            {
                Rect = rect,
                Image = image,
                Start = start,
                End = new Vector2(0f, -16f),
                Color = color,
                Delay = delay,
                Lifetime = 0.72f,
                Rotation = 45f,
                StartScale = 1.1f,
                EndScale = 0.2f,
                IsAbsorbedEquipment = true,
            };
        }

        private List<RoleLevelUpParticle> BuildRoleLevelUpEffectParticles(RectTransform parent)
        {
            var result = new List<RoleLevelUpParticle>();
            var gold = new Color(1f, 0.78f, 0.20f, 0.92f);
            var hot = new Color(1f, 0.96f, 0.44f, 0.95f);
            var green = new Color(0.54f, 1f, 0.38f, 0.86f);
            var amber = new Color(1f, 0.48f, 0.14f, 0.84f);
            var pale = new Color(1f, 1f, 0.72f, 0.88f);
            var colors = new[] { hot, gold, green, amber, pale };

            for (var i = 0; i < 5; i++)
            {
                var delay = i * 0.055f;
                var phase = Mathf.PI * 2f * i / 5f;
                var radius = 64f + i % 2 * 16f;
                var height = i % 2 == 0 ? 158f : 136f;
                var width = i % 2 == 0 ? 12f : 9f;
                var color = i % 2 == 0 ? hot : pale;
                result.Add(CreateRoleLevelUpSpiralLightParticle(parent, "LevelUpSpiralLight" + i, phase, radius, height, width, color, delay));
            }

            for (var i = 0; i < 4; i++)
            {
                var delay = 0.04f + i * 0.065f;
                var phase = Mathf.PI * 2f * (i + 0.45f) / 4f;
                result.Add(CreateRoleLevelUpSpiralLightParticle(parent, "LevelUpWarmLight" + i, phase, 42f + i * 9f, 112f, 7f, gold, delay));
            }

            for (var i = 0; i < 38; i++)
            {
                var angle = Mathf.PI * 2f * i / 38f + (i % 3) * 0.07f;
                var startRadius = 18f + i % 4 * 3f;
                var endRadius = 58f + i % 5 * 8f;
                var start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * startRadius + new Vector2(0f, -20f);
                var end = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * endRadius + new Vector2(0f, 18f + i % 4 * 7f);
                var sizeValue = i % 5 == 0 ? 11f : i % 5 == 1 ? 9f : i % 5 == 2 ? 8f : 6f;
                result.Add(CreateRoleLevelUpParticle(parent, "LevelUpPixelBurst" + i, start, end, new Vector2(sizeValue, sizeValue), colors[i % colors.Length], i * 0.006f, 0.46f + i % 3 * 0.04f, i * 23f, 0.85f, 0.45f));
            }

            for (var i = 0; i < 22; i++)
            {
                var lane = i % 11;
                var x = -82f + lane * 16.4f + (i >= 11 ? 8f : 0f);
                var start = new Vector2(x, -104f + i % 3 * 6f);
                var end = new Vector2(x + (i % 2 == 0 ? -18f : 18f), 70f + i % 4 * 15f);
                var sizeValue = i % 4 == 0 ? 9f : 7f;
                result.Add(CreateRoleLevelUpParticle(parent, "LevelUpRisingPixel" + i, start, end, new Vector2(sizeValue, sizeValue), colors[(i + 2) % colors.Length], 0.04f + i * 0.009f, 0.58f, i * 31f, 0.75f, 0.35f));
            }

            for (var i = 0; i < 10; i++)
            {
                var angle = Mathf.PI * 2f * i / 10f;
                var start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 8f + new Vector2(0f, -18f);
                var end = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 34f + new Vector2(0f, -6f);
                result.Add(CreateRoleLevelUpParticle(parent, "LevelUpCorePixel" + i, start, end, new Vector2(4f, 4f), colors[(i + 1) % colors.Length], i * 0.01f, 0.34f, i * 37f, 1.2f, 0.3f));
            }

            return result;
        }

        private RoleLevelUpParticle CreateRoleLevelUpSpiralLightParticle(
            RectTransform parent,
            string name,
            float phase,
            float radius,
            float height,
            float width,
            Color color,
            float delay)
        {
            var start = new Vector2(Mathf.Sin(phase) * radius * 0.38f, -112f);
            var rect = CreatePanel(parent, name, color);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = start;
            rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(phase) * 18f);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = false;
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return new RoleLevelUpParticle
            {
                Rect = rect,
                Image = image,
                Start = start,
                End = new Vector2(0f, 82f),
                Color = color,
                Delay = delay,
                Lifetime = 0.82f,
                Rotation = Mathf.Sin(phase) * 18f,
                StartScale = 0.2f,
                EndScale = 1f,
                SpiralPhase = phase,
                SpiralRadius = radius,
                IsSpiralLight = true,
            };
        }

        private RoleLevelUpParticle CreateRoleLevelUpParticle(
            RectTransform parent,
            string name,
            Vector2 start,
            Vector2 end,
            Vector2 size,
            Color color,
            float delay,
            float lifetime,
            float rotation,
            float startScale,
            float endScale)
        {
            var rect = CreatePanel(parent, name, color);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = start;
            rect.localEulerAngles = new Vector3(0f, 0f, rotation);
            rect.localScale = Vector3.one * startScale;
            var image = rect.GetComponent<Image>();
            image.raycastTarget = false;
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return new RoleLevelUpParticle
            {
                Rect = rect,
                Image = image,
                Start = start,
                End = end,
                Color = color,
                Delay = delay,
                Lifetime = lifetime,
                Rotation = rotation,
                StartScale = startScale,
                EndScale = endScale,
            };
        }

        private IEnumerator AnimateRoleLevelUpFeedback(RectTransform overlay, CanvasGroup group, List<RoleLevelUpParticle> particles, List<RoleLevelUpParticle> absorbedEquipment, RectTransform label)
        {
            var duration = absorbedEquipment != null && absorbedEquipment.Count > 0 ? 1.22f : 0.92f;
            var elapsed = 0f;
            var labelStart = label != null ? label.anchoredPosition : Vector2.zero;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var ease = 1f - Mathf.Pow(1f - t, 3f);

                if (group != null)
                {
                    group.alpha = t < 0.70f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.70f) / 0.30f);
                }

                if (particles != null)
                {
                    foreach (var particle in particles)
                    {
                        if (particle == null || particle.Rect == null || particle.Image == null)
                        {
                            continue;
                        }

                        var localT = Mathf.Clamp01((elapsed - particle.Delay) / Math.Max(0.01f, particle.Lifetime));
                        if (localT >= 1f)
                        {
                            particle.Rect.localScale = Vector3.zero;
                            particle.Image.color = new Color(particle.Color.r, particle.Color.g, particle.Color.b, 0f);
                            continue;
                        }

                        var color = particle.Color;
                        var alpha = Mathf.Sin(localT * Mathf.PI);
                        if (particle.IsSpiralLight)
                        {
                            var spiralT = 1f - Mathf.Pow(1f - localT, 2f);
                            var angle = particle.SpiralPhase + localT * Mathf.PI * 2.35f;
                            var radius = Mathf.Lerp(particle.SpiralRadius * 0.46f, particle.SpiralRadius, Mathf.Sin(localT * Mathf.PI));
                            var x = Mathf.Sin(angle) * radius;
                            var y = Mathf.Lerp(-118f, 74f, spiralT);
                            var depth = 0.72f + Mathf.Cos(angle) * 0.28f;
                            particle.Rect.anchoredPosition = new Vector2(x, y);
                            particle.Rect.localScale = new Vector3(Mathf.Lerp(0.55f, 1.12f, Mathf.Sin(localT * Mathf.PI)) * depth, Mathf.Lerp(0.25f, 1f, Mathf.Min(1f, localT * 2.2f)), 1f);
                            particle.Rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(angle) * 24f);
                            particle.Image.color = new Color(color.r, color.g, color.b, color.a * alpha * depth);
                        }
                        else
                        {
                            var particleEase = 1f - Mathf.Pow(1f - localT, 3f);
                            particle.Rect.anchoredPosition = Vector2.Lerp(particle.Start, particle.End, particleEase);
                            particle.Rect.localScale = Vector3.one * Mathf.Lerp(particle.StartScale, particle.EndScale, Mathf.Sin(localT * Mathf.PI));
                            particle.Rect.localEulerAngles = new Vector3(0f, 0f, particle.Rotation + localT * 38f);
                            particle.Image.color = new Color(color.r, color.g, color.b, color.a * alpha);
                        }
                    }
                }

                if (absorbedEquipment != null)
                {
                    foreach (var particle in absorbedEquipment)
                    {
                        if (particle == null || particle.Rect == null || particle.Image == null)
                        {
                            continue;
                        }

                        var localT = Mathf.Clamp01((elapsed - particle.Delay) / Math.Max(0.01f, particle.Lifetime));
                        if (localT >= 1f)
                        {
                            particle.Rect.localScale = Vector3.zero;
                            particle.Image.color = new Color(particle.Color.r, particle.Color.g, particle.Color.b, 0f);
                            continue;
                        }

                        var absorbEase = localT < 0.22f
                            ? Mathf.Lerp(0f, 0.12f, localT / 0.22f)
                            : 0.12f + (1f - Mathf.Pow(1f - ((localT - 0.22f) / 0.78f), 3f)) * 0.88f;
                        var arc = Mathf.Sin(localT * Mathf.PI) * 34f;
                        particle.Rect.anchoredPosition = Vector2.Lerp(particle.Start, particle.End, absorbEase) + new Vector2(0f, arc);
                        particle.Rect.localScale = Vector3.one * Mathf.Lerp(particle.StartScale, particle.EndScale, absorbEase);
                        particle.Rect.localEulerAngles = new Vector3(0f, 0f, particle.Rotation + localT * 180f);
                        var alpha = localT < 0.78f ? 1f : Mathf.Lerp(1f, 0f, (localT - 0.78f) / 0.22f);
                        particle.Image.color = new Color(particle.Color.r, particle.Color.g, particle.Color.b, particle.Color.a * alpha);
                    }
                }

                if (label != null)
                {
                    label.anchoredPosition = labelStart + new Vector2(0f, Mathf.Lerp(0f, 32f, ease));
                    label.localScale = Vector3.one * (t < 0.22f ? Mathf.Lerp(0.82f, 1.12f, t / 0.22f) : Mathf.Lerp(1.12f, 1f, (t - 0.22f) / 0.78f));
                }

                yield return null;
            }

            if (overlay != null)
            {
                Destroy(overlay.gameObject);
            }
        }

        private void BuildCharacterBaseStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var levelOnly = CalculateDisplayedLevelOnlyStats(character);
            var showBonus = character == null || string.IsNullOrWhiteSpace(character.EnemyType);
            var baseStats = showBonus ? levelOnly : finalStats;
            var levelUpDelta = ConsumePendingRoleLevelStatFeedback(character);
            var list = CreatePanel(parent, "CharacterBaseStats", CharacterDetailStatsPanelColor());
            list.anchorMin = new Vector2(0f, 0.005f);
            list.anchorMax = new Vector2(1f, 0.35f);
            list.offsetMin = new Vector2(10f, 2f);
            list.offsetMax = new Vector2(-10f, -4f);
            var listImage = list.GetComponent<Image>();
            listImage.sprite = GetBattleCardShapeSprite();
            listImage.type = Image.Type.Sliced;
            listImage.raycastTarget = false;
            BuildCharacterBaseStatLine(list, 0, "生命", GameUiDisplayRules.FormatLargeNumber(baseStats.Hp), showBonus ? FormatStatBonus(finalStats.Hp - levelOnly.Hp) : string.Empty, levelUpDelta.Hp);
            BuildCharacterBaseStatLine(list, 1, "攻击", GameUiDisplayRules.FormatLargeNumber(baseStats.Atk), showBonus ? FormatStatBonus(finalStats.Atk - levelOnly.Atk) : string.Empty, levelUpDelta.Atk);
            BuildCharacterBaseStatLine(list, 2, "速度", baseStats.Spd.ToString(), showBonus ? FormatStatBonus(finalStats.Spd - levelOnly.Spd) : string.Empty, levelUpDelta.Spd);
            BuildCharacterBaseDualStatLine(
                list,
                3,
                "暴击几率",
                finalStats.CritRate + "%",
                IsFinalPercentStatCapped("CritRate", finalStats.CritRate),
                levelUpDelta.CritRate,
                "效果命中",
                finalStats.Accuracy + "%",
                IsFinalPercentStatCapped("Accuracy", finalStats.Accuracy),
                levelUpDelta.Accuracy);
            BuildCharacterBaseDualStatLine(
                list,
                4,
                Tr("TXT_UI_STAT_MASTERY"),
                finalStats.CritDamage + "%",
                IsFinalPercentStatCapped("CritDamage", finalStats.CritDamage),
                levelUpDelta.CritDamage,
                "效果抵抗",
                finalStats.Resistance + "%",
                IsFinalPercentStatCapped("Resistance", finalStats.Resistance),
                levelUpDelta.Resistance,
                delegate { ShowMasteryStatTip(character, list); });
        }

        private static Color CharacterDetailStatsPanelColor()
        {
            return new Color(0.36f, 0.265f, 0.145f, 0.58f);
        }

        private void BuildCharacterBaseStatLine(RectTransform parent, int rowIndex, string label, string value, string bonus, int levelUpDelta)
        {
            var row = CreateContainer(parent, "CharacterBaseStatLine");
            PositionCharacterBaseStatRow(row, rowIndex);

            BuildCharacterBaseStatCell(row, label, 0.02f, 0.30f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, value, 0.30f, 0.49f, 27, TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterBaseStatCell(row, bonus, 0.55f, 0.78f, 27, new Color(0.65f, 1f, 0.32f, 1f), TextAnchor.MiddleLeft, UiTextStyle.StatBonus);
            BuildCharacterStatDeltaFeedback(row, levelUpDelta, 0.80f, 0.99f);
        }

        private static string FormatStatBonus(int value)
        {
            return (value >= 0 ? "+" : "") + GameUiDisplayRules.FormatLargeNumber(value);
        }

        private CharacterStats ConsumePendingRoleLevelStatFeedback(CharacterInstance character)
        {
            if (character == null
                || string.IsNullOrWhiteSpace(pendingRoleLevelFeedbackStatCharacterId)
                || pendingRoleLevelFeedbackStatCharacterId != character.InstanceId)
            {
                return CharacterStats.Zero;
            }

            var delta = pendingRoleLevelFeedbackDelta;
            pendingRoleLevelFeedbackStatCharacterId = null;
            pendingRoleLevelFeedbackDelta = CharacterStats.Zero;
            return delta;
        }

        private static CharacterStats BuildCharacterStatDelta(CharacterStats beforeStats, CharacterStats afterStats)
        {
            return new CharacterStats(
                Math.Max(0, afterStats.Hp - beforeStats.Hp),
                Math.Max(0, afterStats.Atk - beforeStats.Atk),
                Math.Max(0, afterStats.Def - beforeStats.Def),
                Math.Max(0, afterStats.Spd - beforeStats.Spd),
                Math.Max(0, afterStats.CritRate - beforeStats.CritRate),
                Math.Max(0, afterStats.CritDamage - beforeStats.CritDamage),
                Math.Max(0, afterStats.Accuracy - beforeStats.Accuracy),
                Math.Max(0, afterStats.Resistance - beforeStats.Resistance));
        }

        private void BuildCharacterBaseDualStatLine(RectTransform parent, int rowIndex, string leftLabel, string leftValue, bool leftCapped, int leftLevelUpDelta, string rightLabel, string rightValue, bool rightCapped, int rightLevelUpDelta, UnityEngine.Events.UnityAction leftClick = null)
        {
            var row = CreateContainer(parent, "CharacterBaseDualStatLine");
            PositionCharacterBaseStatRow(row, rowIndex);

            BuildCharacterBaseStatCell(row, leftLabel, 0.02f, 0.30f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, leftValue, 0.30f, 0.49f, 27, leftCapped ? StatCapTextColor() : TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterStatDeltaFeedback(row, leftLevelUpDelta, 0.32f, 0.54f);
            BuildCharacterBaseStatCell(row, rightLabel, 0.55f, 0.84f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, rightValue, 0.84f, 0.98f, 27, rightCapped ? StatCapTextColor() : TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterStatDeltaFeedback(row, rightLevelUpDelta, 0.70f, 0.98f);
            if (leftClick != null)
            {
                var hotZone = CreatePanel(row, "CharacterBaseDualStatLeftHotZone", new Color(1f, 1f, 1f, 0.001f));
                hotZone.anchorMin = new Vector2(0f, 0f);
                hotZone.anchorMax = new Vector2(0.50f, 1f);
                hotZone.offsetMin = Vector2.zero;
                hotZone.offsetMax = Vector2.zero;
                AddCardButton(hotZone, leftClick);
                hotZone.SetAsLastSibling();
            }
        }

        private void BuildCharacterStatDeltaFeedback(RectTransform parent, int delta, float minX, float maxX)
        {
            if (parent == null || delta <= 0)
            {
                return;
            }

            var label = AddStyledCompactText(
                parent,
                "+" + GameUiDisplayRules.FormatLargeNumber(delta),
                26,
                FontStyle.Bold,
                new Color(1f, 0.68f, 0.24f, 1f),
                TextAnchor.MiddleCenter,
                UiTextStyle.StatBonus,
                UiTextSurface.ElementDark);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.rectTransform.anchorMin = new Vector2(minX, 0f);
            label.rectTransform.anchorMax = new Vector2(maxX, 1f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.transform.SetAsLastSibling();
            AddTextOutline(label);

            var group = label.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            StartCoroutine(AnimateCharacterStatDeltaFeedback(label.rectTransform, group));
        }

        private static IEnumerator AnimateCharacterStatDeltaFeedback(RectTransform label, CanvasGroup group)
        {
            if (label == null)
            {
                yield break;
            }

            var start = label.anchoredPosition;
            const float duration = 0.92f;
            var elapsed = 0f;
            while (elapsed < duration && label != null)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var ease = 1f - Mathf.Pow(1f - t, 3f);
                label.anchoredPosition = start + new Vector2(0f, Mathf.Lerp(0f, 28f, ease));
                label.localScale = Vector3.one * (t < 0.18f ? Mathf.Lerp(0.82f, 1.12f, t / 0.18f) : Mathf.Lerp(1.12f, 1f, (t - 0.18f) / 0.82f));
                if (group != null)
                {
                    group.alpha = t < 0.64f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.64f) / 0.36f);
                }

                yield return null;
            }

            if (label != null)
            {
                Destroy(label.gameObject);
            }
        }

        private void ShowMasteryStatTip(CharacterInstance character, RectTransform source)
        {
            if (modalLayer == null || character == null || source == null)
            {
                return;
            }

            var stats = CalculateDisplayedFinalStats(character);
            var mastery = Mathf.Clamp(stats.CritDamage, 0, RuntimeGameRules.MaxMasteryPercent);
            var profession = ResolveCharacterProfession(character);
            var textId = "TXT_UI_MASTERY_TIP_ATTACK";
            var currentValue = RuntimeGameRules.DefaultCritDamagePercent + mastery * RuntimeGameRules.AttackMasteryCritDamagePerPercent * 100f;
            var extraValue = string.Empty;
            string body;
            if (string.Equals(profession, RuntimeGameRules.ProfessionAllRound, StringComparison.Ordinal))
            {
                var blockChance = (RuntimeGameRules.DefenseBaseBlockChance + mastery * RuntimeGameRules.DefenseMasteryBlockChancePerPercent) * 100f;
                var chaseChance = (RuntimeGameRules.SupportBaseChaseChance + mastery * RuntimeGameRules.SupportMasteryChaseChancePerPercent) * 100f;
                body = Tr(
                    "TXT_UI_MASTERY_TIP_ALLROUND",
                    FormatPercentNoDecimal(mastery),
                    FormatPercentNoDecimal(blockChance),
                    FormatPercentNoDecimal(RuntimeGameRules.DefenseBlockDamageReduction * 100f),
                    FormatPercentNoDecimal(chaseChance),
                    FormatPercentNoDecimal(currentValue));
                ShowCharacterStatTip(Tr("TXT_UI_STAT_MASTERY"), body, source);
                return;
            }

            if (RuntimeGameRules.HasDefenseProfessionEffect(profession))
            {
                textId = "TXT_UI_MASTERY_TIP_DEFENSE";
                currentValue = (RuntimeGameRules.DefenseBaseBlockChance + mastery * RuntimeGameRules.DefenseMasteryBlockChancePerPercent) * 100f;
                extraValue = FormatPercentNoDecimal(RuntimeGameRules.DefenseBlockDamageReduction * 100f);
            }
            else if (RuntimeGameRules.HasSupportProfessionEffect(profession))
            {
                textId = "TXT_UI_MASTERY_TIP_SUPPORT";
                currentValue = (RuntimeGameRules.SupportBaseChaseChance + mastery * RuntimeGameRules.SupportMasteryChaseChancePerPercent) * 100f;
            }

            body = string.IsNullOrEmpty(extraValue)
                ? Tr(textId, FormatPercentNoDecimal(mastery), FormatPercentNoDecimal(currentValue))
                : Tr(textId, FormatPercentNoDecimal(mastery), FormatPercentNoDecimal(currentValue), extraValue);
            ShowCharacterStatTip(Tr("TXT_UI_STAT_MASTERY"), body, source);
        }

        private void ShowCharacterStatTip(string titleText, string bodyText, RectTransform source)
        {
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "CharacterStatTipMask", new Color(0f, 0f, 0f, 0.08f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var tip = CreatePanel(modalLayer, "CharacterStatTip", new Color(0.105f, 0.075f, 0.045f, 0.97f));
            tip.GetComponent<Image>().raycastTarget = false;
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 1f);
            var tipWidth = 460f;
            var descWidth = tipWidth - 48f;
            var titleHeight = 34f;
            var bodyHeight = CalculateWrappedTextHeight(bodyText, 21, FontStyle.Normal, 1.22f, descWidth);
            tip.sizeDelta = new Vector2(tipWidth, Mathf.Clamp(26f + titleHeight + bodyHeight + 10f, 132f, 260f));
            tip.anchoredPosition = ResolveCharacterStatTipPosition(source, tip.sizeDelta);

            var layout = tip.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 16, 16);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            var title = AddText(tip, titleText, 25, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.raycastTarget = false;
            SetLayout(title.rectTransform, -1f, titleHeight, 1f, 0f);
            var body = AddText(tip, bodyText, 21, FontStyle.Normal, TextColor, TextAnchor.UpperLeft);
            body.raycastTarget = false;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.22f;
            SetLayout(body.rectTransform, -1f, bodyHeight, 1f, 0f);
            tip.SetAsLastSibling();
        }

        private Vector2 ResolveCharacterStatTipPosition(RectTransform source, Vector2 tipSize)
        {
            var root = modalLayer;
            if (root == null || source == null)
            {
                return new Vector2(0f, 0f);
            }

            var worldCorners = new Vector3[4];
            source.GetWorldCorners(worldCorners);
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldCorners[2]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var localPoint);
            var rootRect = root.rect;
            var x = Mathf.Clamp(localPoint.x, rootRect.xMin + tipSize.x * 0.5f + 12f, rootRect.xMax - tipSize.x * 0.5f - 12f);
            var y = Mathf.Clamp(localPoint.y + tipSize.y + 8f, rootRect.yMin + tipSize.y + 12f, rootRect.yMax - 12f);
            return new Vector2(x, y);
        }

        private static string FormatPercentNoDecimal(float value)
        {
            return Mathf.RoundToInt(value) + "%";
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
                : stat == "CritDamage" ? RuntimeGameRules.MaxMasteryPercent : 100;
        }

        private static Color StatCapTextColor()
        {
            return new Color(1f, 0.24f, 0.16f, 1f);
        }

        private Text BuildCharacterBaseStatCell(RectTransform parent, string text, float minX, float maxX, int fontSize, Color color, TextAnchor alignment, UiTextStyle style)
        {
            var cell = AddStyledCompactText(parent, text, fontSize, FontStyle.Bold, color, alignment, style, UiTextSurface.ElementDark);
            cell.horizontalOverflow = HorizontalWrapMode.Wrap;
            cell.verticalOverflow = VerticalWrapMode.Truncate;
            cell.resizeTextForBestFit = true;
            cell.resizeTextMinSize = 14;
            cell.resizeTextMaxSize = fontSize;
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
            overlay.GetComponent<Image>().raycastTarget = false;
            overlay.SetAsLastSibling();

            var titleFontSize = selectedCharacterDetailInfoKind == "CharacterSkill" ? 28 : 24;
            var title = AddText(overlay, ResolveSelectedCharacterDetailTitle(character), titleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.offsetMin = new Vector2(12f, -46f);
            title.rectTransform.offsetMax = new Vector2(-58f, -8f);

            BuildCharacterDetailInfoCloseButton(overlay);

            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                BuildCharacterSkillDetailOverlayBody(overlay, character);
                return;
            }

            if (selectedCharacterDetailInfoKind == "RoleTriTag")
            {
                BuildRoleTriTagDetailOverlayBody(overlay, character);
                return;
            }

            var desc = AddText(overlay, ResolveSelectedCharacterDetailDescription(character), 22, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.lineSpacing = 1.22f;
            desc.rectTransform.anchorMin = new Vector2(0f, 0f);
            desc.rectTransform.anchorMax = new Vector2(1f, 1f);
            desc.rectTransform.offsetMin = new Vector2(14f, 14f);
            desc.rectTransform.offsetMax = new Vector2(-14f, -54f);
        }

        private void BuildCharacterDetailInfoCloseButton(RectTransform parent)
        {
            var close = CreatePanel(parent, "CharacterDetailInfoClose", new Color(0.46f, 0.30f, 0.14f, 0.92f));
            close.anchorMin = new Vector2(1f, 1f);
            close.anchorMax = new Vector2(1f, 1f);
            close.pivot = new Vector2(1f, 1f);
            close.sizeDelta = new Vector2(42f, 42f);
            close.anchoredPosition = new Vector2(-12f, -8f);
            AddCardButton(close, delegate
            {
                ClearSelectedCharacterDetailInfo();
                RefreshAll();
            });

            var label = AddText(close, "×", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildRoleTriTagDetailOverlayBody(RectTransform overlay, CharacterInstance character)
        {
            var body = CreateContainer(overlay, "RoleTriTagDetailBody");
            body.anchorMin = new Vector2(0f, 0f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(20f, 18f);
            body.offsetMax = new Vector2(-20f, -62f);

            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var elementId = ResolveCharacterElement(character);
            var professionId = ResolveCharacterProfession(character);
            BuildRoleTriTagDetailLine(body, "等级", character == null ? string.Empty : character.Level.ToString(), string.Empty, 36f);
            BuildRoleTriTagDetailLine(body, "元素", ElementDisplayName(elementId), ElementAdvantageDescription(elementId), 86f);
            BuildRoleTriTagDetailLine(body, "职业", ProfessionDisplayName(professionId), ProfessionInnateDescription(professionId), 116f);
        }

        private void BuildRoleTriTagDetailLine(RectTransform parent, string labelText, string valueText, string bodyText, float height)
        {
            var block = CreateContainer(parent, "RoleTriTagDetailLine");
            SetFixedHeightLayout(block, height);

            var label = AddText(block, labelText + "：" + valueText, 24, FontStyle.Bold, AccentColor, TextAnchor.UpperLeft);
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.pivot = new Vector2(0f, 1f);
            label.rectTransform.offsetMin = new Vector2(0f, -28f);
            label.rectTransform.offsetMax = Vector2.zero;

            if (string.IsNullOrWhiteSpace(bodyText))
            {
                return;
            }

            var body = AddText(block, bodyText, 21, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.raycastTarget = false;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.lineSpacing = 1.22f;
            body.rectTransform.anchorMin = new Vector2(0f, 0f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.offsetMin = new Vector2(0f, 0f);
            body.rectTransform.offsetMax = new Vector2(0f, -32f);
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
            var level = Mathf.Clamp(CharacterSkillService.GetEffectiveSkillLevel(character, selectedCharacterDetailInfoId), 0, cap);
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
            var label = AddText(parent, KeepSkillFormulaUnitsTogether(ColorizeSkillAttributeKeywords(text)), 22, FontStyle.Bold, color, TextAnchor.UpperLeft);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.24f;
            SetFixedHeightLayout(label.rectTransform, height);
            return label;
        }

        private static string KeepSkillFormulaUnitsTogether(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            text = Regex.Replace(
                text,
                @"<color=#FF5A4A>(\d+(?:\.\d+)?%)</color><color=#FF5A4A>(ATK)</color>",
                "<color=#FF5A4A>$1$2</color>");
            return Regex.Replace(
                text,
                @"<color=#55D86A>(\d+(?:\.\d+)?%)</color><color=#55D86A>(MaxHP)</color>",
                "<color=#55D86A>$1$2</color>");
        }

        private static float EstimateSkillDetailTextHeight(string text, float minHeight, float maxHeight)
        {
            var plain = StripRichText(text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(plain))
            {
                return minHeight;
            }

            var explicitLines = plain.Split('\n').Length;
            var estimatedWrappedLines = Math.Max(1, Mathf.CeilToInt(plain.Length / 9f));
            var lineCount = Math.Max(explicitLines, estimatedWrappedLines);
            return Mathf.Clamp(14f + lineCount * 32f, minHeight, maxHeight);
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

            var descHeight = EstimateSkillDetailTextHeight(currentDesc, 58f, 132f);
            var headerHeight = 42f;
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

            BuildSkillCurrentLevelHeader(module, level, skillIndex);
            Text descLabel = null;
            if (!string.IsNullOrWhiteSpace(currentDesc))
            {
                descLabel = AddSkillDetailParagraph(module, currentDesc, TextColor, descHeight);
            }

            if (descLabel != null)
            {
                descHeight = ResolveSkillDetailTextHeight(descLabel, descHeight, 58f);
                SetFixedHeightLayout(descLabel.rectTransform, descHeight);
                SetFixedHeightLayout(module, headerHeight + moduleSpacing + descHeight + moduleVerticalPadding * 2f);
            }
        }

        private static string BuildOrderedSkillCurrentDescription(string formulaText, string semanticText, string applicationText)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(semanticText))
            {
                parts.Add(semanticText.Trim().TrimEnd('。'));
            }

            if (!string.IsNullOrWhiteSpace(formulaText))
            {
                parts.Add(formulaText.Trim().TrimEnd('。'));
            }

            if (!string.IsNullOrWhiteSpace(applicationText))
            {
                parts.Add(applicationText.Trim().TrimEnd('。'));
            }

            if (parts.Count == 0)
            {
                return string.Empty;
            }

            return string.Join("，", parts) + "。";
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

            var effectHeight = EstimateSkillDetailTextHeight(effectText, 52f, 132f);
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
            effectHeight = ResolveSkillDetailTextHeight(effectLabel, effectHeight, 52f);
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

        private void BuildSkillCurrentLevelHeader(RectTransform parent, int level, int skillIndex)
        {
            var leftText = level <= 0
                ? "角色" + CharacterSkillService.GetSkillUnlockLevel(skillIndex) + "级时解锁"
                : "等级：" + level;
            AddSkillSplitHeaderLine(parent, leftText, level <= 0 ? LockedTextColor() : AccentColor, string.Empty, new Color(0.4f, 0.85f, 0.47f, 1f), 42f);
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

            var left = AddText(row, leftText ?? string.Empty, MinReadableFontSize, FontStyle.Bold, leftColor, TextAnchor.MiddleLeft);
            left.horizontalOverflow = HorizontalWrapMode.Wrap;
            left.verticalOverflow = VerticalWrapMode.Truncate;
            left.resizeTextForBestFit = false;
            SetLayout(left.rectTransform, -1f, height, 1f, 0f);

            var right = AddText(row, rightText ?? string.Empty, MinReadableFontSize, FontStyle.Bold, rightColor, TextAnchor.MiddleRight);
            right.horizontalOverflow = HorizontalWrapMode.Wrap;
            right.verticalOverflow = VerticalWrapMode.Truncate;
            right.resizeTextForBestFit = false;
            SetLayout(right.rectTransform, 220f, height, 0f, 0f);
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
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 34;
            SetLayout(title.rectTransform, -1f, 58f, 1f, 0f);
        }

        private void BuildRoleSelectedMeta(RectTransform parent, CharacterInstance character)
        {
            var row = CreatePanel(parent, "RoleSelectedMeta", EmptyCardColor);
            row.GetComponent<Image>().raycastTarget = false;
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
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 27;
            SetLayout(text.rectTransform, -1f, 56f, 1f, 0f);
        }

        private void BuildRoleSelectedStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var table = CreatePanel(parent, "RoleSelectedStats", EmptyCardColor);
            table.GetComponent<Image>().raycastTarget = false;
            SetLayout(table, -1f, 168f, 1f, 0f);
            var grid = table.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.cellSize = new Vector2(286f, 64f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            BuildRoleSummaryCell(table, "生命", GameUiDisplayRules.FormatLargeNumber(finalStats.Hp), "stat_hp");
            BuildRoleSummaryCell(table, "攻击", GameUiDisplayRules.FormatLargeNumber(finalStats.Atk), "stat_atk");
            BuildRoleSummaryCell(table, "速度", finalStats.Spd.ToString(), "stat_spd");
            BuildRoleSummaryCell(table, "评分", GameUiDisplayRules.FormatLargeNumber(Mathf.RoundToInt(character.RatingScore)), "fusion");
        }

        private void BuildRoleSummaryCell(RectTransform parent, string label, string value, string iconKey)
        {
            var cell = CreatePanel(parent, "RoleSummaryCell", CardColor);
            cell.GetComponent<Image>().raycastTarget = false;
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            AddIconImage(cell, iconKey, 38f);
            var text = AddText(cell, label + "  " + value, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 15;
            text.resizeTextMaxSize = 27;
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
            layout.padding = new RectOffset(4, 4, 6, 6);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var content = CreatePanel(parent, "CharacterDetailGridContent", RoleDetailStoragePanelColor());
            var contentImage = content.GetComponent<Image>();
            if (contentImage != null)
            {
                contentImage.color = RoleDetailStoragePanelColor();
                contentImage.raycastTarget = false;
            }

            SetLayout(content, -1f, -1f, 1f, 1f);
            BuildCharacterSkillSkillPanel(content, character, showActions);

            BuildCharacterDetailBottomBar(parent, character, showActions, closeAction);
        }

        private void BuildCharacterDetailBottomBar(RectTransform parent, CharacterInstance character, bool showActions, UnityEngine.Events.UnityAction closeAction)
        {
            var actions = CreateContainer(parent, "CharacterDetailActions");
            SetLayout(actions, -1f, 132f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 0f;
            actionLayout.padding = new RectOffset(0, 0, 10, 8);
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = false;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;

            var upgradeAction = showActions
                ? new UnityEngine.Events.UnityAction(delegate { TrainRoleCharacter(character); })
                : closeAction;
            if (upgradeAction == null)
            {
                upgradeAction = delegate { };
            }

            if (!showActions)
            {
                var close = CreateCompactTextButton(actions, Tr("TXT_UI_CLOSE"), -1f, 50f, EmptyCardColor, upgradeAction);
                ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
                SetLayout(close.GetComponent<RectTransform>(), 244f, 112f, 0f, 0f);
                return;
            }

            actionLayout.spacing = 8f;
            var canAutoEquip = CanAutoEquipAnyInscription(character);
            var autoEquip = CreateCompactTextButton(
                actions,
                Tr("TXT_UI_CHARACTER_AUTO_EQUIP"),
                -1f,
                50f,
                canAutoEquip ? CardColor : EmptyCardColor,
                delegate { AutoEquipCharacterFromDetail(character); });
            autoEquip.gameObject.name = "CharacterDetailAutoEquipButton";
            autoEquip.interactable = canAutoEquip;
            ApplyDetailActionButtonFrame(autoEquip.GetComponent<RectTransform>());
            SetLayout(autoEquip.GetComponent<RectTransform>(), 112f, 112f, 0f, 0f);

            var upgrade = CreateDetailUpgradeButton(actions, character, upgradeAction);
            SetLayout(upgrade.GetComponent<RectTransform>(), 214f, 112f, 0f, 0f);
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

        private Button CreateDetailUpgradeButton(RectTransform parent, CharacterInstance character, UnityEngine.Events.UnityAction onClick)
        {
            var cap = runtime.Training.GetCharacterLevelCap(runtime.State);
            var maxed = character == null || character.Level >= cap;
            var materialId = maxed || character == null ? string.Empty : runtime.Training.GetElementMaterialItemId(character.Element);
            var materialCost = maxed ? 0 : runtime.Training.GetUpgradeMaterialCost(character.Level);
            var cost = maxed || materialCost > 0 ? 0 : runtime.Training.GetUpgradeGoldCost(character.Level);
            var canAffordMaterial = maxed || GetStackableItemCount(materialId) >= materialCost;
            var canAfford = !maxed && runtime.State.Gold >= cost && canAffordMaterial;
            var buttonObject = new GameObject("CharacterDetailUpgradeButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, 214f, 112f, 0f, 0f);
            var buttonImage = AddImage(buttonObject, maxed || !canAfford ? EmptyCardColor : AccentColor);
            ApplyPixelButtonSkin(buttonRect, buttonImage, ResolvePixelButtonStyle(maxed || !canAfford ? EmptyCardColor : AccentColor), PixelButtonSurface.Standard);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 9);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var costRow = CreateContainer(buttonRect, "UpgradeGoldCostRow");
            SetLayout(costRow, -1f, 42f, 1f, 0f);
            var costRowLayout = costRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            costRowLayout.childAlignment = TextAnchor.MiddleCenter;
            costRowLayout.childControlWidth = true;
            costRowLayout.childControlHeight = true;
            costRowLayout.childForceExpandWidth = false;

            var ticketFrame = CreatePanel(costRow, "UpgradeGoldTicketFrame", new Color(0.43f, 0.24f, 0.07f, 1f));
            SetLayout(ticketFrame, 176f, 38f, 0f, 0f);
            var ticketFrameImage = ticketFrame.GetComponent<Image>();
            ticketFrameImage.sprite = GetPixelButtonBodySprite();
            ticketFrameImage.type = Image.Type.Sliced;
            ticketFrameImage.raycastTarget = false;

            var ticket = CreatePanel(ticketFrame, "UpgradeGoldTicket", maxed ? new Color(0.34f, 0.30f, 0.20f, 1f) : new Color(0.94f, 0.62f, 0.16f, 1f));
            ticket.anchorMin = new Vector2(0f, 0f);
            ticket.anchorMax = new Vector2(1f, 1f);
            ticket.offsetMin = new Vector2(3f, 3f);
            ticket.offsetMax = new Vector2(-3f, -3f);
            var ticketImage = ticket.GetComponent<Image>();
            ticketImage.sprite = GetPixelButtonBodySprite();
            ticketImage.type = Image.Type.Sliced;
            ticketImage.raycastTarget = false;

            var costLayout = ticket.gameObject.AddComponent<HorizontalLayoutGroup>();
            costLayout.padding = new RectOffset(10, 10, 0, 0);
            costLayout.spacing = 5f;
            costLayout.childAlignment = TextAnchor.MiddleCenter;
            costLayout.childControlWidth = true;
            costLayout.childControlHeight = true;
            costLayout.childForceExpandWidth = false;
            if (maxed)
            {
                var maxText = AddText(ticket, Tr("TXT_UI_CHARACTER_LEVEL_MAX_BUTTON"), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                SetLayout(maxText.rectTransform, 124f, 28f, 0f, 0f);
                AddTextOutline(maxText);
            }
            else
            {
                if (materialCost > 0)
                {
                    AddIconImage(ticket, ResolveStackableItemIconKey(materialId), 20f);
                    var materialText = AddText(ticket, GameUiDisplayRules.FormatLargeNumber(materialCost), 18, FontStyle.Bold, canAffordMaterial ? TextColor : LockedTextColor(), TextAnchor.MiddleLeft);
                    materialText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    materialText.verticalOverflow = VerticalWrapMode.Truncate;
                    SetLayout(materialText.rectTransform, 54f, 28f, 0f, 0f);
                    AddTextOutline(materialText);
                }

                if (materialCost <= 0)
                {
                    AddIconImage(ticket, "gold", 20f);
                    var costText = AddText(ticket, GameUiDisplayRules.FormatLargeNumber(cost), 18, FontStyle.Bold, runtime.State.Gold >= cost ? TextColor : LockedTextColor(), TextAnchor.MiddleLeft);
                    costText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    costText.verticalOverflow = VerticalWrapMode.Truncate;
                    SetLayout(costText.rectTransform, 74f, 28f, 0f, 0f);
                    AddTextOutline(costText);
                }
            }

            var buttonLabel = maxed
                ? Tr("TXT_UI_CHARACTER_LEVEL_MAX_BUTTON")
                : materialCost > 0 ? Tr("TXT_UI_CHARACTER_BREAKTHROUGH_BUTTON") : Tr("TXT_UI_CHARACTER_UPGRADE_BUTTON");
            var labelText = AddText(buttonRect, buttonLabel, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(labelText.rectTransform, -1f, 36f, 1f, 0f);
            AddTextOutline(labelText);
            return button;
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
            grid.MinTitleHeight = 18f;
            grid.MaxTitleHeight = 22f;
            grid.CellSpacing = 7f;
            grid.CellScale = 1f;
            grid.TitleColumnWidth = 32f;
            grid.TitleColumnGap = 7f;
            grid.AlignTop = true;
            grid.padding = new RectOffset(4, 4, 6, 4);
            var showInscriptionSlots = character == null || string.IsNullOrWhiteSpace(character.EnemyType);
            grid.IncludeInscription = showInscriptionSlots;
            grid.IncludeEngraving = showInscriptionSlots;

            AddCharacterSkillGroupFrame(parent, "CharacterSkillGroupFrame");
            AddCharacterSkillSectionTitle(parent, "技能");
            for (var i = 0; i < 3; i++)
            {
                var skillId = character.SkillIds != null && i < character.SkillIds.Length ? character.SkillIds[i] : string.Empty;
                BuildCharacterSkillIconCell(parent, character, skillId, i);
            }

            if (showInscriptionSlots)
            {
                AddCharacterSkillGroupFrame(parent, "CharacterEquipmentGroupFrame");
                AddCharacterSkillSectionTitle(parent, Tr("TXT_UI_BAG_TAB_EQUIPMENT"));
                BuildCharacterInscriptionTab(parent, character, allowCultivation);

                AddCharacterSkillGroupFrame(parent, "CharacterEngravingGroupFrame");
                AddCharacterSkillSectionTitle(parent, Tr("TXT_UI_CHARACTER_SECTION_ENGRAVING"));
                BuildCharacterEngravingPlaceholders(parent);
            }
        }

        private void AddCharacterSkillGroupFrame(RectTransform parent, string name)
        {
            var frame = CreatePanel(parent, name, new Color(0.114f, 0.102f, 0.090f, 0.72f));
            var image = frame.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }

        private void AddCharacterSkillSectionTitle(RectTransform parent, string label)
        {
            var bar = CreatePanel(parent, "CharacterSkillSectionTitle", RoleDetailSectionTitleColor());
            var barImage = bar.GetComponent<Image>();
            barImage.sprite = GetPixelButtonBodySprite();
            barImage.type = Image.Type.Sliced;
            barImage.raycastTarget = false;
            var accent = CreatePanel(bar, "CharacterSkillSectionAccent", new Color(0.635f, 0.285f, 0.212f, 0.94f));
            accent.anchorMin = new Vector2(1f, 0.08f);
            accent.anchorMax = new Vector2(1f, 0.92f);
            accent.pivot = new Vector2(1f, 0.5f);
            accent.offsetMin = new Vector2(-3f, 0f);
            accent.offsetMax = new Vector2(0f, 0f);
            accent.GetComponent<Image>().raycastTarget = false;

            var title = AddCompactText(bar, FormatVerticalSectionTitle(label), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);
            title.raycastTarget = false;
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 16;
            title.resizeTextMaxSize = 22;
            title.lineSpacing = 0.86f;
            AddTextOutline(title);
        }

        private static string FormatVerticalSectionTitle(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(label.Length * 2);
            for (var i = 0; i < label.Length; i++)
            {
                if (char.IsWhiteSpace(label[i]))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }

                builder.Append(label[i]);
            }

            return builder.ToString();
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

        private void AddDetailCellSelectedState(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var glow = CreatePanel(parent, "DetailCellSelectedGlow", new Color(0.720f, 0.338f, 0.245f, 0.55f));
            glow.anchorMin = new Vector2(0.12f, 0f);
            glow.anchorMax = new Vector2(0.88f, 0f);
            glow.pivot = new Vector2(0.5f, 0f);
            glow.offsetMin = new Vector2(0f, 3f);
            glow.offsetMax = new Vector2(0f, 9f);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetPixelButtonBodySprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.raycastTarget = false;
            var glowLayout = glow.gameObject.AddComponent<LayoutElement>();
            glowLayout.ignoreLayout = true;
            glow.SetAsLastSibling();
        }

        private void AddRoleDetailCellInset(RectTransform parent, Color color)
        {
            if (parent == null)
            {
                return;
            }

            var wash = color;
            wash.a *= 0.60f;
            var inset = CreatePanel(parent, "RoleDetailCellWash", wash);
            inset.anchorMin = Vector2.zero;
            inset.anchorMax = Vector2.one;
            inset.offsetMin = new Vector2(2f, 2f);
            inset.offsetMax = new Vector2(-2f, -2f);
            var image = inset.GetComponent<Image>();
            image.raycastTarget = false;
            var layout = inset.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            inset.SetAsFirstSibling();
        }

        private static Color ResolveSkillStorageInsetColor(string skillId, bool selected)
        {
            if (selected)
            {
                return new Color(0.720f, 0.338f, 0.245f, 0.30f);
            }

            return string.IsNullOrWhiteSpace(skillId)
                ? new Color(0.140f, 0.120f, 0.100f, 0.26f)
                : new Color(0.580f, 0.455f, 0.285f, 0.16f);
        }

        private static Color ResolveInscriptionSlotInsetColor(string slotType, bool selected, bool levelReady, bool activated)
        {
            if (!levelReady)
            {
                return new Color(0.120f, 0.105f, 0.090f, 0.24f);
            }

            var color = ResolveInscriptionSlotTypeColor(slotType);
            var alpha = selected ? 0.24f : activated ? 0.14f : 0.09f;
            return new Color(
                0.240f + color.r * 0.10f,
                0.195f + color.g * 0.08f,
                0.155f + color.b * 0.06f,
                alpha);
        }

        private void ApplyDetailActionButtonFrame(RectTransform buttonRect)
        {
            var image = buttonRect.GetComponent<Image>();
            if (image != null)
            {
                ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(image.color), PixelButtonSurface.Standard);
            }
        }

        private void BuildCharacterSkillIconCell(RectTransform parent, CharacterInstance character, string skillId, int index)
        {
            var selected = selectedCharacterDetailInfoKind == "CharacterSkill" && selectedCharacterDetailSkillIndex == index;
            var card = CreateUiStorageSlot(parent, "SkillCell", selected ? RoleDetailSelectedCellColor() : RoleDetailStorageCellColor(), true, selected ? (Color?)AccentColor : null);
            ApplyDetailGridCellStyle(card);
            AddRoleDetailCellInset(card, ResolveSkillStorageInsetColor(skillId, selected));
            AddCardButton(card, delegate
            {
                SelectCharacterSkillDetail(skillId, index);
            });
            if (selected)
            {
                AddDetailCellSelectedState(card);
            }

            var cap = character == null ? 0 : Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, index));
            var level = character == null || string.IsNullOrWhiteSpace(skillId) ? 0 : Mathf.Clamp(CharacterSkillService.GetEffectiveSkillLevel(character, skillId), 0, cap);
            var icon = AddDetailSkillGridCellIcon(card, ResolveSkillIconKey(skillId));
            if (icon != null)
            {
                var iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(0.08f, 0.30f);
                iconRect.anchorMax = new Vector2(0.92f, 0.94f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;
            }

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

            var strip = CreatePanel(parent, "SkillNameLevelStrip", new Color(0.18f, 0.115f, 0.055f, 0.58f));
            strip.anchorMin = new Vector2(0f, 0f);
            strip.anchorMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0.5f, 0f);
            strip.offsetMin = new Vector2(5f, 4f);
            strip.offsetMax = new Vector2(-5f, 27f);
            var stripImage = strip.GetComponent<Image>();
            stripImage.sprite = GetPixelButtonBodySprite();
            stripImage.type = Image.Type.Sliced;
            stripImage.raycastTarget = false;

            var label = BuildSkillNameLevelLabel(skillId, level);
            var fontSize = ResolveSkillNameLevelFontSize(label);
            var text = AddCompactText(strip, label, fontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = fontSize;
            AddTextOutline(text);
        }

        private void BuildCharacterInscriptionTab(RectTransform parent, CharacterInstance character, bool allowCultivation)
        {
            character.EnsureInscriptionSlots();
            for (var i = 1; i <= CharacterSkillService.GetUnlockedInscriptionSlots(CharacterAttributeCalculator.MaxCharacterLevel); i++)
            {
                BuildInscriptionSlot(parent, character, i, allowCultivation, true);
            }
        }

        private void BuildCharacterEngravingPlaceholders(RectTransform parent)
        {
            for (var i = 0; i < 3; i++)
            {
                BuildCharacterEngravingPlaceholderSlot(parent);
            }
        }

        private void BuildCharacterEngravingPlaceholderSlot(RectTransform parent)
        {
            var slot = CreateUiStorageSlot(parent, "EngravingSlotPlaceholder", RoleDetailLockedCellColor(), false);
            ApplyDetailGridCellStyle(slot);
            AddRoleDetailCellInset(slot, new Color(0.30f, 0.22f, 0.15f, 0.22f));

            var gem = CreatePanel(slot, "EngravingSlotPlaceholderGem", new Color(0.54f, 0.26f, 0.58f, 0.48f));
            gem.anchorMin = Vector2.zero;
            gem.anchorMax = Vector2.one;
            gem.pivot = new Vector2(0.5f, 0.5f);
            gem.offsetMin = Vector2.zero;
            gem.offsetMax = Vector2.zero;
            gem.GetComponent<Image>().raycastTarget = false;
            var gemLayout = gem.gameObject.AddComponent<LayoutElement>();
            gemLayout.ignoreLayout = true;

            var text = AddCompactText(slot, Tr("TXT_UI_CHARACTER_ENGRAVING_PLACEHOLDER"), 19, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = 19;
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 0f);
            text.rectTransform.pivot = new Vector2(0.5f, 0f);
            text.rectTransform.offsetMin = new Vector2(6f, 6f);
            text.rectTransform.offsetMax = new Vector2(-6f, 28f);
            AddTextOutline(text);
        }

        private static void ApplyInscriptionPreviewGridLayout(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<DetailSquareGridLayout>();
            layout.Columns = 3;
            layout.Rows = 2;
            layout.Spacing = 5f;
            layout.padding = new RectOffset(0, 0, 0, 0);
        }

        private static int FindNextLockedInscriptionSlotIndex(CharacterInstance character)
        {
            if (character == null)
            {
                return -1;
            }

            for (var i = 1; i <= CharacterSkillService.GetUnlockedInscriptionSlots(CharacterAttributeCalculator.MaxCharacterLevel); i++)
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
            var slot = CreateUiStorageSlot(parent, "InscriptionSlot", selected ? ResolveSelectedInscriptionSlotBackgroundColor(slotType) : ResolveInscriptionSlotBackgroundColor(slotType, levelReady, activated), true, selected ? (Color?)AccentColor : null);
            if (allowCultivation && character != null)
            {
                tutorialInscriptionSlotRectByKey[TutorialInscriptionSlotKey(character.InstanceId, slotIndex)] = slot;
                if (IsTutorialInscriptionSlot(character, slotIndex))
                {
                    slot.name = "TutorialInscriptionSlot";
                }
            }

            ApplyDetailGridCellStyle(slot);
            AddRoleDetailCellInset(slot, ResolveInscriptionSlotInsetColor(slotType, selected, levelReady, activated));
            ApplyInscriptionSlotTypeFrame(slot, slotType, selected, levelReady);
            if (selected)
            {
                AddDetailCellSelectedState(slot);
            }

            var inscriptionBookId = FindInscriptionId(character, slotIndex);
            AddCardButton(slot, delegate
            {
                if (allowCultivation)
                {
                    HandleInscriptionSlotClick(character, slotIndex, activated);
                    return;
                }

                SelectCharacterSkillDetail(character, slotIndex, activated);
            });

            if (!levelReady)
            {
                var unlockText = AddCompactText(slot, unlockLevel + "级\n解锁", 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                unlockText.horizontalOverflow = HorizontalWrapMode.Wrap;
                unlockText.verticalOverflow = VerticalWrapMode.Truncate;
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
                autoText.verticalOverflow = VerticalWrapMode.Truncate;
                Stretch(autoText.rectTransform);
                autoText.rectTransform.offsetMin = new Vector2(6f, 6f);
                autoText.rectTransform.offsetMax = new Vector2(-6f, -6f);
                AddTextOutline(autoText);
                return;
            }

            if (string.IsNullOrWhiteSpace(inscriptionBookId))
            {
                AddEmptyInscriptionSlotPlaceholder(slot, slotType);
                AddRedDotIfActive(slot, RedDotRuleCharacterEquipmentSlotUpgradeAvailable, character, slotIndex);
                return;
            }

            AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(inscriptionBookId));
            AddRedDotIfActive(slot, RedDotRuleCharacterEquipmentSlotUpgradeAvailable, character, slotIndex);
        }

        private void AddEmptyInscriptionSlotPlaceholder(RectTransform parent, string slotType)
        {
            if (parent == null)
            {
                return;
            }

            var icon = AddDetailGridCellIcon(parent, ResolveInscriptionSlotPartIconKey(slotType), 0f);
            if (icon != null)
            {
                icon.color = new Color(0.720f, 0.650f, 0.520f, 0.55f);
            }
        }

        private static string ResolveInscriptionSlotPartIconKey(string slotType)
        {
            switch (slotType)
            {
                case "Weapon":
                    return "part_weapon";
                case "Top":
                    return "part_armor";
                case "Bottom":
                    return "part_leggings";
                case "Shoes":
                    return "part_boots";
                case "Hands":
                    return "part_bracer";
                case "Accessory":
                    return "part_necklace";
                default:
                    return "part_talisman";
            }
        }

        private void HandleInscriptionSlotClick(CharacterInstance character, int slotIndex, bool activated)
        {
            if (character == null)
            {
                return;
            }

            if (!activated)
            {
                SelectCharacterSkillDetail(character, slotIndex, false);
                return;
            }

            var slot = FindInscriptionSlot(character, slotIndex);
            if (slot == null || string.IsNullOrWhiteSpace(slot.InscriptionInstanceId))
            {
                ShowInscriptionSlotPicker(character, slotIndex, false);
                return;
            }

            ShowEquippedInscriptionDetail(character, slotIndex);
        }

        private static Color ResolveInscriptionSlotBackgroundColor(string slotType, bool levelReady, bool activated)
        {
            var color = ResolveInscriptionSlotTypeColor(slotType);
            if (!levelReady)
            {
                return RoleDetailLockedCellColor();
            }

            var alpha = activated ? 0.12f : 0.08f;
            return new Color(
                0.245f + color.r * alpha,
                0.204f + color.g * alpha,
                0.168f + color.b * alpha,
                0.96f);
        }

        private static Color ResolveSelectedInscriptionSlotBackgroundColor(string slotType)
        {
            var color = ResolveInscriptionSlotTypeColor(slotType);
            return new Color(
                0.560f + color.r * 0.06f,
                0.247f + color.g * 0.05f,
                0.184f + color.b * 0.04f,
                0.98f);
        }

        private void ApplyInscriptionSlotTypeFrame(RectTransform slot, string slotType, bool selected, bool levelReady)
        {
            var frame = CreatePanel(slot, "InscriptionSlotTypeBand", TransparentColor);
            frame.anchorMin = new Vector2(0f, 1f);
            frame.anchorMax = new Vector2(1f, 1f);
            frame.pivot = new Vector2(0.5f, 1f);
            frame.offsetMin = new Vector2(10f, -6f);
            frame.offsetMax = new Vector2(-10f, -3f);
            var image = frame.GetComponent<Image>();
            var typeColor = ResolveInscriptionSlotTypeColor(slotType);
            image.color = selected ? new Color(0.720f, 0.338f, 0.245f, 0.76f) : new Color(typeColor.r, typeColor.g, typeColor.b, levelReady ? 0.38f : 0.18f);
            image.raycastTarget = false;
        }

        private static Color ResolveInscriptionSlotTypeColor(string slotType)
        {
            if (!string.IsNullOrWhiteSpace(slotType))
            {
                if (slotType.EndsWith("Attack", StringComparison.Ordinal))
                {
                    return new Color(0.88f, 0.28f, 0.18f, 1f);
                }

                if (slotType.EndsWith("Defense", StringComparison.Ordinal))
                {
                    return new Color(0.22f, 0.58f, 0.95f, 1f);
                }

                if (slotType.EndsWith("Support", StringComparison.Ordinal))
                {
                    return new Color(0.25f, 0.82f, 0.36f, 1f);
                }
            }

            switch (slotType)
            {
                case "Attack":
                    return new Color(0.88f, 0.28f, 0.18f, 1f);
                case "Defense":
                    return new Color(0.22f, 0.58f, 0.95f, 1f);
                case "Support":
                    return new Color(0.25f, 0.82f, 0.36f, 1f);
                case "Weapon":
                case "Top":
                case "Bottom":
                case "Shoes":
                case "Hands":
                case "Accessory":
                case "Universal":
                    return new Color(0.95f, 0.72f, 0.22f, 1f);
                default:
                    return new Color(0.62f, 0.52f, 0.38f, 1f);
            }
        }

        private Image AddDetailGridCellIcon(RectTransform parent, string iconKey)
        {
            return AddDetailGridCellIcon(parent, iconKey, 0f);
        }

        private Image AddDetailSkillGridCellIcon(RectTransform parent, string iconKey)
        {
            var image = AddDetailGridCellIcon(parent, iconKey, 0f);
            if (image != null)
            {
                image.preserveAspect = false;
            }

            return image;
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
            return CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex);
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
                    return !string.IsNullOrWhiteSpace(slot.InscriptionInstanceId)
                        ? slot.InscriptionInstanceId
                        : string.Empty;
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

        private void SelectRoleTriTagDetail(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            if (selectedCharacterDetailInfoKind == "RoleTriTag")
            {
                ClearSelectedCharacterDetailInfo();
                RefreshAll();
                return;
            }

            selectedCharacterDetailInfoKind = "RoleTriTag";
            selectedCharacterDetailInfoId = string.Empty;
            selectedCharacterDetailSkillIndex = -1;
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

            if (selectedCharacterDetailInfoKind == "RoleTriTag")
            {
                return FullCharacterName(character);
            }

            if (selectedCharacterDetailInfoKind == "Inscription")
            {
                if (string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
                {
                    return "装备栏位 " + selectedCharacterDetailSkillIndex;
                }

                return FormatInscriptionName(selectedCharacterDetailInfoId);
            }

            return FullCharacterName(character);
        }

        private string ResolveSelectedCharacterDetailDescription(CharacterInstance character)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                var cap = Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, selectedCharacterDetailSkillIndex));
                var level = Mathf.Clamp(CharacterSkillService.GetEffectiveSkillLevel(character, selectedCharacterDetailInfoId), 0, cap);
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
                        return "当前栏位尚未穿戴装备。";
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
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "InscriptionWriteMask", new Color(0f, 0f, 0f, 0.50f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var bagSlotSize = CalculateReferenceInscriptionBookBagSlotSize();
            var writeGridWidth = CalculateInscriptionBookWriteGridWidth(bagSlotSize);
            var panelWidth = writeGridWidth + 48f;
            var panel = CreateUiModalPanel(modalLayer, "InscriptionWritePanel");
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
            var text = AddText(panel, "技能等级与装备栏位随角色等级自动提升", 26, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        private void BuildSkillGrowthButton(RectTransform parent, CharacterInstance character, int skillIndex)
        {
            var skillId = character.SkillIds != null && skillIndex < character.SkillIds.Length ? character.SkillIds[skillIndex] : string.Empty;
            var level = string.IsNullOrWhiteSpace(skillId) ? 0 : CharacterSkillService.GetEffectiveSkillLevel(character, skillId);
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

            var beforeStats = CalculateDisplayedFinalStats(character);
            var result = runtime.TrainCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("升级失败：" + FormatTrainingReason(result.Reason));
                RefreshAll();
                return;
            }

            var afterStats = CalculateDisplayedFinalStats(character);
            SaveGameSilently();
            AddLog(result.MaterialCost > 0
                ? "升级 Lv." + result.NewLevel + " 材料 " + result.MaterialCost
                : "升级 Lv." + result.NewLevel + " 金" + result.GoldCost, false);
            MarkRoleLevelFeedback(character.InstanceId, result.NewLevel, BuildCharacterStatDelta(beforeStats, afterStats), result.BreakthroughEquipmentTier > 0);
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
                AddLog("重置失败：" + FormatTrainingReason(result.Reason));
                RefreshAll();
                return;
            }

            SaveGameSilently();
            AddLog("重置 Lv.1 返金" + result.GoldRefund, false);
            RefreshAll();
        }

        private void BuildRoleCharacterCard(RectTransform parent, CharacterInstance character, bool selected)
        {
            var unit = BuildCharacterDisplayUnit(character);
            unit.RosterReferenceText = BuildRoleRosterReferenceText(character);
            var card = BuildCharacterRosterCard(parent, unit, delegate { SelectRoleCharacter(character); }, selected);
            if (character != null && !string.IsNullOrWhiteSpace(character.ModelId))
            {
                card.name = GetRoleRosterCardRectName(character.ModelId);
                roleRosterCardByModelId[character.ModelId] = card;
            }

            AddCharacterEquipmentRedDotIfActive(card, character);
        }

        private string BuildRoleRosterReferenceText(CharacterInstance character)
        {
            return character == null ? "" : GameUiDisplayRules.FormatLargeNumber(Mathf.RoundToInt(CalculateDisplayedRatingScore(character)));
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

            var rating = CalculateDisplayedRatingScore(right).CompareTo(CalculateDisplayedRatingScore(left));
            if (rating != 0)
            {
                return rating;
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

        private sealed class RoleLevelUpParticle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Start;
            public Vector2 End;
            public Color Color;
            public float Delay;
            public float Lifetime;
            public float Rotation;
            public float StartScale;
            public float EndScale;
            public bool IsSpiralLight;
            public bool IsAbsorbedEquipment;
            public float SpiralPhase;
            public float SpiralRadius;
        }
    }
}

