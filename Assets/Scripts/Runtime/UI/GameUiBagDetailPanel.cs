using System;
using System.Collections.Generic;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const float BagDetailPanelWidth = 760f;
        private const float BagDetailPanelHeight = 940f;
        private const float BagDetailHeaderHeight = 156f;
        private const float BagDetailIconSize = 116f;
        private static readonly Color BagDetailPanelColor = new Color(0.095f, 0.067f, 0.043f, 0.97f);
        private static readonly Color BagDetailSectionColor = new Color(0.135f, 0.098f, 0.062f, 0.96f);
        private static readonly Color BagDetailRowColor = new Color(0.190f, 0.148f, 0.098f, 0.94f);

        private void ShowBagItemDetail(string itemId, string label, string iconKey, string itemType, int count, Color accent)
        {
            var detail = new BagDetailModel
            {
                Name = string.IsNullOrWhiteSpace(label) ? FormatStackableItemName(itemId) : label,
                IconKey = string.IsNullOrWhiteSpace(iconKey) ? ResolveStackableItemIconKey(itemId) : iconKey,
                Accent = accent,
                TypeText = FormatBagItemType(itemType),
                CountText = string.Format(Tr("TXT_UI_BAG_DETAIL_OWNED_FORMAT"), GameUiDisplayRules.FormatLargeNumber(count)),
                IntroText = FormatBagItemIntro(itemType),
                SourceRows = BuildBagItemSourceRows(itemType),
            };

            ShowBagDetailModal(detail, false);
        }

        private void ShowBagEquipmentDetail(InscriptionInstance equipment)
        {
            if (equipment == null)
            {
                return;
            }

            var qualityId = ResolveInscriptionBookQualityId(equipment);
            var detail = new BagDetailModel
            {
                Name = FormatInscriptionTitle(equipment),
                IconKey = ResolveInscriptionBookIconKey(equipment),
                Accent = QualityColor(qualityId),
                TypeText = string.Format(Tr("TXT_UI_BAG_DETAIL_TYPE_FORMAT"), Tr("TXT_UI_BAG_DETAIL_EQUIPMENT_TYPE")),
                CountText = string.Format(Tr("TXT_UI_BAG_DETAIL_RATING_FORMAT"), CalculateBagEquipmentRating(equipment)),
                IntroText = Tr("TXT_UI_BAG_DETAIL_EQUIPMENT_DESC"),
                StatLines = BuildInscriptionStatLines(equipment),
                SourceRows = BuildBagEquipmentSourceRows(),
            };

            ShowBagDetailModal(detail, true);
        }

        private void ShowBagDetailModal(BagDetailModel detail, bool showStats)
        {
            if (modalLayer == null || detail == null)
            {
                return;
            }

            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "BagDetailMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var panel = CreateUiModalPanel(modalLayer, "BagDetailPanel");
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(BagDetailPanelWidth, BagDetailPanelHeight);
            panel.anchoredPosition = Vector2.zero;
            var panelImage = panel.GetComponent<Image>();
            panelImage.color = BagDetailPanelColor;
            panelImage.sprite = GetBattleCardShapeSprite();
            panelImage.type = Image.Type.Sliced;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 22, 22);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            BuildBagDetailHeader(panel, detail);
            BuildBagDetailTextSection(panel, Tr("TXT_UI_BAG_DETAIL_INTRO"), detail.IntroText, 156f);
            if (showStats)
            {
                BuildBagDetailStatsSection(panel, detail.StatLines);
            }

            BuildBagDetailSourcesSection(panel, detail.SourceRows);

            var close = CreateUiTextButton(panel, Tr("TXT_UI_CLOSE"), -1f, 72f, UiComponentButtonKind.Secondary, HideDetailModal);
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private void BuildBagDetailHeader(RectTransform parent, BagDetailModel detail)
        {
            var header = CreatePanel(parent, "BagDetailHeader", new Color(0.060f, 0.043f, 0.028f, 0.82f));
            SetLayout(header, -1f, BagDetailHeaderHeight, 1f, 0f);
            AddBagIronOutline(header, 0.78f);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 12, 14, 14);
            layout.spacing = 16f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var iconFrame = CreatePanel(header, "BagDetailIconFrame", detail.Accent);
            SetFixedLayout(iconFrame, BagDetailIconSize, BagDetailIconSize);
            var iconFrameImage = iconFrame.GetComponent<Image>();
            iconFrameImage.sprite = GetBattleCardShapeSprite();
            iconFrameImage.type = Image.Type.Sliced;
            iconFrameImage.color = new Color(detail.Accent.r, detail.Accent.g, detail.Accent.b, 0.78f);
            var iconLayout = iconFrame.gameObject.AddComponent<VerticalLayoutGroup>();
            iconLayout.padding = new RectOffset(10, 10, 10, 10);
            iconLayout.childAlignment = TextAnchor.MiddleCenter;
            var icon = AddIconImage(iconFrame, detail.IconKey, 92f);
            icon.color = icons.ContainsKey(detail.IconKey) ? Color.white : detail.Accent;

            var titleStack = CreateContainer(header, "BagDetailTitleStack");
            SetLayout(titleStack, -1f, 116f, 1f, 0f);
            var titleLayout = titleStack.gameObject.AddComponent<VerticalLayoutGroup>();
            titleLayout.spacing = 4f;
            titleLayout.childControlWidth = true;
            titleLayout.childControlHeight = false;

            var title = AddStyledText(titleStack, detail.Name, 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.Dark);
            SetLayout(title.rectTransform, -1f, 42f, 1f, 0f);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;

            AddBagHeaderLine(titleStack, detail.TypeText, MutedTextColor);
            AddBagHeaderLine(titleStack, detail.CountText, BagAntiqueGoldColor);
        }

        private void AddBagHeaderLine(RectTransform parent, string text, Color color)
        {
            var line = AddStyledText(parent, text, 25, FontStyle.Bold, color, TextAnchor.MiddleLeft, UiTextStyle.Body, UiTextSurface.Dark);
            SetLayout(line.rectTransform, -1f, 30f, 1f, 0f);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void BuildBagDetailTextSection(RectTransform parent, string title, string body, float height)
        {
            var section = CreateBagDetailSection(parent, "BagDetailTextSection", height);
            AddBagDetailSectionTitle(section, title);
            var text = AddStyledText(section, body, 26, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, UiTextStyle.Body, UiTextSurface.Dark);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.20f;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(18f, 12f);
            text.rectTransform.offsetMax = new Vector2(-18f, -50f);
        }

        private void BuildBagDetailStatsSection(RectTransform parent, List<string> statLines)
        {
            var lines = statLines == null || statLines.Count == 0
                ? new List<string> { "-" }
                : statLines;
            var height = 58f + Math.Min(5, lines.Count) * 38f;
            var section = CreateBagDetailSection(parent, "BagDetailStatsSection", height);
            AddBagDetailSectionTitle(section, Tr("TXT_UI_BAG_DETAIL_BASIC_STATS"));
            var body = AddStyledText(section, string.Join("\n", lines), 25, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, UiTextStyle.Body, UiTextSurface.Dark);
            body.supportRichText = true;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.20f;
            body.rectTransform.anchorMin = Vector2.zero;
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.offsetMin = new Vector2(18f, 10f);
            body.rectTransform.offsetMax = new Vector2(-18f, -50f);
        }

        private void BuildBagDetailSourcesSection(RectTransform parent, List<BagDetailSourceRow> sourceRows)
        {
            var rows = sourceRows == null || sourceRows.Count == 0
                ? BuildBagEquipmentSourceRows()
                : sourceRows;
            var height = 62f + Math.Min(3, rows.Count) * 74f;
            var section = CreateBagDetailSection(parent, "BagDetailSourcesSection", height);
            AddBagDetailSectionTitle(section, Tr("TXT_UI_BAG_DETAIL_SOURCES"));

            var list = CreateContainer(section, "BagDetailSourceList");
            list.anchorMin = Vector2.zero;
            list.anchorMax = Vector2.one;
            list.offsetMin = new Vector2(14f, 12f);
            list.offsetMax = new Vector2(-14f, -52f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            foreach (var source in rows)
            {
                BuildBagDetailSourceRow(list, source);
            }
        }

        private void BuildBagDetailSourceRow(RectTransform parent, BagDetailSourceRow source)
        {
            var row = CreatePanel(parent, "BagDetailSourceRow", BagDetailRowColor);
            SetLayout(row, -1f, 66f, 1f, 0f);
            AddBagIronOutline(row, 0.48f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 8, 7, 7);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var title = AddStyledText(row, source.Label, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.Body, UiTextSurface.Dark);
            SetLayout(title.rectTransform, -1f, 50f, 1f, 0f);

            var action = CreateUiTextButton(row, Tr("TXT_UI_BAG_DETAIL_GOTO"), 132f, 52f, UiComponentButtonKind.Secondary, source.OnClick);
            ApplyDetailActionButtonFrame(action.GetComponent<RectTransform>());
        }

        private RectTransform CreateBagDetailSection(RectTransform parent, string name, float height)
        {
            var section = CreatePanel(parent, name, BagDetailSectionColor);
            SetLayout(section, -1f, height, 1f, 0f);
            var image = section.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            AddBagIronOutline(section, 0.56f);
            return section;
        }

        private void AddBagDetailSectionTitle(RectTransform parent, string title)
        {
            var text = AddStyledText(parent, title, 27, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel, UiTextSurface.Dark);
            text.rectTransform.anchorMin = new Vector2(0f, 1f);
            text.rectTransform.anchorMax = new Vector2(1f, 1f);
            text.rectTransform.offsetMin = new Vector2(18f, -44f);
            text.rectTransform.offsetMax = new Vector2(-18f, -8f);
        }

        private string FormatBagItemType(string itemType)
        {
            var type = string.Equals(itemType, "Currency", StringComparison.Ordinal)
                ? Tr("TXT_UI_BAG_DETAIL_CURRENCY_TYPE")
                : Tr("TXT_UI_BAG_DETAIL_MATERIAL_TYPE");
            return string.Format(Tr("TXT_UI_BAG_DETAIL_TYPE_FORMAT"), type);
        }

        private string FormatBagItemIntro(string itemType)
        {
            return string.Equals(itemType, "Currency", StringComparison.Ordinal)
                ? Tr("TXT_UI_BAG_DETAIL_CURRENCY_DESC")
                : Tr("TXT_UI_BAG_DETAIL_ITEM_DESC");
        }

        private List<BagDetailSourceRow> BuildBagItemSourceRows(string itemType)
        {
            var rows = new List<BagDetailSourceRow>();
            rows.Add(new BagDetailSourceRow(Tr("TXT_UI_BAG_DETAIL_SOURCE_TOWER"), delegate { NavigateBagDetailTo(MainPanel.Tower); }));
            if (!string.Equals(itemType, "Currency", StringComparison.Ordinal))
            {
                rows.Add(new BagDetailSourceRow(Tr("TXT_UI_BAG_DETAIL_SOURCE_EXPLORATION"), delegate { NavigateBagDetailTo(MainPanel.Exploration); }));
            }

            rows.Add(new BagDetailSourceRow(Tr("TXT_UI_BAG_DETAIL_SOURCE_QUEST"), delegate { NavigateBagDetailTo(MainPanel.Quest); }));
            return rows;
        }

        private List<BagDetailSourceRow> BuildBagEquipmentSourceRows()
        {
            return new List<BagDetailSourceRow>
            {
                new BagDetailSourceRow(Tr("TXT_UI_BAG_DETAIL_SOURCE_TOWER"), delegate { NavigateBagDetailTo(MainPanel.Tower); }),
                new BagDetailSourceRow(Tr("TXT_UI_BAG_DETAIL_SOURCE_EXPLORATION"), delegate { NavigateBagDetailTo(MainPanel.Exploration); }),
            };
        }

        private void NavigateBagDetailTo(MainPanel panel)
        {
            HideDetailModal();
            activePanel = panel;
            RefreshAll();
        }

        private int CalculateBagEquipmentRating(InscriptionInstance equipment)
        {
            if (equipment == null)
            {
                return 0;
            }

            var total = Math.Max(0f, equipment.MainValue)
                + Math.Max(0f, equipment.SubValue1)
                + Math.Max(0f, equipment.SubValue2)
                + Math.Max(0f, equipment.SubValue3)
                + Math.Max(0f, equipment.SubValue4);
            var qualityBonus = Math.Max(1, ResolveInscriptionQualitySortOrder(equipment));
            return Mathf.Max(1, Mathf.RoundToInt(total * qualityBonus));
        }

        private sealed class BagDetailModel
        {
            public string Name;
            public string IconKey;
            public Color Accent;
            public string TypeText;
            public string CountText;
            public string IntroText;
            public List<string> StatLines;
            public List<BagDetailSourceRow> SourceRows;
        }

        private sealed class BagDetailSourceRow
        {
            public readonly string Label;
            public readonly UnityEngine.Events.UnityAction OnClick;

            public BagDetailSourceRow(string label, UnityEngine.Events.UnityAction onClick)
            {
                Label = label;
                OnClick = onClick;
            }
        }
    }
}
