using System;
using System.Collections.Generic;
using SuperTower.Runtime;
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
        private void BuildInscriptionBookBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "InscriptionBookBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var bag = runtime.State.Inscriptions ?? new List<InscriptionInstance>();
            var grid = CreatePanel(panel, "InscriptionBookBagGrid", new Color(0.045f, 0.033f, 0.022f, 0.88f));
            SetLayout(grid, -1f, -1f, 1f, 1f);
            var gridElement = grid.GetComponent<LayoutElement>();
            gridElement.minHeight = 760f;
            var gridImage = grid.GetComponent<Image>();
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            gridImage.raycastTarget = false;
            var gridLayout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            gridLayout.Columns = InscriptionBookBagColumns;
            gridLayout.Spacing = InscriptionBookBagSpacing;
            gridLayout.padding = new RectOffset((int)InscriptionBookBagHorizontalPadding, (int)InscriptionBookBagHorizontalPadding, 18, 18);

            var visibleSlotCount = Math.Max(30, Mathf.CeilToInt(Math.Max(1, bag.Count) / (float)InscriptionBookBagColumns) * InscriptionBookBagColumns);
            foreach (var book in bag)
            {
                BuildInscriptionBookBagSlot(grid, book);
            }

            for (var index = bag.Count; index < visibleSlotCount; index++)
            {
                BuildInscriptionBookBagSlot(grid, null);
            }

            if (bag.Count <= 0)
            {
                var emptyHint = AddStyledText(grid, Tr("TXT_UI_BAG_EQUIPMENT_EMPTY"), 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.Body, UiTextSurface.Dark);
                emptyHint.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
                emptyHint.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
                emptyHint.rectTransform.offsetMin = Vector2.zero;
                emptyHint.rectTransform.offsetMax = Vector2.zero;
                emptyHint.raycastTarget = false;
            }
        }

        private void BuildInscriptionBookBagSlot(RectTransform parent, InscriptionInstance book)
        {
            var qualityId = ResolveInscriptionBookQualityId(book);
            var hasBook = book != null;
            var slot = CreatePanel(parent, "InscriptionBookBagSlot", hasBook ? new Color(0.145f, 0.098f, 0.055f, 1f) : new Color(0.105f, 0.074f, 0.043f, 0.96f));
            var slotImage = slot.GetComponent<Image>();
            slotImage.sprite = GetBattleCardShapeSprite();
            slotImage.type = Image.Type.Sliced;
            slotImage.raycastTarget = hasBook;
            if (hasBook)
            {
                AddCardButton(slot, delegate { ShowInscriptionBookDetail(book); });
            }

            var iconKey = ResolveInscriptionBookIconKey(book);
            var inset = CreatePanel(slot, "InscriptionBookSlotInset", new Color(0.025f, 0.018f, 0.012f, hasBook ? 0.20f : 0.34f));
            inset.anchorMin = new Vector2(0.08f, 0.08f);
            inset.anchorMax = new Vector2(0.92f, 0.92f);
            inset.offsetMin = Vector2.zero;
            inset.offsetMax = Vector2.zero;
            inset.GetComponent<Image>().raycastTarget = false;

            var icon = CreatePanel(slot, "InscriptionBookIcon", hasBook ? QualityColor(qualityId) : new Color(0f, 0f, 0f, 0f));
            icon.anchorMin = new Vector2(0.5f, 0.5f);
            icon.anchorMax = new Vector2(0.5f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.sizeDelta = new Vector2(56f, 56f);
            icon.anchoredPosition = Vector2.zero;
            icon.offsetMin = Vector2.zero;
            icon.offsetMax = Vector2.zero;
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = GetBattleCardShapeSprite();
            iconImage.type = Image.Type.Sliced;
            iconImage.raycastTarget = false;
            if (hasBook && icons.TryGetValue(iconKey, out var sprite))
            {
                iconImage.sprite = sprite;
                iconImage.color = Color.white;
                iconImage.preserveAspect = true;
                iconImage.type = Image.Type.Simple;
            }

        }

        private string ResolveInscriptionBookIconKey(InscriptionInstance book)
        {
            return book == null ? "book" : ResolveInscriptionTemplateIconKey(book.TemplateId);
        }

        private void ShowInscriptionBookDetail(InscriptionInstance book)
        {
            ShowInscriptionDetailModal(
                CreateInscriptionDetailView(book, null, false),
                "InscriptionBookDetail",
                HideDetailModal,
                book == null ? null : new List<InscriptionDetailAction>
                {
                    new InscriptionDetailAction(Tr("TXT_INSCRIPTION_UPGRADE_BUTTON"), AccentColor, delegate { UpgradeBagInscription(book.InstanceId); }),
                    new InscriptionDetailAction(Tr("TXT_UI_CLOSE"), CardColor, HideDetailModal),
                });
        }

        private void ShowInscriptionDetailModal(
            InscriptionDetailView inscription,
            string modalName,
            UnityEngine.Events.UnityAction maskAction,
            List<InscriptionDetailAction> actions)
        {
            if (modalLayer == null || inscription == null)
            {
                return;
            }

            OpenModalLayer();

            var namePrefix = string.IsNullOrWhiteSpace(modalName) ? "InscriptionDetail" : modalName;
            var mask = CreatePanel(modalLayer, namePrefix + "Mask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(maskAction ?? HideDetailModal);

            var hasActions = actions != null && actions.Count > 0;
            var displayQualityId = GetInscriptionDisplayQualityId(inscription);
            var panel = CreatePanel(modalLayer, namePrefix + "Panel", PanelColor);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            var panelWidth = 720f;
            var panelHeight = hasActions ? 700f : 580f;
            panel.sizeDelta = new Vector2(panelWidth, panelHeight);
            panel.anchoredPosition = hasActions ? new Vector2(0f, 0f) : new Vector2(0f, 52f);

            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = GetBattleCardShapeSprite();
            panelImage.type = Image.Type.Sliced;

            var header = CreatePanel(panel, "InscriptionDetailHeader", new Color(0.085f, 0.058f, 0.032f, 0.78f));
            header.GetComponent<Image>().raycastTarget = false;
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(22f, -116f);
            header.offsetMax = new Vector2(-22f, -20f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.padding = new RectOffset(12, 12, 10, 10);
            headerLayout.spacing = 12f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;

            var iconFrameColor = QualityColor(displayQualityId);
            iconFrameColor.a = 0.72f;
            var iconFrame = CreatePanel(header, "InscriptionDetailIconFrame", iconFrameColor);
            SetFixedLayout(iconFrame, 76f, 76f);
            var iconImage = iconFrame.GetComponent<Image>();
            iconImage.sprite = GetBattleCardShapeSprite();
            iconImage.type = Image.Type.Sliced;
            iconImage.raycastTarget = false;
            var iconLayout = iconFrame.gameObject.AddComponent<VerticalLayoutGroup>();
            iconLayout.padding = new RectOffset(6, 6, 6, 6);
            iconLayout.childAlignment = TextAnchor.MiddleCenter;
            iconLayout.childControlWidth = false;
            iconLayout.childControlHeight = false;
            AddIconImage(iconFrame, ResolveInscriptionTemplateIconKey(inscription.TemplateId), 62f);

            var qualityBadge = CreatePanel(header, "InscriptionDetailQuality", new Color(0.035f, 0.026f, 0.018f, 0.62f));
            qualityBadge.GetComponent<Image>().raycastTarget = false;
            SetFixedLayout(qualityBadge, 66f, 76f);
            var qualityText = AddText(qualityBadge, displayQualityId, 30, FontStyle.Bold, QualityColor(displayQualityId), TextAnchor.MiddleCenter);
            Stretch(qualityText.rectTransform);

            var titleStack = CreateContainer(header, "InscriptionDetailTitleStack");
            SetLayout(titleStack, -1f, 76f, 1f, 0f);
            var titleLayout = titleStack.gameObject.AddComponent<VerticalLayoutGroup>();
            titleLayout.spacing = 0f;
            titleLayout.childControlWidth = true;
            titleLayout.childControlHeight = false;

            var title = AddText(titleStack, FormatInscriptionTitle(inscription), 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetFixedHeightLayout(title.rectTransform, 42f);
            var subtitle = AddText(titleStack, FormatInscriptionType(inscription.InscriptionType) + "装备", 30, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            SetFixedHeightLayout(subtitle.rectTransform, 34f);

            var closeHotZone = CreateContainer(header, "InscriptionDetailCloseHotZone");
            SetFixedLayout(closeHotZone, 68f, 68f);
            var closeHit = closeHotZone.gameObject.AddComponent<Image>();
            closeHit.color = TransparentColor;
            closeHit.raycastTarget = true;
            AddCardButton(closeHotZone, maskAction ?? HideDetailModal);
            var closeText = AddText(closeHotZone, "×", 38, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(closeText.rectTransform);
            AddTextOutline(closeText);

            var body = CreatePanel(panel, "InscriptionDetailBody", new Color(0.055f, 0.040f, 0.026f, 0.58f));
            body.GetComponent<Image>().raycastTarget = false;
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(22f, hasActions ? 124f : 22f);
            body.offsetMax = new Vector2(-22f, -132f);
            var bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.padding = new RectOffset(10, 10, 10, 10);
            bodyLayout.spacing = 14f;
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandHeight = false;

            var statLines = BuildInscriptionStatLines(inscription);
            AddInscriptionDetailSection(body, "属性", statLines);

            var resonanceLines = BuildInscriptionResonanceLines(inscription);
            if (resonanceLines.Count > 0)
            {
                AddInscriptionDetailSection(body, "套装效果", resonanceLines);
            }

            var specialEffect = FormatInscriptionSpecialEffect(inscription);
            if (!string.IsNullOrWhiteSpace(specialEffect))
            {
                AddInscriptionDetailSection(body, "限定特效", new[] { specialEffect });
            }

            if (!hasActions)
            {
                return;
            }

            var actionRow = CreateContainer(panel, "InscriptionDetailActions");
            actionRow.anchorMin = new Vector2(0.5f, 0f);
            actionRow.anchorMax = new Vector2(0.5f, 0f);
            actionRow.pivot = new Vector2(0.5f, 0f);
            actionRow.sizeDelta = new Vector2(374f, 82f);
            actionRow.anchoredPosition = new Vector2(0f, 22f);
            var actionLayout = actionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 18f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = false;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;

            foreach (var action in actions)
            {
                if (action == null || string.IsNullOrWhiteSpace(action.Label))
                {
                    continue;
                }

                var button = CreateInscriptionDetailActionButton(actionRow, action.Label, 178f, 82f, action.Color, action.OnClick);
                if (IsTutorialInscriptionEquipAction(action))
                {
                    tutorialInscriptionEquipButtonRect = button.GetComponent<RectTransform>();
                }

                ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
            }
        }

        private bool IsTutorialInscriptionEquipAction(InscriptionDetailAction action)
        {
            if (action == null || runtime == null || runtime.State == null)
            {
                return false;
            }

            var step = ResolveTutorialStep();
            return GetTutorialAction(step).Kind == TutorialActionKind.ConfirmInscriptionEquip
                && action.Color == AccentColor;
        }

        private Button CreateInscriptionDetailActionButton(RectTransform parent, string label, float width, float height, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, height, 0f, 0f);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Standard);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, onClick);

            var text = AddStyledText(buttonRect, label, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Button);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12f, 8f);
            text.rectTransform.offsetMax = new Vector2(-12f, -8f);
            ApplyButtonTextFit(text, 28, 22);
            return button;
        }

        private sealed class InscriptionDetailView
        {
            public string InstanceId;
            public string TemplateId;
            public string FamilyId;
            public string InscriptionType;
            public string QualityId;
            public string MainStat;
            public float MainValue;
            public string MainTier;
            public string SubStat1;
            public float SubValue1;
            public string SubTier1;
            public string SubStat2;
            public float SubValue2;
            public string SubTier2;
            public string SubStat3;
            public float SubValue3;
            public string SubTier3;
            public string SubStat4;
            public float SubValue4;
            public string SubTier4;
            public string RuneRarity;
            public int UpgradeLevel;
            public int SlotNumber;
            public string BonusConditionType;
            public string BonusConditionValue;
            public string ExclusiveCharacterModelId;
            public string SpecialEffectId;
            public float SpecialEffectValue;
            public CharacterInstance EquippedCharacter;
            public bool ShowReplaceWarning;
        }

        private sealed class InscriptionDetailAction
        {
            public string Label;
            public Color Color;
            public UnityEngine.Events.UnityAction OnClick;

            public InscriptionDetailAction(string label, Color color, UnityEngine.Events.UnityAction onClick)
            {
                Label = label;
                Color = color;
                OnClick = onClick;
            }
        }

        private void UpgradeBagInscription(string inscriptionInstanceId)
        {
            if (runtime == null || string.IsNullOrWhiteSpace(inscriptionInstanceId))
            {
                return;
            }

            var result = runtime.UpgradeInscription(inscriptionInstanceId);
            AddLog(result.Success ? Tr("TXT_INSCRIPTION_UPGRADE_SUCCESS") : result.Reason, !result.Success);
            if (result.Success)
            {
                SaveGameSilently();
                RefreshAll();
                var inscription = FindBagInscription(inscriptionInstanceId);
                if (inscription != null)
                {
                    ShowInscriptionBookDetail(inscription);
                }
            }
        }

        private void ShowInscriptionOverwriteConfirm(
            CharacterInstance character,
            int slotIndex,
            InscriptionInstance inscription,
            bool replacing)
        {
            if (modalLayer == null || character == null || inscription == null)
            {
                return;
            }

            if (suppressInscriptionOverwriteWarningThisLogin)
            {
                EquipInscriptionToSlot(character, slotIndex, inscription.InstanceId, replacing);
                return;
            }

            OpenModalLayer();
            var skipWarning = false;

            var mask = CreatePanel(modalLayer, "InscriptionOverwriteConfirmMask", new Color(0f, 0f, 0f, 0.64f));
            Stretch(mask);
            AddCardButton(mask, delegate { ShowBagInscriptionDetailForSlot(character, slotIndex, inscription, replacing); });

            var panel = CreatePanel(modalLayer, "InscriptionOverwriteConfirmPanel", PanelColor);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(680f, 360f);
            panel.anchoredPosition = Vector2.zero;
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = GetBattleCardShapeSprite();
            panelImage.type = Image.Type.Sliced;

            var title = AddStyledText(panel, Tr("TXT_INSCRIPTION_OVERWRITE_CONFIRM_TITLE"), 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Dark);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(28f, -80f);
            title.rectTransform.offsetMax = new Vector2(-28f, -18f);

            var message = AddStyledText(panel, Tr("TXT_INSCRIPTION_OVERWRITE_CONFIRM_MESSAGE"), 28, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, UiTextStyle.Body, UiTextSurface.Dark);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            message.verticalOverflow = VerticalWrapMode.Overflow;
            message.lineSpacing = 1.32f;
            message.rectTransform.anchorMin = new Vector2(0f, 1f);
            message.rectTransform.anchorMax = new Vector2(1f, 1f);
            message.rectTransform.offsetMin = new Vector2(42f, -184f);
            message.rectTransform.offsetMax = new Vector2(-42f, -94f);

            var toggleRow = CreateContainer(panel, "InscriptionOverwriteSkipToggle");
            toggleRow.anchorMin = new Vector2(0f, 0f);
            toggleRow.anchorMax = new Vector2(1f, 0f);
            toggleRow.pivot = new Vector2(0.5f, 0f);
            toggleRow.offsetMin = new Vector2(42f, 108f);
            toggleRow.offsetMax = new Vector2(-42f, 158f);
            var toggleHit = toggleRow.gameObject.AddComponent<Image>();
            toggleHit.color = TransparentColor;
            toggleHit.raycastTarget = true;
            var toggleButton = toggleRow.gameObject.AddComponent<Button>();
            toggleButton.targetGraphic = toggleHit;
            var toggleBox = CreatePanel(toggleRow, "InscriptionOverwriteSkipBox", CardColor);
            toggleBox.anchorMin = new Vector2(0f, 0.5f);
            toggleBox.anchorMax = new Vector2(0f, 0.5f);
            toggleBox.pivot = new Vector2(0f, 0.5f);
            toggleBox.sizeDelta = new Vector2(42f, 42f);
            toggleBox.anchoredPosition = Vector2.zero;
            var toggleMark = AddStyledText(toggleBox, "", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
            Stretch(toggleMark.rectTransform);
            var toggleText = AddStyledText(toggleRow, Tr("TXT_INSCRIPTION_OVERWRITE_SKIP_THIS_LOGIN"), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.Body, UiTextSurface.Dark);
            toggleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            toggleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            toggleText.rectTransform.offsetMin = new Vector2(54f, 0f);
            toggleText.rectTransform.offsetMax = Vector2.zero;
            toggleButton.onClick.AddListener(delegate
            {
                skipWarning = !skipWarning;
                toggleMark.text = skipWarning ? "✓" : string.Empty;
            });

            var actions = CreateContainer(panel, "InscriptionOverwriteConfirmActions");
            actions.anchorMin = new Vector2(0.5f, 0f);
            actions.anchorMax = new Vector2(0.5f, 0f);
            actions.pivot = new Vector2(0.5f, 0f);
            actions.sizeDelta = new Vector2(376f, 72f);
            actions.anchoredPosition = new Vector2(0f, 24f);
            var actionsLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionsLayout.spacing = 18f;
            actionsLayout.childControlWidth = true;
            actionsLayout.childControlHeight = true;
            actionsLayout.childForceExpandWidth = false;
            actionsLayout.childAlignment = TextAnchor.MiddleCenter;

            CreateInscriptionDetailActionButton(actions, Tr("TXT_INSCRIPTION_OVERWRITE_CONFIRM_OK"), 178f, 72f, AccentColor, delegate
            {
                if (skipWarning)
                {
                    suppressInscriptionOverwriteWarningThisLogin = true;
                }

                EquipInscriptionToSlot(character, slotIndex, inscription.InstanceId, replacing);
            });
            CreateInscriptionDetailActionButton(actions, Tr("TXT_INSCRIPTION_OVERWRITE_CONFIRM_CANCEL"), 178f, 72f, CardColor, delegate
            {
                ShowBagInscriptionDetailForSlot(character, slotIndex, inscription, replacing);
            });
        }

        private static InscriptionDetailView CreateInscriptionDetailView(InscriptionInstance inscription, CharacterInstance equippedCharacter, bool showReplaceWarning)
        {
            if (inscription == null)
            {
                return null;
            }

            return new InscriptionDetailView
            {
                InstanceId = inscription.InstanceId,
                TemplateId = inscription.TemplateId,
                FamilyId = inscription.FamilyId,
                InscriptionType = inscription.InscriptionType,
                QualityId = inscription.QualityId,
                MainStat = inscription.MainStat,
                MainValue = inscription.MainValue,
                MainTier = inscription.MainTier,
                SubStat1 = inscription.SubStat1,
                SubValue1 = inscription.SubValue1,
                SubTier1 = inscription.SubTier1,
                SubStat2 = inscription.SubStat2,
                SubValue2 = inscription.SubValue2,
                SubTier2 = inscription.SubTier2,
                SubStat3 = inscription.SubStat3,
                SubValue3 = inscription.SubValue3,
                SubTier3 = inscription.SubTier3,
                SubStat4 = inscription.SubStat4,
                SubValue4 = inscription.SubValue4,
                SubTier4 = inscription.SubTier4,
                RuneRarity = inscription.RuneRarity,
                UpgradeLevel = inscription.UpgradeLevel,
                SlotNumber = inscription.SlotNumber,
                BonusConditionType = inscription.BonusConditionType,
                BonusConditionValue = inscription.BonusConditionValue,
                ExclusiveCharacterModelId = inscription.ExclusiveCharacterModelId,
                SpecialEffectId = inscription.SpecialEffectId,
                SpecialEffectValue = inscription.SpecialEffectValue,
                EquippedCharacter = equippedCharacter,
                ShowReplaceWarning = showReplaceWarning,
            };
        }

        private static InscriptionDetailView CreateInscriptionDetailView(InscriptionSlotState slot, CharacterInstance equippedCharacter, bool showReplaceWarning)
        {
            if (slot == null)
            {
                return null;
            }

            return new InscriptionDetailView
            {
                InstanceId = slot.InscriptionInstanceId,
                TemplateId = slot.TemplateId,
                FamilyId = slot.FamilyId,
                InscriptionType = slot.InscriptionType,
                QualityId = slot.QualityId,
                MainStat = slot.MainStat,
                MainValue = slot.MainValue,
                MainTier = slot.MainTier,
                SubStat1 = slot.SubStat1,
                SubValue1 = slot.SubValue1,
                SubTier1 = slot.SubTier1,
                SubStat2 = slot.SubStat2,
                SubValue2 = slot.SubValue2,
                SubTier2 = slot.SubTier2,
                SubStat3 = slot.SubStat3,
                SubValue3 = slot.SubValue3,
                SubTier3 = slot.SubTier3,
                SubStat4 = slot.SubStat4,
                SubValue4 = slot.SubValue4,
                SubTier4 = slot.SubTier4,
                RuneRarity = slot.RuneRarity,
                UpgradeLevel = slot.UpgradeLevel,
                SlotNumber = slot.SlotNumber,
                BonusConditionType = slot.BonusConditionType,
                BonusConditionValue = slot.BonusConditionValue,
                ExclusiveCharacterModelId = slot.ExclusiveCharacterModelId,
                SpecialEffectId = slot.SpecialEffectId,
                SpecialEffectValue = slot.SpecialEffectValue,
                EquippedCharacter = equippedCharacter,
                ShowReplaceWarning = showReplaceWarning,
            };
        }

        private string FormatInscriptionName(InscriptionInstance inscription)
        {
            if (inscription != null && runtime.Store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var record))
            {
                return inscription.QualityId + " " + runtime.Language.Get(record.NameTextId);
            }

            return inscription == null ? "装备" : ShortId(inscription.InstanceId);
        }

        private string FormatInscriptionTitle(InscriptionInstance inscription)
        {
            return FormatInscriptionTitle(CreateInscriptionDetailView(inscription, null, false));
        }

        private string FormatInscriptionTitle(InscriptionDetailView inscription)
        {
            if (inscription != null && runtime.Store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var record))
            {
                var name = runtime.Language.Get(record.NameTextId);
                if (string.IsNullOrWhiteSpace(name))
                {
                    return ShortId(inscription.TemplateId);
                }

                var displayQualityId = GetInscriptionDisplayQualityId(inscription);
                return !string.IsNullOrWhiteSpace(inscription.QualityId)
                    && !string.Equals(displayQualityId, inscription.QualityId, StringComparison.Ordinal)
                    && name.StartsWith(inscription.QualityId, StringComparison.Ordinal)
                        ? displayQualityId + name.Substring(inscription.QualityId.Length)
                        : name;
            }

            return inscription == null ? "装备" : ShortId(inscription.InstanceId);
        }

        private string FormatInscriptionEffect(InscriptionInstance inscription)
        {
            if (inscription == null)
            {
                return string.Empty;
            }

            var parts = new List<string>
            {
                FormatInscriptionType(inscription.InscriptionType),
            };
            if (!string.IsNullOrWhiteSpace(inscription.MainStat))
            {
                parts.Add(FormatInscriptionStatWithTier(inscription.MainStat, inscription.MainValue, inscription.MainTier));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat1))
            {
                parts.Add(FormatInscriptionStatWithTier(inscription.SubStat1, inscription.SubValue1, inscription.SubTier1) + FormatInscriptionConditionSuffix(inscription, 1));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat2))
            {
                parts.Add(FormatInscriptionStatWithTier(inscription.SubStat2, inscription.SubValue2, inscription.SubTier2) + FormatInscriptionConditionSuffix(inscription, 2));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat3))
            {
                parts.Add(FormatInscriptionStatWithTier(inscription.SubStat3, inscription.SubValue3, inscription.SubTier3) + FormatInscriptionConditionSuffix(inscription, 3));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat4))
            {
                parts.Add(FormatInscriptionStatWithTier(inscription.SubStat4, inscription.SubValue4, inscription.SubTier4));
            }

            var specialEffect = FormatInscriptionSpecialEffect(inscription);
            if (!string.IsNullOrWhiteSpace(specialEffect))
            {
                parts.Add(specialEffect);
            }

            parts.AddRange(BuildInscriptionResonanceLines(inscription));

            return string.Join("  ", parts);
        }

        private void AddInscriptionDetailSection(RectTransform parent, string title, IEnumerable<string> lines)
        {
            var visibleLines = new List<string>();
            if (lines != null)
            {
                foreach (var line in lines)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        visibleLines.Add(line);
                    }
                }
            }

            var lineCount = Math.Max(1, visibleLines.Count);
            var lineHeight = 42f;
            var height = 54f + lineCount * lineHeight + 12f;
            var section = CreatePanel(parent, "InscriptionDetail" + title, new Color(0.13f, 0.095f, 0.058f, 0.98f));
            SetFixedHeightLayout(section, height);
            var sectionImage = section.GetComponent<Image>();
            sectionImage.sprite = GetBattleCardShapeSprite();
            sectionImage.type = Image.Type.Sliced;
            sectionImage.raycastTarget = false;

            var titleText = AddText(section, title, 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.rectTransform.offsetMin = new Vector2(16f, -40f);
            titleText.rectTransform.offsetMax = new Vector2(-16f, -8f);
            AddTextOutline(titleText);

            var bodyText = AddText(section, string.Join("\n", visibleLines), 25, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            bodyText.supportRichText = true;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.lineSpacing = 1.36f;
            bodyText.rectTransform.anchorMin = Vector2.zero;
            bodyText.rectTransform.anchorMax = Vector2.one;
            bodyText.rectTransform.offsetMin = new Vector2(16f, 12f);
            bodyText.rectTransform.offsetMax = new Vector2(-16f, -48f);
            AddTextOutline(bodyText);
        }

        private List<string> BuildInscriptionStatLines(InscriptionInstance inscription)
        {
            return BuildInscriptionStatLines(CreateInscriptionDetailView(inscription, null, false));
        }

        private List<string> BuildInscriptionStatLines(InscriptionDetailView inscription)
        {
            var lines = new List<string>();
            if (inscription == null)
            {
                return lines;
            }

            lines.Add("+" + Math.Max(0, inscription.UpgradeLevel) + "  " + FormatRuneRarityText(inscription.RuneRarity));

            if (!string.IsNullOrWhiteSpace(inscription.MainStat))
            {
                lines.Add(FormatInscriptionStatWithTier(inscription.MainStat, inscription.MainValue, inscription.MainTier));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat1))
            {
                lines.Add(FormatInscriptionStatWithTier(inscription.SubStat1, inscription.SubValue1, inscription.SubTier1) + FormatInscriptionConditionSuffix(inscription, 1));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat2))
            {
                lines.Add(FormatInscriptionStatWithTier(inscription.SubStat2, inscription.SubValue2, inscription.SubTier2) + FormatInscriptionConditionSuffix(inscription, 2));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat3))
            {
                lines.Add(FormatInscriptionStatWithTier(inscription.SubStat3, inscription.SubValue3, inscription.SubTier3) + FormatInscriptionConditionSuffix(inscription, 3));
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat4))
            {
                lines.Add(FormatInscriptionStatWithTier(inscription.SubStat4, inscription.SubValue4, inscription.SubTier4));
            }

            return lines;
        }

        private string FormatRuneRarityText(string rarity)
        {
            switch (rarity)
            {
                case "Affix0": return Tr("TXT_INSCRIPTION_AFFIX_COUNT_0");
                case "Affix1": return Tr("TXT_INSCRIPTION_AFFIX_COUNT_1");
                case "Affix2": return Tr("TXT_INSCRIPTION_AFFIX_COUNT_2");
                case "Affix3": return Tr("TXT_INSCRIPTION_AFFIX_COUNT_3");
                case "Legend": return "传说";
                case "Hero": return "英雄";
                case "Rare": return "稀有";
                case "Magic": return "魔法";
                case "Normal": return "普通";
                default: return "普通";
            }
        }

        private List<string> BuildInscriptionResonanceLines(InscriptionInstance inscription)
        {
            return BuildInscriptionResonanceLines(CreateInscriptionDetailView(inscription, null, false));
        }

        private List<string> BuildInscriptionResonanceLines(InscriptionDetailView inscription)
        {
            var lines = new List<string>();
            if (inscription == null
                || runtime == null
                || runtime.Store == null
                || !runtime.Store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var book)
                || string.IsNullOrWhiteSpace(book.ResonanceId)
                || !runtime.Store.InscriptionResonanceById.TryGetValue(book.ResonanceId, out var resonance)
                || resonance == null
                || !resonance.Enabled)
            {
                return lines;
            }

            var name = runtime.Language.Get(resonance.NameTextId);
            if (string.IsNullOrWhiteSpace(name))
            {
                name = ShortId(resonance.Id);
            }

            var twoPiece = FormatInscriptionResonanceEffect("2件", resonance.Effect2, resonance.Value2);
            if (!string.IsNullOrWhiteSpace(twoPiece))
            {
                lines.Add(name);
                lines.Add(twoPiece);
            }

            var fourPiece = FormatInscriptionResonanceEffect("4件", resonance.Effect4, resonance.Value4);
            if (!string.IsNullOrWhiteSpace(fourPiece))
            {
                if (lines.Count == 0)
                {
                    lines.Add(name);
                }

                lines.Add(fourPiece);
            }

            return lines.Count > 1 ? lines : new List<string>();
        }

        private static int CountInscriptionStatLines(InscriptionDetailView inscription)
        {
            if (inscription == null)
            {
                return 0;
            }

            var count = string.IsNullOrWhiteSpace(inscription.MainStat) ? 0 : 1;
            if (!string.IsNullOrWhiteSpace(inscription.SubStat1))
            {
                count++;
            }

            if (!string.IsNullOrWhiteSpace(inscription.SubStat2))
            {
                count++;
            }

            return count;
        }

        private static string GetInscriptionDisplayQualityId(InscriptionDetailView inscription)
        {
            var statCount = CountInscriptionStatLines(inscription);
            if (statCount <= 1)
            {
                return "R";
            }

            if (statCount == 2)
            {
                return "SR";
            }

            return string.Equals(inscription?.QualityId, "UR", StringComparison.Ordinal) ? "UR" : "SSR";
        }

        private string FormatInscriptionResonanceEffect(string pieceLabel, string effect, float value)
        {
            if (string.IsNullOrWhiteSpace(effect) || Mathf.Approximately(value, 0f))
            {
                return string.Empty;
            }

            if (string.Equals(effect, "FinalDamageTakenPercent", StringComparison.Ordinal) && value < 0f)
            {
                return pieceLabel + "：" + FormatInscriptionResonanceStatName(effect) + "降低 " + FormatPercentOneDecimal(Mathf.Abs(value));
            }

            if (IsPlainInscriptionResonanceEffect(effect))
            {
                return pieceLabel + "：" + FormatInscriptionResonanceStatName(effect);
            }

            return pieceLabel + "：" + FormatInscriptionResonanceStatName(effect) + " +" + FormatInscriptionStatValue(effect, value);
        }

        private static bool IsPlainInscriptionResonanceEffect(string effect)
        {
            return string.Equals(effect, "BattleStartImmunity", StringComparison.Ordinal)
                || string.Equals(effect, "FatalEndureOnce", StringComparison.Ordinal);
        }

        private string FormatInscriptionResonanceStatName(string effect)
        {
            switch (effect)
            {
                case "FinalDamageDealtPercent": return "造成伤害";
                case "LifestealPercent": return "吸血";
                case "DefensePiercePercent": return "易伤";
                case "CounterChance": return "反击概率";
                case "FinalDamageTakenPercent": return "受到伤害";
                case "ResistShield": return "抵抗护盾";
                case "StunChance": return "眩晕概率";
                case "DebuffSuccessHeal": return "减益成功治疗";
                case "OpeningActionGauge": return "开场行动条";
                case "BattleStartShieldHp": return "战斗开始获得护盾";
                case "BattleStartImmunity": return "战斗开始获得免疫";
                case "HighHpDamageDealtPercent": return "攻击高生命目标伤害";
                case "CriticalChaseChance": return "暴击后概率追击";
                case "DebuffResistDamagePower": return "减益被抵抗后追加伤害";
                case "HealingCritRateScale": return "治疗暴击率继承";
                case "HealingCritDamageScale": return "治疗暴击伤害继承";
                case "FatalEndureOnce": return "首次致命伤害保留1点生命";
                case "CounterAtkDownChance": return "反击后概率弱攻";
                case "StunChanceOnHit": return "攻击时概率眩晕";
                default: return FormatInscriptionStatName(effect);
            }
        }

        private string FormatInscriptionSpecialEffect(InscriptionInstance inscription)
        {
            return FormatInscriptionSpecialEffect(CreateInscriptionDetailView(inscription, null, false));
        }

        private string FormatInscriptionSpecialEffect(InscriptionDetailView inscription)
        {
            if (inscription == null
                || !string.Equals(inscription.QualityId, "UR", StringComparison.Ordinal)
                || ResolveSkillPlusIndex(inscription.SpecialEffectId) <= 0
                || inscription.SpecialEffectValue <= 0f)
            {
                return string.Empty;
            }

            var skillIndex = ResolveSkillPlusIndex(inscription.SpecialEffectId);
            var active = inscription.EquippedCharacter != null
                && string.Equals(inscription.BonusConditionType, "Family", StringComparison.Ordinal)
                && string.Equals(inscription.BonusConditionValue, FamilyPrestigeService.GetFamilyId(inscription.EquippedCharacter.ModelId), StringComparison.Ordinal);
            return ColorText(FormatSkillLevelPlusSpecialText(FormatFamilyName(inscription.BonusConditionValue), skillIndex, inscription.SpecialEffectValue), new Color(1f, 0.25f, 0.82f, 1f))
                + (inscription.EquippedCharacter == null ? string.Empty : active ? Lang("TXT_INSCRIPTION_CONDITION_ACTIVE", "（已激活）") : Lang("TXT_INSCRIPTION_CONDITION_INACTIVE", "（未激活）"));
        }

        private string FormatInscriptionLandingSlots(CharacterInstance character, string inscriptionInstanceId)
        {
            var slots = GetInscriptionLandingSlotIndexes(character, inscriptionInstanceId);
            if (string.IsNullOrWhiteSpace(inscriptionInstanceId))
            {
                return "先选一件装备";
            }

            if (slots.Count == 0)
            {
                return "没有可落入的已激活槽";
            }

            return "随机落入：" + string.Join("/", slots);
        }

        private bool CanSelectedBookLandInSlot(string inscriptionInstanceId, string slotType)
        {
            var inscription = FindBagInscription(inscriptionInstanceId);
            if (inscription == null)
            {
                return false;
            }

            return InventoryService.CanWriteToSlot(inscription.InscriptionType, slotType);
        }

        private List<string> GetInscriptionLandingSlotIndexes(CharacterInstance character, string inscriptionInstanceId)
        {
            var result = new List<string>();
            var inscription = FindBagInscription(inscriptionInstanceId);
            if (character == null
                || inscription == null)
            {
                return result;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null || !slot.Unlocked)
                {
                    continue;
                }

                var slotType = string.IsNullOrWhiteSpace(slot.SlotType)
                    ? CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex)
                    : slot.SlotType;
                if (InventoryService.CanWriteToSlot(inscription.InscriptionType, slotType))
                {
                    result.Add(slot.SlotIndex.ToString());
                }
            }

            return result;
        }

        private string FormatInscriptionName(string inscriptionInstanceId)
        {
            var inscription = FindBagInscription(inscriptionInstanceId);
            if (inscription != null)
            {
                return FormatInscriptionName(inscription);
            }

            if (!string.IsNullOrWhiteSpace(inscriptionInstanceId)
                && runtime.Store.InscriptionBookById.TryGetValue(inscriptionInstanceId, out var record))
            {
                return runtime.Language.Get(record.NameTextId);
            }

            return string.IsNullOrWhiteSpace(inscriptionInstanceId) ? "装备" : ShortId(inscriptionInstanceId);
        }

        private InscriptionInstance FindBagInscription(string inscriptionInstanceId)
        {
            if (runtime == null || runtime.State == null || runtime.State.Inscriptions == null || string.IsNullOrWhiteSpace(inscriptionInstanceId))
            {
                return null;
            }

            foreach (var inscription in runtime.State.Inscriptions)
            {
                if (inscription != null && inscription.InstanceId == inscriptionInstanceId)
                {
                    return inscription;
                }
            }

            return null;
        }

        private string FormatInscriptionSlotDetail(CharacterInstance character, int slotIndex)
        {
            if (character == null)
            {
                return string.Empty;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null || slot.SlotIndex != slotIndex)
                {
                    continue;
                }

                var lines = new List<string>();
                lines.Add("槽位：" + FormatInscriptionType(slot.SlotType));
                if (!string.IsNullOrWhiteSpace(slot.InscriptionInstanceId))
                {
                    lines.Add("装备：" + FormatInscriptionName(slot.InscriptionInstanceId));
                }

                lines.Add(FormatInscriptionStatWithTier(slot.MainStat, slot.MainValue, slot.MainTier));
                if (!string.IsNullOrWhiteSpace(slot.SubStat1))
                {
                    lines.Add(FormatInscriptionStatWithTier(slot.SubStat1, slot.SubValue1, slot.SubTier1) + FormatInscriptionConditionSuffix(character, slot, 1));
                }

                if (!string.IsNullOrWhiteSpace(slot.SubStat2))
                {
                    lines.Add(FormatInscriptionStatWithTier(slot.SubStat2, slot.SubValue2, slot.SubTier2) + FormatInscriptionConditionSuffix(character, slot, 2));
                }

                if (!string.IsNullOrWhiteSpace(slot.SubStat3))
                {
                    lines.Add(FormatInscriptionStatWithTier(slot.SubStat3, slot.SubValue3, slot.SubTier3) + FormatInscriptionConditionSuffix(character, slot, 3));
                }

                if (!string.IsNullOrWhiteSpace(slot.SubStat4))
                {
                    lines.Add(FormatInscriptionStatWithTier(slot.SubStat4, slot.SubValue4, slot.SubTier4));
                }

                var specialEffect = FormatInscriptionSpecialEffect(slot, character);
                if (!string.IsNullOrWhiteSpace(specialEffect))
                {
                    lines.Add(specialEffect);
                }

                lines.Add("穿戴后无法取下，只能被新装备覆盖。");
                return string.Join("\n", lines);
            }

            return string.Empty;
        }

        private static string FormatInscriptionType(string type)
        {
            switch (type)
            {
                case "Attack": return "攻击";
                case "Defense": return "防御";
                case "Support": return "辅助";
                case "Universal": return "通用";
                case "Weapon": return "武器";
                case "Top": return "上衣";
                case "Bottom": return "裤子";
                case "Shoes": return "鞋子";
                case "Hands": return "手部";
                case "Accessory": return "装饰";
                case "WeaponAttack": return "刀剑";
                case "WeaponDefense": return "盾牌";
                case "WeaponSupport": return "法杖";
                case "TopAttack": return "战衣";
                case "TopDefense": return "重甲";
                case "TopSupport": return "法袍";
                case "BottomAttack": return "战裤";
                case "BottomDefense": return "护腿";
                case "BottomSupport": return "长裙";
                case "ShoesAttack": return "战靴";
                case "ShoesDefense": return "护胫";
                case "ShoesSupport": return "轻履";
                case "HandsAttack": return "手套";
                case "HandsDefense": return "护腕";
                case "HandsSupport": return "手镯";
                case "AccessoryAttack": return "戒指";
                case "AccessoryDefense": return "项链";
                case "AccessorySupport": return "饰品";
                default: return "通用";
            }
        }

        private string FormatInscriptionStat(string stat, float value)
        {
            return FormatInscriptionStatName(stat) + " +" + FormatInscriptionStatValue(stat, value);
        }

        private string FormatInscriptionStatWithTier(string stat, float value, string tier)
        {
            var text = FormatInscriptionStat(stat, value);
            var tag = FormatInscriptionTierTag(tier);
            return string.IsNullOrWhiteSpace(tag) ? text : tag + " " + text;
        }

        private static string FormatInscriptionTierTag(string tier)
        {
            var normalized = NormalizeInscriptionTier(tier);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return string.Empty;
            }

            return "<color=#" + ColorUtility.ToHtmlStringRGB(InscriptionTierTagColor(normalized)) + ">[" + normalized + "]</color>";
        }

        private static string NormalizeInscriptionTier(string tier)
        {
            if (string.IsNullOrWhiteSpace(tier))
            {
                return string.Empty;
            }

            var normalized = ExtractInscriptionTierName(tier);
            switch (normalized)
            {
                case "S":
                case "A":
                case "B":
                case "C":
                    return normalized;
                default:
                    return string.Empty;
            }
        }

        private static Color InscriptionTierTagColor(string tier)
        {
            switch (tier)
            {
                case "S": return new Color(1f, 0.84f, 0.28f, 1f);
                case "A": return new Color(0.76f, 0.42f, 1f, 1f);
                case "B": return new Color(0.28f, 0.72f, 1f, 1f);
                case "C": return new Color(0.66f, 0.82f, 0.54f, 1f);
                default: return Color.white;
            }
        }

        private static string ColorText(string text, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
        }

        private string FormatSkillLevelPlusSpecialText(string familyName, int skillIndex, float value)
        {
            return string.Format(
                Tr("TXT_INSCRIPTION_SPECIAL_SKILL_LEVEL_PLUS"),
                familyName,
                skillIndex,
                Math.Max(1, Mathf.RoundToInt(value)));
        }

        private string FormatInscriptionStatName(string stat)
        {
            switch (stat)
            {
                case "HpPercent": return "生命";
                case "AtkPercent": return "攻击";
                case "SpdPercent": return "速度";
                case "SpdFlat": return "速度";
                case "CritRate": return "暴击";
                case "CritDamage": return Tr("TXT_UI_STAT_MASTERY");
                case "Accuracy": return "命中";
                case "Resistance": return "抵抗";
                case "ElementAdvantage": return Tr("TXT_UI_STAT_ELEMENT_ADVANTAGE");
                default: return ShortId(stat);
            }
        }

        private string FormatInscriptionStatValue(string stat, float value)
        {
            return stat == "SpdFlat" ? value.ToString("F1") : FormatPercentOneDecimal(value);
        }

        private string FormatInscriptionSpecialEffect(InscriptionSlotState slot, CharacterInstance character)
        {
            if (slot == null
                || !string.Equals(slot.QualityId, "UR", StringComparison.Ordinal)
                || ResolveSkillPlusIndex(slot.SpecialEffectId) <= 0
                || slot.SpecialEffectValue <= 0f)
            {
                return string.Empty;
            }

            var skillIndex = ResolveSkillPlusIndex(slot.SpecialEffectId);
            var active = character != null
                && string.Equals(slot.BonusConditionType, "Family", StringComparison.Ordinal)
                && string.Equals(slot.BonusConditionValue, FamilyPrestigeService.GetFamilyId(character.ModelId), StringComparison.Ordinal);
            return ColorText(FormatSkillLevelPlusSpecialText(FormatFamilyName(slot.BonusConditionValue), skillIndex, slot.SpecialEffectValue), new Color(1f, 0.25f, 0.82f, 1f))
                + (active ? Lang("TXT_INSCRIPTION_CONDITION_ACTIVE", "（已激活）") : Lang("TXT_INSCRIPTION_CONDITION_INACTIVE", "（未激活）"));
        }

        private string FormatInscriptionConditionSuffix(CharacterInstance character, InscriptionSlotState slot, int affixIndex)
        {
            if (slot == null || !IsConditionalInscriptionAffix(slot, affixIndex))
            {
                return string.Empty;
            }

            var scope = ParseInscriptionAffixScope(GetInscriptionAffixTier(slot, affixIndex));
            var active = IsInscriptionConditionMatched(character, scope.Type, scope.Value);
            return "  " + FormatConditionLabel(scope.Type, scope.Value)
                + (active ? Lang("TXT_INSCRIPTION_CONDITION_ACTIVE", "（已激活）") : character == null ? string.Empty : Lang("TXT_INSCRIPTION_CONDITION_INACTIVE", "（未激活）"));
        }

        private string FormatInscriptionConditionSuffix(InscriptionInstance inscription, int affixIndex)
        {
            return FormatInscriptionConditionSuffix(CreateInscriptionDetailView(inscription, null, false), affixIndex);
        }

        private string FormatInscriptionConditionSuffix(InscriptionDetailView inscription, int affixIndex)
        {
            if (inscription == null || !IsConditionalInscriptionAffix(inscription, affixIndex))
            {
                return string.Empty;
            }

            var scope = ParseInscriptionAffixScope(GetInscriptionAffixTier(inscription, affixIndex));
            var active = IsInscriptionConditionMatched(inscription.EquippedCharacter, scope.Type, scope.Value);
            return "  " + FormatConditionLabel(scope.Type, scope.Value)
                + (active ? Lang("TXT_INSCRIPTION_CONDITION_ACTIVE", "（已激活）") : inscription.EquippedCharacter == null ? string.Empty : Lang("TXT_INSCRIPTION_CONDITION_INACTIVE", "（未激活）"));
        }

        private static bool IsConditionalInscriptionAffix(InscriptionSlotState slot, int affixIndex)
        {
            return IsScopedAffix(GetInscriptionAffixTier(slot, affixIndex));
        }

        private static bool IsConditionalInscriptionAffix(InscriptionDetailView inscription, int affixIndex)
        {
            return IsScopedAffix(GetInscriptionAffixTier(inscription, affixIndex));
        }

        private static string GetInscriptionAffixTier(InscriptionSlotState slot, int affixIndex)
        {
            if (slot == null)
            {
                return string.Empty;
            }

            return affixIndex == 1 ? slot.SubTier1 : affixIndex == 2 ? slot.SubTier2 : affixIndex == 3 ? slot.SubTier3 : slot.SubTier4;
        }

        private static string GetInscriptionAffixTier(InscriptionDetailView inscription, int affixIndex)
        {
            if (inscription == null)
            {
                return string.Empty;
            }

            return affixIndex == 1 ? inscription.SubTier1 : affixIndex == 2 ? inscription.SubTier2 : affixIndex == 3 ? inscription.SubTier3 : inscription.SubTier4;
        }

        private static bool IsScopedAffix(string tier)
        {
            var scope = ParseInscriptionAffixScope(tier);
            return !string.IsNullOrWhiteSpace(scope.Type);
        }

        private static (string Type, string Value) ParseInscriptionAffixScope(string tier)
        {
            if (string.IsNullOrWhiteSpace(tier))
            {
                return (string.Empty, string.Empty);
            }

            var trimmed = tier.Trim();
            var splitIndex = trimmed.IndexOf('|');
            if (splitIndex >= 0 && splitIndex < trimmed.Length - 1)
            {
                trimmed = trimmed.Substring(splitIndex + 1);
            }

            var separator = trimmed.IndexOf(':');
            if (separator <= 0 || separator >= trimmed.Length - 1)
            {
                return (string.Empty, string.Empty);
            }

            return (trimmed.Substring(0, separator), trimmed.Substring(separator + 1));
        }

        private static string ExtractInscriptionTierName(string tier)
        {
            if (string.IsNullOrWhiteSpace(tier))
            {
                return string.Empty;
            }

            var trimmed = tier.Trim();
            var splitIndex = trimmed.IndexOf('|');
            if (splitIndex >= 0)
            {
                trimmed = trimmed.Substring(0, splitIndex);
            }

            return trimmed.ToUpperInvariant();
        }

        private static int ResolveSkillPlusIndex(string specialEffectId)
        {
            switch (specialEffectId)
            {
                case "Skill1LevelPlus": return 1;
                case "Skill2LevelPlus": return 2;
                case "Skill3LevelPlus": return 3;
                default: return 0;
            }
        }

        private static bool IsInscriptionConditionMatched(CharacterInstance character, InscriptionSlotState slot)
        {
            if (character == null || slot == null)
            {
                return false;
            }

            return IsInscriptionConditionMatched(character, slot.BonusConditionType, slot.BonusConditionValue);
        }

        private static bool IsInscriptionConditionMatched(CharacterInstance character, string conditionType, string conditionValue)
        {
            if (character == null)
            {
                return false;
            }

            switch (conditionType)
            {
                case "Profession":
                    return string.Equals(conditionValue, character.Profession, StringComparison.Ordinal);
                case "Element":
                    return string.Equals(conditionValue, character.Element, StringComparison.Ordinal);
                case "Family":
                    return string.Equals(conditionValue, FamilyPrestigeService.GetFamilyId(character.ModelId), StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        private string FormatConditionLabel(string conditionType, string conditionValue)
        {
            switch (conditionType)
            {
                case "Profession":
                    return FormatProfession(conditionValue);
                case "Element":
                    return FormatElement(conditionValue);
                case "Family":
                    return FormatFamilyName(conditionValue);
                default:
                    return string.IsNullOrWhiteSpace(conditionValue) ? "条件" : ShortId(conditionValue);
            }
        }

        private string FormatFamilyName(string familyId)
        {
            if (string.IsNullOrWhiteSpace(familyId) || runtime == null || runtime.Store == null)
            {
                return string.IsNullOrWhiteSpace(familyId) ? Lang("TXT_INSCRIPTION_CONDITION_FALLBACK_FAMILY", "指定家族") : ShortId(familyId);
            }

            foreach (var model in runtime.Store.CharacterModels)
            {
                if (model == null || model.IsMonster || FamilyPrestigeService.GetFamilyId(model.Id) != familyId)
                {
                    continue;
                }

                var prefix = runtime.Language.Get(model.PrefixTextId);
                return string.IsNullOrWhiteSpace(prefix) ? ShortId(familyId) : StripElementPrefix(prefix) + Lang("TXT_INSCRIPTION_CONDITION_FAMILY_SUFFIX", "家族");
            }

            return ShortId(familyId);
        }

        private string FormatProfession(string profession)
        {
            switch (profession)
            {
                case RuntimeGameRules.ProfessionDefense: return Lang("TXT_INSCRIPTION_CONDITION_PROFESSION_DEFENSE", "防御职业");
                case RuntimeGameRules.ProfessionAttack: return Lang("TXT_INSCRIPTION_CONDITION_PROFESSION_ATTACK", "攻击职业");
                case RuntimeGameRules.ProfessionSupport: return Lang("TXT_INSCRIPTION_CONDITION_PROFESSION_SUPPORT", "辅助职业");
                default: return Lang("TXT_INSCRIPTION_CONDITION_FALLBACK_PROFESSION", "指定职业");
            }
        }

        private string FormatElement(string element)
        {
            switch (element)
            {
                case RuntimeGameRules.ElementWater: return Lang("TXT_INSCRIPTION_CONDITION_ELEMENT_WATER", "水属性");
                case RuntimeGameRules.ElementFire: return Lang("TXT_INSCRIPTION_CONDITION_ELEMENT_FIRE", "火属性");
                case RuntimeGameRules.ElementWind: return Lang("TXT_INSCRIPTION_CONDITION_ELEMENT_WIND", "风属性");
                case RuntimeGameRules.ElementLight: return Lang("TXT_INSCRIPTION_CONDITION_ELEMENT_LIGHT", "光属性");
                case RuntimeGameRules.ElementDark: return Lang("TXT_INSCRIPTION_CONDITION_ELEMENT_DARK", "暗属性");
                default: return Lang("TXT_INSCRIPTION_CONDITION_FALLBACK_ELEMENT", "指定属性");
            }
        }

        private string Lang(string textId, string fallback)
        {
            if (runtime == null || runtime.Language == null || string.IsNullOrWhiteSpace(textId))
            {
                return fallback;
            }

            var value = runtime.Language.Get(textId);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private string FormatCharacterModelName(string modelId)
        {
            if (!string.IsNullOrWhiteSpace(modelId)
                && runtime != null
                && runtime.Store != null
                && runtime.Store.CharacterModelById.TryGetValue(modelId, out var model))
            {
                var name = runtime.Language.Get(model.NameTextId);
                return string.IsNullOrWhiteSpace(name) ? ShortId(modelId) : name;
            }

            return string.IsNullOrWhiteSpace(modelId) ? "指定角色" : ShortId(modelId);
        }

        private string ResolveInscriptionBookQualityId(InscriptionInstance book)
        {
            if (book != null)
            {
                return book.QualityId;
            }

            return RuntimeGameRules.InscriptionBookDefaultQualityId;
        }

        private string ResolveInscriptionBookQualityId(string inscriptionBookId)
        {
            if (!string.IsNullOrWhiteSpace(inscriptionBookId)
                && runtime.Store.InscriptionBookById.TryGetValue(inscriptionBookId, out var record))
            {
                return record.QualityId;
            }

            return RuntimeGameRules.InscriptionBookDefaultQualityId;
        }

        private static string FormatPercentOneDecimal(float value)
        {
            return (value * 100f).ToString("F1") + "%";
        }

        private static GridLayoutGroup AddBattleStyleUnitGrid(RectTransform parent, BattleStyleUnitGridMode mode)
        {
            var grid = parent.gameObject.AddComponent<GridLayoutGroup>();
            ApplyBattleStyleUnitGridLayout(grid, mode);
            if (mode == BattleStyleUnitGridMode.Board)
            {
                AddBattleStyleUnitGridFitter(parent);
            }

            return grid;
        }

        private static void ApplyBattleStyleUnitGridLayout(GridLayoutGroup grid, BattleStyleUnitGridMode mode)
        {
            if (grid == null)
            {
                return;
            }

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = BattleStyleUnitGridColumns;
            grid.cellSize = new Vector2(BattleCardGridWidth, BattleCardGridHeight);
            if (mode == BattleStyleUnitGridMode.Board)
            {
                grid.spacing = new Vector2(30f, BattleCardGridMinGap);
                grid.padding = new RectOffset(30, 30, (int)BattleCardGridMinGap, (int)BattleCardGridMinGap);
                grid.childAlignment = TextAnchor.MiddleCenter;
                return;
            }

            grid.spacing = new Vector2(BattleStyleUnitListGap, BattleStyleUnitListGap);
            grid.padding = new RectOffset(
                (int)BattleStyleUnitListGap,
                (int)BattleStyleUnitListGap,
                (int)BattleStyleUnitListGap,
                (int)BattleStyleUnitListGap);
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        private static void AddBattleStyleUnitGridFitter(RectTransform parent)
        {
            var fitter = parent.gameObject.AddComponent<BattleUnitGridFitter>();
            fitter.Columns = BattleStyleUnitGridColumns;
            fitter.Rows = BattleStyleUnitGridRows;
            fitter.MinGap = BattleCardGridMinGap;
            fitter.UseAspectRatio = false;
            fitter.CardWidthScale = BattleCardBattleWidthScale;
            fitter.CardHeightScale = BattleCardBattleHeightScale;
            fitter.TopPaddingWeight = 0.28f;
            fitter.RowGapWeight = 1f;
            fitter.BottomPaddingWeight = 0.22f;
            fitter.LogCellSize = true;
            fitter.DebugLabel = parent.name;
        }

        private static int CalculateBattleStyleUnitGridRows(int itemCount)
        {
            return Math.Max(1, (itemCount + BattleStyleUnitGridColumns - 1) / BattleStyleUnitGridColumns);
        }

        private static float CalculateBattleStyleUnitListHeight(int rowCount)
        {
            var rows = Math.Max(1, rowCount);
            return BattleStyleUnitListGap * 2f
                + rows * BattleCardGridHeight
                + Math.Max(0, rows - 1) * BattleStyleUnitListGap;
        }

        private Button CreateCompactIconButton(RectTransform parent, string label, string iconKey, float width, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, 64f, 0f, 0f);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Navigation);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            AddIconImage(buttonRect, iconKey, 34f);
            var text = AddCompactText(buttonRect, label, 24, FontStyle.Bold, color == AccentColor ? BackgroundColor : TextColor, TextAnchor.MiddleCenter);
            ApplyButtonTextFit(text, 24, 12);
            SetLayout(text.rectTransform, -1f, 46f, 1f, 0f);
            return button;
        }

        private void BuildFusionPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "合成台", "fusion");
            PruneFusionSelection();
            var firstMaterial = FindFusionMaterial(firstFusionMaterialId);
            var secondMaterial = FindFusionMaterial(secondFusionMaterialId);
            var materials = GetSelectedFusionMaterials();
            var workbench = CreatePanel(parent, "FusionWorkbench", CardColor);
            SetLayout(workbench, -1f, 250f, 1f, 0f);
            var layout = workbench.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            BuildWorkbenchSlot(workbench, "材料A", "fusion", firstMaterial != null ? ShortCharacterName(firstMaterial) : "未放入");
            BuildWorkbenchSlot(workbench, "+", "fusion", "");
            BuildWorkbenchSlot(workbench, "材料B", "fusion", secondMaterial != null ? ShortCharacterName(secondMaterial) : "未放入");

            var result = CreatePanel(parent, "FusionResult", materials.Count >= 2 ? AccentColor : EmptyCardColor);
            SetLayout(result, -1f, 180f, 1f, 0f);
            var resultLayout = result.gameObject.AddComponent<VerticalLayoutGroup>();
            resultLayout.padding = new RectOffset(16, 16, 18, 18);
            resultLayout.spacing = 8f;
            AddText(result, BuildFusionModeTitle(materials), 30, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            AddText(result, BuildFusionModeHint(materials), 24, FontStyle.Normal, materials.Count >= 2 ? BackgroundColor : MutedTextColor, TextAnchor.MiddleCenter);
            if (materials.Count >= 2)
            {
                CreateIconButton(result, "执行", "fusion", CardColor, FuseSelectedCharacters);
            }
            BuildFusionMaterialPicker(parent);
        }

        private void BuildSettingsPanel(RectTransform parent)
        {
            AddPlainSectionHeader(parent, Tr("TXT_UI_SETTINGS"));

            var shell = CreateContainer(parent, "SettingsMenuShell");
            SetFixedHeightLayout(shell, 570f);
            var shellLayout = shell.gameObject.AddComponent<VerticalLayoutGroup>();
            shellLayout.padding = new RectOffset(90, 90, 18, 12);
            shellLayout.spacing = 18f;
            shellLayout.childAlignment = TextAnchor.UpperCenter;
            shellLayout.childControlWidth = true;
            shellLayout.childControlHeight = true;
            shellLayout.childForceExpandWidth = true;
            shellLayout.childForceExpandHeight = false;

            BuildSettingsAccountPlate(shell);

            var grid = CreateContainer(shell, "SettingsMainActionGrid");
            SetFixedHeightLayout(grid, 266f);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 2;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            gridLayout.spacing = new Vector2(18f, 18f);
            gridLayout.cellSize = new Vector2(350f, 116f);

            var saveButton = CreateSettingsMenuButton(grid, Tr("TXT_UI_SAVE"), "save", CardColor, SaveGame);
            SetFixedLayout(saveButton.GetComponent<RectTransform>(), 350f, 116f);
            var loadButton = CreateSettingsMenuButton(grid, Tr("TXT_UI_LOAD"), "load", CardColor, LoadGame);
            SetFixedLayout(loadButton.GetComponent<RectTransform>(), 350f, 116f);
            var codexButton = CreateSettingsMenuButton(grid, Tr("TXT_UI_CODEX"), "nav_bag", AccentColor, ShowCodexModal);
            SetFixedLayout(codexButton.GetComponent<RectTransform>(), 350f, 116f);

            var dangerWrap = CreateContainer(shell, "SettingsDangerAction");
            SetFixedHeightLayout(dangerWrap, 102f);
            var dangerLayout = dangerWrap.gameObject.AddComponent<HorizontalLayoutGroup>();
            dangerLayout.padding = new RectOffset(0, 0, 8, 8);
            dangerLayout.childAlignment = TextAnchor.MiddleCenter;
            dangerLayout.childControlWidth = false;
            dangerLayout.childControlHeight = true;
            dangerLayout.childForceExpandWidth = false;
            dangerLayout.childForceExpandHeight = true;
            var dangerButton = CreateSettingsMenuButton(dangerWrap, Tr("TXT_UI_RESET_ACCOUNT"), "settings", ResolveDangerButtonColor(), ResetAccount);
            SetFixedLayout(dangerButton.GetComponent<RectTransform>(), 560f, 86f);
        }

        private void BuildSettingsAccountPlate(RectTransform parent)
        {
            var plate = CreatePanel(parent, "SettingsAccountPlate", new Color(0.24f, 0.17f, 0.095f, 0.96f));
            SetFixedHeightLayout(plate, 104f);
            var image = plate.GetComponent<Image>();
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;

            var layout = plate.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 10, 12);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = AddText(plate, Tr("TXT_UI_SETTINGS_ACCOUNT_STATUS"), 28, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 30f, 1f, 0f);
            AddTextOutline(title);

            var row = CreatePanel(plate, "SettingsAccountStatusRow", new Color(0.16f, 0.115f, 0.065f, 0.94f));
            SetLayout(row, -1f, 42f, 1f, 0f);
            var rowImage = row.GetComponent<Image>();
            rowImage.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Disabled);
            rowImage.type = Image.Type.Sliced;
            rowImage.raycastTarget = false;
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(18, 18, 3, 3);
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            var reputation = AddText(row, string.Format(Tr("TXT_UI_REPUTATION_VALUE"), runtime.State.LegionReputation + runtime.State.SeasonReputation), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            reputation.horizontalOverflow = HorizontalWrapMode.Wrap;
            reputation.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(reputation.rectTransform, -1f, 36f, 1f, 0f);
            AddTextOutline(reputation);
        }

        private Button CreateSettingsMenuButton(RectTransform parent, string label, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "SettingsMenuButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, -1f, -1f, 1f, 1f);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Standard);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, onClick ?? delegate { });

            var layout = buttonObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 24, 14, 14);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            AddIconImage(buttonRect, iconKey, 52f);
            var text = AddStyledText(buttonRect, label, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.Button, UiTextSurface.Button);
            SetLayout(text.rectTransform, -1f, 70f, 1f, 0f);
            ApplyButtonTextFit(text, 30, 22);
            return button;
        }

        private static Color ResolveDangerButtonColor()
        {
            return new Color(0.52f, 0.18f, 0.11f, 1f);
        }

        private RectTransform BuildBattleStatusBar(RectTransform card)
        {
            var bar = CreateContainer(card, "BattleStatusBar");
            var laneWidth = BattleCardBodyWidth / 6f;
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.offsetMin = new Vector2(-laneWidth, 0f);
            bar.offsetMax = Vector2.zero;

            var layout = bar.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.LowerCenter;

            for (var i = 0; i < 6; i++)
            {
                BuildBattleStatusEmptyCell(bar);
            }

            return bar;
        }

        private void BuildBattleStatusEmptyCell(RectTransform parent)
        {
            BuildBattleStatusEmptyCell(parent, BattleCardBodyWidth / 6f);
        }

        private void BuildBattleStatusEmptyCell(RectTransform parent, float size)
        {
            var cell = CreateContainer(parent, "StatusIconEmpty");
            SetFixedLayout(cell, size, size);
        }

        private RectTransform CreateCharacterRosterGrid(RectTransform parent, string name)
        {
            return CreateCharacterCardGrid(parent, name, CharacterCardProfile.Roster);
        }

        private RectTransform CreateCharacterCardGrid(RectTransform parent, string name, CharacterCardProfile profile)
        {
            var content = CreateScrollGrid(parent, name, -1f, CharacterRosterGridColumns);
            ApplyCharacterCardGridLayout(content.GetComponent<GridLayoutGroup>(), profile);
            return content;
        }

        private RectTransform BuildCharacterRosterCard(RectTransform parent, BattleDisplayUnit unit, UnityEngine.Events.UnityAction onClick, bool selected)
        {
            return BuildCharacterDisplayCard(parent, unit, onClick, selected, CharacterCardProfile.Roster);
        }

        private RectTransform BuildCharacterDisplayCard(
            RectTransform parent,
            BattleDisplayUnit unit,
            UnityEngine.Events.UnityAction onClick,
            bool selected,
            CharacterCardProfile profile)
        {
            var slot = CreatePanel(parent, "CharacterRosterSlot", TransparentColor);
            SetLayout(slot, -1f, -1f, 1f, 1f);
            var inner = CreateContainer(slot, "CharacterRosterCard");
            Stretch(inner);
            var innerPadding = profile == CharacterCardProfile.Roster ? CharacterRosterCellInnerPadding : 0f;
            inner.offsetMin = new Vector2(innerPadding, innerPadding);
            inner.offsetMax = new Vector2(-innerPadding, -innerPadding);
            BuildCharacterRosterCardVisual(inner, unit, onClick, profile, selected);
            if (selected)
            {
                BuildCharacterRosterSelectionState(inner);
            }

            return slot;
        }

        private void BuildCharacterRosterSelectionState(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            parent.localScale = Vector3.one * 1.02f;
            parent.anchoredPosition += new Vector2(0f, 4f);

            var wash = CreatePanel(parent, "SelectionCardWash", new Color(1f, 0.82f, 0.30f, 0.10f));
            Stretch(wash);
            wash.offsetMin = new Vector2(3f, 3f);
            wash.offsetMax = new Vector2(-3f, -3f);
            wash.GetComponent<Image>().raycastTarget = false;
            var washLayout = wash.gameObject.AddComponent<LayoutElement>();
            washLayout.ignoreLayout = true;

            var bottomLight = CreatePanel(parent, "SelectionBottomLight", new Color(1f, 0.78f, 0.22f, 0.58f));
            bottomLight.anchorMin = new Vector2(0f, 0f);
            bottomLight.anchorMax = new Vector2(1f, 0f);
            bottomLight.pivot = new Vector2(0.5f, 0f);
            bottomLight.offsetMin = new Vector2(12f, 4f);
            bottomLight.offsetMax = new Vector2(-12f, 8f);
            bottomLight.GetComponent<Image>().raycastTarget = false;
            var lightLayout = bottomLight.gameObject.AddComponent<LayoutElement>();
            lightLayout.ignoreLayout = true;

            var topSpark = CreatePanel(parent, "SelectionTopPixelLight", new Color(1f, 0.92f, 0.58f, 0.48f));
            topSpark.anchorMin = new Vector2(0.18f, 1f);
            topSpark.anchorMax = new Vector2(0.82f, 1f);
            topSpark.pivot = new Vector2(0.5f, 1f);
            topSpark.offsetMin = new Vector2(0f, -8f);
            topSpark.offsetMax = new Vector2(0f, -4f);
            topSpark.GetComponent<Image>().raycastTarget = false;
            var sparkLayout = topSpark.gameObject.AddComponent<LayoutElement>();
            sparkLayout.ignoreLayout = true;

            wash.SetAsLastSibling();
            topSpark.SetAsLastSibling();
            bottomLight.SetAsLastSibling();
        }

        private void BuildCharacterRosterCardVisual(RectTransform parent, BattleDisplayUnit unit, UnityEngine.Events.UnityAction onClick)
        {
            BuildCharacterRosterCardVisual(parent, unit, onClick, CharacterCardProfile.Roster, false);
        }

        private void BuildCharacterRosterCardVisual(
            RectTransform parent,
            BattleDisplayUnit unit,
            UnityEngine.Events.UnityAction onClick,
            CharacterCardProfile profile,
            bool selected = false)
        {
            var spec = GetCharacterCardSpec(profile);
            var card = CreatePanel(parent, unit.UnitId, TransparentColor);
            SetLayout(card, -1f, -1f, 1f, 1f);
            Stretch(card);
            UseCenterScalePivot(card);
            if (onClick != null)
            {
                AddCardButton(card, onClick);
            }

            var visualRoot = CreateContainer(card, "CodexCardVisual");
            Stretch(visualRoot);
            if (profile == CharacterCardProfile.Roster)
            {
                BuildCharacterRosterNotebookBorder(visualRoot, unit, selected);
            }
            else
            {
                BuildBattleUnitQualityBorder(visualRoot, unit);
            }

            var bodyColor = ResolveCharacterDisplayCardBodyColor(unit, profile, selected);
            var body = CreatePanel(visualRoot, "CodexCardBody", bodyColor);
            Stretch(body);
            ApplyBattleCardShape(body, bodyColor);
            body.GetComponent<Image>().raycastTarget = false;

            BuildCharacterRosterCardBackground(body, unit, selected, profile);
            BuildCharacterRosterCardTopRow(body, unit, spec, selected, profile);
            BuildCharacterRosterCardFigure(body, unit, spec, selected);
            BuildCharacterRosterReferenceBar(body, unit, profile);
        }

        private void BuildCharacterRosterReferenceBar(RectTransform parent, BattleDisplayUnit unit, CharacterCardProfile profile)
        {
            if (profile != CharacterCardProfile.Roster
                || unit == null
                || string.IsNullOrWhiteSpace(unit.RosterReferenceText))
            {
                return;
            }

            var bar = CreatePanel(parent, "RosterReferenceBar", new Color(0.025f, 0.020f, 0.014f, 0.72f));
            bar.anchorMin = new Vector2(0.14f, 0.02f);
            bar.anchorMax = new Vector2(0.86f, 0.02f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(0f, 0f);
            bar.offsetMax = new Vector2(0f, 28f);
            ApplyBattleCardShape(bar, new Color(0.025f, 0.020f, 0.014f, 0.72f));
            bar.GetComponent<Image>().raycastTarget = false;

            var label = AddCompactText(bar, unit.RosterReferenceText, 19, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 19;
            label.raycastTarget = false;
            AddTextOutline(label);
        }

        private void BuildCharacterRosterNotebookBorder(RectTransform parent, BattleDisplayUnit unit, bool selected)
        {
            var quality = QualityIconColor(unit.Quality);
            var shadow = CreatePanel(parent, "RosterNotebookShadow", new Color(0.04f, 0.024f, 0.012f, 0.44f));
            Stretch(shadow);
            SetOffset(shadow, -1f, -4f, 1f, 2f);
            var shadowImage = shadow.GetComponent<Image>();
            shadowImage.sprite = GetBattleCardBorderSprite();
            shadowImage.type = Image.Type.Sliced;
            shadowImage.raycastTarget = false;

            var paperEdge = CreatePanel(parent, "RosterNotebookPaperEdge", new Color(0.70f, 0.49f, 0.24f, selected ? 0.58f : 0.38f));
            Stretch(paperEdge);
            SetOffset(paperEdge, -1f, -1f, 1f, 1f);
            var paperEdgeImage = paperEdge.GetComponent<Image>();
            paperEdgeImage.sprite = GetBattleCardBorderSprite();
            paperEdgeImage.type = Image.Type.Sliced;
            paperEdgeImage.raycastTarget = false;

            var qualityTab = CreatePanel(parent, "RosterQualityTab", new Color(quality.r, quality.g, quality.b, selected ? 0.72f : 0.50f));
            qualityTab.anchorMin = new Vector2(0f, 0.64f);
            qualityTab.anchorMax = new Vector2(0f, 0.92f);
            qualityTab.pivot = new Vector2(0f, 0.5f);
            qualityTab.offsetMin = new Vector2(-3f, 0f);
            qualityTab.offsetMax = new Vector2(8f, 0f);
            qualityTab.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildCharacterRosterCardBackground(RectTransform parent, BattleDisplayUnit unit, bool selected, CharacterCardProfile profile)
        {
            var elementColor = ElementIconColor(unit.Element);
            var selectedBoost = selected ? 1.35f : 1f;
            var isRoster = profile == CharacterCardProfile.Roster;
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterElementBackdrop",
                new Vector2(0.5f, 0.55f),
                new Vector2(210f, 238f),
                new Color(elementColor.r, elementColor.g, elementColor.b, (isRoster ? 0.14f : 0.18f) * selectedBoost));
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterUpperGlow",
                new Vector2(0.5f, 0.82f),
                new Vector2(164f, 72f),
                new Color(1f, 0.92f, 0.70f, selected ? (isRoster ? 0.16f : 0.18f) : (isRoster ? 0.08f : 0.10f)));
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterLowerShadow",
                new Vector2(0.5f, 0.08f),
                new Vector2(190f, 88f),
                new Color(0f, 0f, 0f, isRoster ? 0.18f : 0.28f));
        }

        private void BuildCharacterRosterCardTopRow(RectTransform parent, BattleDisplayUnit unit, CharacterCardSpec spec, bool selected, CharacterCardProfile profile)
        {
            var top = CreateContainer(parent, "CodexTopRow");
            top.anchorMin = new Vector2(0.05f, 1f);
            top.anchorMax = new Vector2(0.99f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(0f, -spec.TopHeight - 2f);
            top.offsetMax = Vector2.zero;

            var namePlateColor = profile == CharacterCardProfile.Roster
                ? selected
                    ? new Color(0.39f, 0.24f, 0.085f, 0.92f)
                    : new Color(0.23f, 0.145f, 0.070f, 0.80f)
                : selected
                    ? new Color(0.18f, 0.11f, 0.035f, 0.92f)
                    : new Color(0.055f, 0.038f, 0.026f, 0.82f);
            var namePlate = CreatePanel(top, "CodexNamePlate", namePlateColor);
            namePlate.anchorMin = new Vector2(0f, 0.18f);
            namePlate.anchorMax = new Vector2(0.80f, 0.88f);
            namePlate.offsetMin = Vector2.zero;
            namePlate.offsetMax = Vector2.zero;
            ApplyBattleCardShape(namePlate, namePlateColor);
            namePlate.GetComponent<Image>().raycastTarget = false;

            var name = AddCompactText(namePlate, unit.Name, spec.NameFontSize, FontStyle.Bold, QualityIconColor(unit.Quality), TextAnchor.MiddleCenter);
            Stretch(name.rectTransform);
            SetOffset(name.rectTransform, 5f, 0f, -5f, 1f);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = spec.NameMinFontSize;
            name.resizeTextMaxSize = spec.NameFontSize;
            AddTextOutline(name);

            var icon = CreateContainer(top, "CodexRoleIcon");
            icon.anchorMin = new Vector2(1f, 0.5f);
            icon.anchorMax = new Vector2(1f, 0.5f);
            icon.pivot = new Vector2(1f, 0.5f);
            icon.sizeDelta = new Vector2(42f, 42f);
            icon.anchoredPosition = Vector2.zero;
            BuildRoleLevelBadge(icon, unit, new Vector2(0.5f, 0.5f), 42f, 14);
        }

        private void BuildCharacterRosterCardFigure(RectTransform parent, BattleDisplayUnit unit, CharacterCardSpec spec, bool selected)
        {
            var figureArea = CreateContainer(parent, "CodexFigureArea");
            figureArea.anchorMin = new Vector2(0.01f, 0.00f);
            figureArea.anchorMax = new Vector2(0.99f, 0.82f);
            figureArea.offsetMin = Vector2.zero;
            figureArea.offsetMax = Vector2.zero;

            BuildCharacterRosterStage(figureArea, unit, selected);

            var glow = CreateContainer(figureArea, "CodexFigureGlow");
            glow.anchorMin = new Vector2(0.5f, 0.46f);
            glow.anchorMax = new Vector2(0.5f, 0.46f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(176f, 138f);
            glow.anchoredPosition = Vector2.zero;
            var glowImage = glow.gameObject.AddComponent<Image>();
            glowImage.sprite = GetPlanePawnShadowSprite();
            var elementColor = ElementIconColor(unit.Element);
            glowImage.color = new Color(elementColor.r, elementColor.g, elementColor.b, selected ? 0.30f : 0.18f);
            glowImage.raycastTarget = false;

            var shade = CreatePanel(figureArea, "CodexFigureShade", new Color(1f, 1f, 1f, selected ? 0.08f : 0.05f));
            shade.anchorMin = new Vector2(0.01f, 0.01f);
            shade.anchorMax = new Vector2(0.99f, 0.94f);
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = Vector2.zero;
            shade.GetComponent<Image>().raycastTarget = false;

            var pawn = CreateContainer(figureArea, "CodexPawn");
            pawn.anchorMin = new Vector2(0f, 0f);
            pawn.anchorMax = new Vector2(1f, 1f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            if (!BuildSpriteBattlePawn(pawn, unit, spec.SpriteSize, spec.PawnBottomAnchorY, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }
        }

        private void BuildCharacterRosterStage(RectTransform parent, BattleDisplayUnit unit, bool selected)
        {
            var elementColor = ElementIconColor(unit.Element);
            var alphaBoost = selected ? 1.35f : 1f;
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterBackSpot",
                new Vector2(0.5f, 0.53f),
                new Vector2(166f, 178f),
                new Color(elementColor.r, elementColor.g, elementColor.b, 0.26f * alphaBoost));
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterCenterLight",
                new Vector2(0.5f, 0.45f),
                new Vector2(132f, 118f),
                new Color(1f, 0.92f, 0.68f, selected ? 0.26f : 0.16f));
            var platform = CreatePanel(
                parent,
                "RosterStagePlatform",
                new Color(
                    0.16f + elementColor.r * 0.22f,
                    0.12f + elementColor.g * 0.18f,
                    0.075f + elementColor.b * 0.18f,
                    selected ? 0.94f : 0.82f));
            platform.anchorMin = new Vector2(0.10f, 0.02f);
            platform.anchorMax = new Vector2(0.90f, 0.19f);
            platform.offsetMin = Vector2.zero;
            platform.offsetMax = Vector2.zero;
            platform.GetComponent<Image>().raycastTarget = false;
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterFloorLight",
                new Vector2(0.5f, 0.11f),
                new Vector2(164f, 52f),
                new Color(elementColor.r, elementColor.g, elementColor.b, selected ? 0.58f : 0.40f));
        }

        private void BuildCharacterRosterSoftEllipse(RectTransform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var ellipse = CreateContainer(parent, name);
            ellipse.anchorMin = anchor;
            ellipse.anchorMax = anchor;
            ellipse.pivot = new Vector2(0.5f, 0.5f);
            ellipse.sizeDelta = size;
            ellipse.anchoredPosition = Vector2.zero;
            var image = ellipse.gameObject.AddComponent<Image>();
            image.sprite = GetPlanePawnShadowSprite();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Color CodexCardBodyColor(BattleDisplayUnit unit)
        {
            var element = ElementIconColor(unit.Element);
            return new Color(
                0.20f + element.r * 0.16f,
                0.16f + element.g * 0.14f,
                0.10f + element.b * 0.14f,
                1f);
        }

        private static Color SelectedCodexCardBodyColor(BattleDisplayUnit unit)
        {
            return Color.Lerp(CodexCardBodyColor(unit), new Color(1f, 0.78f, 0.26f, 1f), 0.18f);
        }

        private static Color ResolveCharacterDisplayCardBodyColor(BattleDisplayUnit unit, CharacterCardProfile profile, bool selected)
        {
            if (profile != CharacterCardProfile.Roster)
            {
                return selected ? SelectedCodexCardBodyColor(unit) : CodexCardBodyColor(unit);
            }

            var baseColor = RoleNotebookPaperColor(unit);
            return selected
                ? Color.Lerp(baseColor, new Color(0.95f, 0.70f, 0.28f, 1f), 0.16f)
                : baseColor;
        }

        private static CharacterCardSpec GetCharacterCardSpec(CharacterCardProfile profile)
        {
            switch (profile)
            {
                case CharacterCardProfile.Codex:
                    return new CharacterCardSpec(
                        CalculateCodexRosterCardWidth(),
                        CalculateCodexRosterCardHeight(),
                        CodexRosterCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize + 8f,
                        CharacterRosterPawnBottomAnchorY,
                        20,
                        15,
                        new RectOffset(0, 0, 20, 20));
                case CharacterCardProfile.Preview:
                    return new CharacterCardSpec(
                        CalculateRosterCardWidth(),
                        CalculateRosterCardHeight(),
                        CharacterRosterCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        CharacterRosterPawnBottomAnchorY,
                        20,
                        15,
                        new RectOffset(
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingVertical,
                            (int)CharacterRosterGridPaddingVertical));
                case CharacterCardProfile.RecruitResult:
                    return new CharacterCardSpec(
                        CalculateRecruitResultCardWidth(),
                        CalculateRecruitResultCellHeight(),
                        RecruitResultCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        CharacterRosterPawnBottomAnchorY,
                        20,
                        15,
                        new RectOffset(
                            (int)RecruitResultGridPaddingHorizontal,
                            (int)RecruitResultGridPaddingHorizontal,
                            (int)RecruitResultGridPaddingVertical,
                            (int)RecruitResultGridPaddingVertical));
                case CharacterCardProfile.RecruitReveal:
                    return new CharacterCardSpec(
                        CalculateRecruitResultCardWidth(),
                        CalculateRecruitResultCellHeight(),
                        RecruitResultCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        CharacterRosterPawnBottomAnchorY,
                        20,
                        15,
                        new RectOffset(6, 6, 6, 6));
                default:
                    return new CharacterCardSpec(
                        CalculateRosterCardWidth(),
                        CalculateRosterCardHeight(),
                        CharacterRosterCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        CharacterRosterPawnBottomAnchorY,
                        20,
                        15,
                        new RectOffset(
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingVertical,
                            (int)CharacterRosterGridPaddingVertical));
            }
        }

        private static void ApplyCharacterCardGridLayout(GridLayoutGroup grid, CharacterCardProfile profile)
        {
            if (grid == null)
            {
                return;
            }

            var spec = GetCharacterCardSpec(profile);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = CharacterRosterGridColumns;
            grid.cellSize = new Vector2(spec.Width, spec.Height);
            grid.spacing = new Vector2(spec.Gap, spec.Gap);
            grid.padding = spec.GridPadding;
            grid.childAlignment = profile == CharacterCardProfile.RecruitResult || profile == CharacterCardProfile.RecruitReveal
                ? TextAnchor.MiddleCenter
                : TextAnchor.UpperLeft;
        }

        private static void ApplyCharacterRosterGridLayout(GridLayoutGroup grid)
        {
            ApplyCharacterCardGridLayout(grid, CharacterCardProfile.Roster);
        }

        private static void ApplyCodexRosterGridLayout(GridLayoutGroup grid)
        {
            ApplyCharacterCardGridLayout(grid, CharacterCardProfile.Codex);
        }

        private static float CalculateCodexRosterCardWidth()
        {
            var contentWidth = CharacterDetailReferenceWidth
                - ShellHorizontalInset * 2f
                - CodexPanelPaddingHorizontal * 2f
                - CodexSectionListPaddingHorizontal * 2f
                - CodexSectionGridPaddingHorizontal * 2f
                - CodexRosterGridSafetyInset * 2f;
            var spacingWidth = CodexRosterCardGap * (CharacterRosterGridColumns - 1);
            return Mathf.Floor((contentWidth - spacingWidth) / CharacterRosterGridColumns);
        }

        private static float CalculateCodexRosterCardHeight()
        {
            return Mathf.Ceil(CalculateCodexRosterCardWidth() * CodexRosterCardAspect);
        }

        private static float CalculateRosterCardWidth()
        {
            var contentWidth = CharacterDetailReferenceWidth
                - ShellHorizontalInset * 2f
                - CharacterRosterGridOuterPaddingHorizontal * 2f
                - CharacterRosterGridPaddingHorizontal * 2f
                - CharacterRosterGridSafetyInset * 2f;
            var spacingWidth = CharacterRosterCardGap * (CharacterRosterGridColumns - 1);
            return Mathf.Floor((contentWidth - spacingWidth) / CharacterRosterGridColumns);
        }

        private static float CalculateRosterCardHeight()
        {
            return Mathf.Ceil(CalculateRosterCardWidth() * CharacterRosterCardHeight / CharacterRosterCardWidth);
        }

        private static float CalculateRecruitResultCardWidth()
        {
            var contentWidth = CharacterDetailReferenceWidth
                - ShellHorizontalInset * 2f
                - RecruitResultPanelPaddingHorizontal * 2f
                - RecruitResultGridPaddingHorizontal * 2f;
            var spacingWidth = RecruitResultCardGap * (CharacterRosterGridColumns - 1);
            return Mathf.Floor((contentWidth - spacingWidth) / CharacterRosterGridColumns);
        }

        private static float CalculateRecruitResultCardHeight()
        {
            return Mathf.Ceil(CalculateRecruitResultCardWidth() * CodexRosterCardAspect);
        }

        private static float CalculateRecruitResultCellHeight()
        {
            return CalculateRecruitResultCardHeight() + RecruitResultTagGap + RecruitResultTagHeight;
        }

        private static float CalculateRecruitResultGridHeight()
        {
            return RecruitResultGridPaddingVertical * 2f
                + CalculateRecruitResultCellHeight() * 2f
                + RecruitResultCardGap;
        }

        private CharacterStats CreateCodexBaseStats(CharacterModelRecord model, CharacterAptitudes aptitudes)
        {
            if (model != null
                && runtime != null
                && runtime.Store != null
                && runtime.Store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var initRange))
            {
                return CharacterAttributeCalculator.CalculateBaseStatsFromInitRange(initRange);
            }

            return new CharacterStats(
                Math.Max(1, RoundStat(aptitudes.Hp)),
                Math.Max(1, RoundStat(aptitudes.Atk)),
                0,
                Math.Max(1, RoundStat(aptitudes.Spd)),
                ResolvePercentStat(RoundStat(aptitudes.CritRate), RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(RoundStat(aptitudes.CritDamage), RuntimeGameRules.DefaultMasteryPercent),
                ResolvePercentStat(RoundStat(aptitudes.Accuracy), RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(RoundStat(aptitudes.Resistance), RuntimeGameRules.DefaultResistancePercent));
        }

        private static bool TryGetCodexDisplayStats(CharacterModelRecord model, out CharacterStats stats)
        {
            if (model != null && model.CodexMaxHp > 0 && model.CodexMaxAtk > 0 && model.CodexMaxSpd > 0)
            {
                stats = new CharacterStats(
                    model.CodexMaxHp,
                    model.CodexMaxAtk,
                    0,
                    model.CodexMaxSpd,
                    RuntimeGameRules.DefaultCritRatePercent,
                    RuntimeGameRules.DefaultMasteryPercent,
                    RuntimeGameRules.DefaultAccuracyPercent,
                    RuntimeGameRules.DefaultResistancePercent);
                return true;
            }

            stats = CharacterStats.Zero;
            return false;
        }

        private static CharacterStats CalculateStatsAtLevel(CharacterStats baseStats, CharacterAptitudes aptitudes, int level)
        {
            return CharacterAttributeCalculator.CalculateStatsAtLevel(baseStats, aptitudes, level);
        }

        private void ShowCodexCharacterDetailModal(CharacterModelRecord model)
        {
            if (model == null || modalLayer == null)
            {
                return;
            }

            var character = CreateCodexDetailCharacter(model);
            if (character == null)
            {
                return;
            }

            ShowCharacterDetailModal(character, false, ShowCodexModal);
        }

        private CharacterInstance CreateCodexDetailCharacter(CharacterModelRecord model)
        {
            if (model == null
                || runtime == null
                || runtime.Store == null
                || !runtime.Store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var aptitudeRange))
            {
                return null;
            }

            var maxAptitudes = new CharacterAptitudes(
                aptitudeRange.HpAptMax,
                aptitudeRange.AtkAptMax,
                0f,
                aptitudeRange.SpdAptMax,
                aptitudeRange.CritRateAptMax,
                aptitudeRange.CritDamageAptMax,
                aptitudeRange.AccuracyAptMax,
                aptitudeRange.ResistanceAptMax);
            var baseStats = CreateCodexBaseStats(model, maxAptitudes);
            var calculator = new CharacterAttributeCalculator(runtime.Store);

            var character = new CharacterInstance
            {
                InstanceId = "codex:" + model.Id,
                ModelId = model.Id,
                Profession = model.Profession,
                Element = model.Element,
                EnemyType = "",
                Level = model.CodexLevel > 0 ? model.CodexLevel : 99,
                Exp = 0,
                BaseStats = baseStats,
                Aptitudes = maxAptitudes,
                MaxAptitudes = maxAptitudes,
                StatMultiplier = 1f,
                HpStatMultiplier = 1f,
                AtkStatMultiplier = 1f,
                DefStatMultiplier = 1f,
                SpdStatMultiplier = 1f,
                SkillIds = GetTemplateSkillIds(model).ToArray(),
                RatingScore = 0f,
                Quality = Enum.TryParse(model.QualityId, out CharacterQuality fixedQuality) ? fixedQuality : CharacterQuality.N,
                TeamSlot = -1,
                Row = model.DefaultRow,
                Column = 0,
            };

            var codexSkillLevel = model.CodexSkillLevel > 0 ? model.CodexSkillLevel : 2;
            character.EnsureSkillLevels(codexSkillLevel);
            foreach (var skillId in character.SkillIds)
            {
                character.SetSkillLevel(skillId, codexSkillLevel);
            }

            calculator.RefreshRating(character);
            return character;
        }

    }
}


