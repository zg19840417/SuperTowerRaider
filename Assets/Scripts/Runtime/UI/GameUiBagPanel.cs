using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const int BagCapacity = 120;
        private const int BagGridVisibleSlotMinimum = BagCapacity;
        private const float BagTabBarHeight = 112f;
        private const float BagTabButtonHeight = 100f;
        private const float BagTabButtonWidth = 132f;
        private const float BagCapacityLabelWidth = 190f;
        private const float BagGridSlotSize = 160f;
        private const float BagItemIconSize = 86f;
        private const int BagGridVisibleRows = 7;
        private const float BagPanelPaddingHorizontal = 16f;
        private const float BagGridPaddingHorizontal = 6f;
        private const float BagGridPaddingVertical = 8f;
        private const float BagGridSlotSpacing = 6f;
        private static readonly Color BagBoardColor = new Color(0.169f, 0.145f, 0.122f, 0.98f);
        private static readonly Color BagSlotColor = new Color(0.245f, 0.204f, 0.168f, 0.98f);
        private static readonly Color BagSlotEmptyColor = new Color(0.190f, 0.158f, 0.130f, 0.88f);
        private static readonly Color BagTabsColor = new Color(0.114f, 0.102f, 0.090f, 0.96f);
        private static readonly Color BagTabInactiveColor = new Color(0.220f, 0.184f, 0.153f, 0.96f);
        private static readonly Color BagSelectedColor = new Color(0.635f, 0.285f, 0.212f, 0.98f);
        private static readonly Color BagSelectedTopSheenColor = new Color(0.920f, 0.480f, 0.340f, 0.26f);
        private static readonly Color BagSelectedBottomShadeColor = new Color(0.160f, 0.052f, 0.035f, 0.28f);
        private static readonly Color BagIronEdgeColor = new Color(0.460f, 0.380f, 0.290f, 0.72f);
        private static readonly Color BagAntiqueGoldColor = new Color(0.835f, 0.604f, 0.208f, 1f);
        private static readonly Color BagDiamondColor = new Color(0.298f, 0.510f, 0.851f, 1f);
        private static readonly Color BagEmptyHintColor = new Color(0.220f, 0.184f, 0.153f, 0.92f);

        private void BuildBagPanel(RectTransform parent)
        {
            var board = CreatePanel(parent, "BagPanel", BagBoardColor);
            ApplyBattleCardShape(board, BagBoardColor);
            SetLayout(board, -1f, -1f, 1f, 1f);
            var layout = board.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)BagPanelPaddingHorizontal, (int)BagPanelPaddingHorizontal, 14, 10);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            BuildBagPanelContent(board);
        }

        private void BuildBagPanelContent(RectTransform parent)
        {
            var content = CreateContainer(parent, "BagContent");
            SetLayout(content, -1f, -1f, 1f, 1f);
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = true;

            if (selectedBagView == BagView.All)
            {
                BuildAllBagPanel(content);
            }
            else if (selectedBagView == BagView.Currency)
            {
                BuildCurrencyBagPanel(content);
            }
            else if (selectedBagView == BagView.Other)
            {
                BuildBagEmptyPanel(content, Tr("TXT_UI_BAG_OTHER_EMPTY"), Tr("TXT_UI_BAG_OTHER_EMPTY_HINT"));
            }
            else
            {
                BuildInscriptionBookBagPanel(content);
            }

            BuildBagTabs(parent);
        }

        private void BuildAllBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "AllBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreateBagGrid(panel, "AllBagGrid");

            var renderedSlots = BuildCurrencyBagSlots(grid);
            renderedSlots += BuildInscriptionBagSlots(grid);
            FillBagGridEmptySlots(grid, renderedSlots);
        }

        private void BuildCurrencyBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "CurrencyBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreateBagGrid(panel, "CurrencyBagGrid");

            var renderedSlots = BuildCurrencyBagSlots(grid);
            FillBagGridEmptySlots(grid, renderedSlots);
        }

        private int BuildCurrencyBagSlots(RectTransform grid)
        {
            var renderedSlots = 0;
            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_DIAMOND"), "diamond", runtime.State.Diamond, BagDiamondColor);
            renderedSlots++;
            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_GOLD"), "gold", runtime.State.Gold, BagAntiqueGoldColor);
            renderedSlots++;
            foreach (var item in runtime.Store.StackableItemDefinitions)
            {
                if (item != null && item.ItemType == "Currency")
                {
                    BuildCurrencyBagSlot(grid, FormatStackableItemName(item.Id), item.IconId, GetStackableItemCount(item.Id), ElementIconColor(item.Element));
                    renderedSlots++;
                }
            }

            return renderedSlots;
        }

        private void BuildCurrencyBagSlot(RectTransform parent, string label, string iconKey, int count, Color color)
        {
            var slot = CreateBagItemSlot(parent, "CurrencyBagSlot", true, color);
            AddCardButton(slot, delegate { AddLog(label + "：" + GameUiDisplayRules.FormatLargeNumber(count), false); });

            var iconRoot = CreatePanel(slot, "CurrencyIconRoot", Color.clear);
            iconRoot.anchorMin = new Vector2(0.5f, 0.5f);
            iconRoot.anchorMax = new Vector2(0.5f, 0.5f);
            iconRoot.pivot = new Vector2(0.5f, 0.5f);
            iconRoot.sizeDelta = new Vector2(BagItemIconSize, BagItemIconSize);
            iconRoot.anchoredPosition = new Vector2(0f, 2f);
            iconRoot.GetComponent<Image>().raycastTarget = false;
            var icon = AddIconImage(iconRoot, iconKey, BagItemIconSize);
            icon.color = icons.ContainsKey(iconKey) ? Color.white : color;
            icon.raycastTarget = false;

            AddBagSlotCount(slot, GameUiDisplayRules.FormatLargeNumber(count));
        }

        private RectTransform CreateBagGrid(RectTransform parent, string name)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            Stretch(scrollRect);
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            var scrollImage = scroll.GetComponent<Image>();
            scrollImage.color = TransparentColor;
            scrollImage.raycastTarget = false;

            var viewport = CreatePanel(scrollRect, "Viewport", Color.white);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
            var contentWidth = CalculateBagGridContentWidth();
            var contentHeight = CalculateBagGridContentHeight(BagGridVisibleRows);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(contentWidth, contentHeight);
            SetLayout(content, contentWidth, contentHeight, 0f, 0f);

            var gridLayout = content.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = InscriptionBookBagColumns;
            gridLayout.childAlignment = TextAnchor.UpperLeft;
            gridLayout.spacing = new Vector2(BagGridSlotSpacing, BagGridSlotSpacing);
            gridLayout.cellSize = new Vector2(BagGridSlotSize, BagGridSlotSize);
            gridLayout.padding = new RectOffset((int)BagGridPaddingHorizontal, (int)BagGridPaddingHorizontal, (int)BagGridPaddingVertical, (int)BagGridPaddingVertical);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = false;
            scrollComponent.vertical = true;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 36f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.12f;
            return content;
        }

        private static float CalculateBagGridContentWidth()
        {
            return BagGridPaddingHorizontal * 2f
                + BagGridSlotSize * InscriptionBookBagColumns
                + BagGridSlotSpacing * Mathf.Max(0, InscriptionBookBagColumns - 1);
        }

        private static float CalculateBagGridContentHeight(int rows)
        {
            return BagGridPaddingVertical * 2f
                + BagGridSlotSize * Mathf.Max(1, rows)
                + BagGridSlotSpacing * Mathf.Max(0, rows - 1);
        }

        private RectTransform CreateBagItemSlot(RectTransform parent, string name, bool hasItem, Color accent)
        {
            var slotColor = hasItem ? BagSlotColor : BagSlotEmptyColor;
            var slot = CreatePanel(parent, name, slotColor);
            var image = slot.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = hasItem;
            AddBagIronOutline(slot, hasItem ? 0.76f : 0.52f);

            if (hasItem)
            {
                var marker = CreatePanel(slot, "BagSlotAccent", accent);
                marker.anchorMin = new Vector2(0f, 0f);
                marker.anchorMax = new Vector2(1f, 0f);
                marker.pivot = new Vector2(0.5f, 0f);
                marker.sizeDelta = new Vector2(0f, 4f);
                marker.anchoredPosition = Vector2.zero;
                var markerImage = marker.GetComponent<Image>();
                markerImage.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Primary);
                markerImage.type = Image.Type.Sliced;
                markerImage.color = new Color(accent.r, accent.g, accent.b, 0.76f);
                markerImage.raycastTarget = false;
            }

            return slot;
        }

        private void AddBagSlotCount(RectTransform slot, string count)
        {
            var countText = AddStyledText(slot, count, 22, FontStyle.Bold, BagAntiqueGoldColor, TextAnchor.LowerRight, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            countText.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            countText.rectTransform.anchorMax = new Vector2(0.95f, 0.32f);
            countText.rectTransform.offsetMin = Vector2.zero;
            countText.rectTransform.offsetMax = Vector2.zero;
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            countText.verticalOverflow = VerticalWrapMode.Truncate;
            countText.resizeTextForBestFit = true;
            countText.resizeTextMinSize = 16;
            countText.resizeTextMaxSize = 22;
            countText.raycastTarget = false;
        }

        private void FillBagGridEmptySlots(RectTransform grid, int renderedSlots)
        {
            for (var index = renderedSlots; index < BagGridVisibleSlotMinimum; index++)
            {
                CreateBagItemSlot(grid, "BagEmptySlot", false, MutedTextColor);
            }
        }

        private void BuildBagEmptyPanel(RectTransform parent, string title, string hint)
        {
            var panel = CreatePanel(parent, "BagEmptyPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreateBagGrid(panel, "BagEmptyGrid");
            FillBagGridEmptySlots(grid, 0);

            var card = CreatePanel(panel, "BagEmptyHint", BagEmptyHintColor);
            var cardLayoutElement = card.gameObject.AddComponent<LayoutElement>();
            cardLayoutElement.ignoreLayout = true;
            card.anchorMin = new Vector2(0.16f, 0.72f);
            card.anchorMax = new Vector2(0.84f, 0.90f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;
            ApplyBattleCardShape(card, BagEmptyHintColor);
            AddBagIronOutline(card, 0.70f);
            card.GetComponent<Image>().raycastTarget = false;
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            AddIconImage(card, "bag", 34f);
            var titleText = AddCompactText(card, title, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(titleText.rectTransform, -1f, 30f, 1f, 0f);
            var hintText = AddCompactText(card, hint, 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
            SetLayout(hintText.rectTransform, -1f, 26f, 1f, 0f);
        }

        private void BuildBagTabs(RectTransform parent)
        {
            var tabs = CreatePanel(parent, "BagTabs", BagTabsColor);
            SetLayout(tabs, -1f, BagTabBarHeight, 1f, 0f);
            var tabsImage = tabs.GetComponent<Image>();
            tabsImage.sprite = GetBattleCardShapeSprite();
            tabsImage.type = Image.Type.Sliced;
            tabsImage.raycastTarget = false;
            AddBagIronOutline(tabs, 0.68f);

            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 8, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddBagTabButton(tabs, BagView.All, Tr("TXT_UI_BAG_TAB_ALL"));
            AddBagTabButton(tabs, BagView.Equipment, Tr("TXT_UI_BAG_TAB_EQUIPMENT"));
            AddBagTabButton(tabs, BagView.Currency, Tr("TXT_UI_BAG_TAB_CURRENCY"));
            AddBagTabButton(tabs, BagView.Other, Tr("TXT_UI_BAG_TAB_OTHER"));
            AddBagCapacityLabel(tabs);
        }

        private void AddBagTabButton(RectTransform parent, BagView view, string label)
        {
            var active = selectedBagView == view;
            var buttonColor = active ? BagSelectedColor : BagTabInactiveColor;
            var button = CreateTextButton(parent, label, -1f, BagTabButtonHeight, buttonColor, delegate
            {
                selectedBagView = view;
                RefreshAll();
            });
            SetLayout(button.GetComponent<RectTransform>(), BagTabButtonWidth, BagTabButtonHeight, 0f, 0f);
            ApplyBagTabButtonSkin(button, active);
        }

        private void AddBagCapacityLabel(RectTransform parent)
        {
            var spacer = CreateContainer(parent, "BagCapacitySpacer");
            SetLayout(spacer, -1f, BagTabButtonHeight, 1f, 0f);

            var capacityTag = CreatePanel(parent, "BagCapacityTag", new Color(0.220f, 0.184f, 0.153f, 0.96f));
            var capacityImage = capacityTag.GetComponent<Image>();
            capacityImage.sprite = GetPixelButtonBodySprite();
            capacityImage.type = Image.Type.Sliced;
            capacityImage.raycastTarget = false;
            AddBagIronOutline(capacityTag, 0.64f);
            SetLayout(capacityTag, BagCapacityLabelWidth, BagTabButtonHeight, 0f, 0f);

            var label = AddStyledText(capacityTag, GetBagCapacityText(), 25, FontStyle.Bold, BagAntiqueGoldColor, TextAnchor.MiddleCenter, UiTextStyle.Body, UiTextSurface.Dark);
            Stretch(label.rectTransform);
            SetOffset(label.rectTransform, 10f, 0f, -10f, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
        }

        private string GetBagCapacityText()
        {
            return CountOccupiedBagSlots() + "/" + BagCapacity;
        }

        private int CountOccupiedBagSlots()
        {
            return CountCurrencyBagSlots() + CountEquipmentBagSlots();
        }

        private int CountEquipmentBagSlots()
        {
            return runtime != null
                && runtime.State != null
                && runtime.State.Inscriptions != null
                    ? runtime.State.Inscriptions.Count
                    : 0;
        }

        private int CountCurrencyBagSlots()
        {
            var count = 0;
            if (runtime == null || runtime.State == null)
            {
                return count;
            }

            count += 2;
            if (runtime.Store == null || runtime.Store.StackableItemDefinitions == null)
            {
                return count;
            }

            foreach (var item in runtime.Store.StackableItemDefinitions)
            {
                if (item != null && item.ItemType == "Currency")
                {
                    count++;
                }
            }

            return count;
        }

        private void ApplyBagTabButtonSkin(Button button, bool active)
        {
            if (button == null)
            {
                return;
            }

            var rect = button.GetComponent<RectTransform>();
            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = GetPixelButtonBodySprite();
                image.type = Image.Type.Sliced;
                image.color = active ? BagSelectedColor : BagTabInactiveColor;
            }

            if (rect != null)
            {
                RecolorBagButtonLayer(rect, "PixelButtonTopSheen", active ? BagSelectedTopSheenColor : new Color(0.58f, 0.47f, 0.34f, 0.12f));
                RecolorBagButtonLayer(rect, "PixelButtonBottomShade", active ? BagSelectedBottomShadeColor : new Color(0.07f, 0.055f, 0.045f, 0.24f));
                AddBagIronOutline(rect, active ? 0.82f : 0.52f);
            }
        }

        private static void RecolorBagButtonLayer(RectTransform parent, string layerName, Color color)
        {
            var child = parent.Find(layerName);
            if (child == null)
            {
                return;
            }

            var image = child.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        private static void AddBagIronOutline(RectTransform target, float alpha)
        {
            if (target == null)
            {
                return;
            }

            var outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                outline = target.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(BagIronEdgeColor.r, BagIronEdgeColor.g, BagIronEdgeColor.b, alpha);
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }
}
