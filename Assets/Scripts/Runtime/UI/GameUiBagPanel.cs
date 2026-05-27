using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const int BagGridVisibleSlotMinimum = 30;
        private const int BagEquipmentCapacity = 300;
        private const float BagSummaryHeight = 56f;
        private const float BagTabBarHeight = 72f;
        private const float BagTabButtonHeight = 56f;
        private const float BagGridSlotSize = 72f;
        private const float BagItemIconSize = 56f;
        private const float BagPanelPaddingHorizontal = 16f;
        private const float BagGridPaddingHorizontal = 20f;
        private const float BagGridPaddingVertical = 18f;
        private const float BagGridSlotSpacing = 14f;
        private static readonly Color BagBoardColor = new Color(0.725f, 0.565f, 0.325f, 0.94f);
        private static readonly Color BagSummaryColor = new Color(0.520f, 0.365f, 0.170f, 0.68f);
        private static readonly Color BagGridColor = new Color(0.790f, 0.650f, 0.405f, 0.42f);
        private static readonly Color BagSlotColor = new Color(0.705f, 0.505f, 0.240f, 0.88f);
        private static readonly Color BagSlotEmptyColor = new Color(0.525f, 0.405f, 0.245f, 0.30f);
        private static readonly Color BagSlotInsetColor = new Color(0.300f, 0.205f, 0.095f, 0.22f);
        private static readonly Color BagTabsColor = new Color(0.505f, 0.350f, 0.155f, 0.54f);

        private void BuildBagPanel(RectTransform parent)
        {
            NormalizeSelectedBagView();
            AddSectionHeader(parent, Tr("TXT_UI_BAG_TITLE"), "bag");

            var board = CreatePanel(parent, "BagPanel", BagBoardColor);
            ApplyBattleCardShape(board, BagBoardColor);
            SetLayout(board, -1f, -1f, 1f, 1f);
            var layout = board.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)BagPanelPaddingHorizontal, (int)BagPanelPaddingHorizontal, 14, 12);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            BuildBagPanelContent(board);
        }

        private void NormalizeSelectedBagView()
        {
            if (selectedBagView == BagView.Equipment && !HasBagEquipment() && HasBagCurrency())
            {
                selectedBagView = BagView.Currency;
            }
        }

        private bool HasBagEquipment()
        {
            return runtime != null
                && runtime.State != null
                && runtime.State.Inscriptions != null
                && runtime.State.Inscriptions.Count > 0;
        }

        private bool HasBagCurrency()
        {
            if (runtime == null || runtime.State == null)
            {
                return false;
            }

            if (runtime.State.Diamond > 0 || runtime.State.Gold > 0)
            {
                return true;
            }

            if (runtime.State.StackableItems == null)
            {
                return false;
            }

            foreach (var item in runtime.State.StackableItems)
            {
                if (item != null && item.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void BuildBagPanelContent(RectTransform parent)
        {
            var content = CreateContainer(parent, "BagContent");
            SetLayout(content, -1f, -1f, 1f, 1f);
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            BuildBagSummary(content);

            if (selectedBagView == BagView.Currency)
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

        private void BuildBagSummary(RectTransform parent)
        {
            var strip = CreatePanel(parent, "BagSummaryStrip", BagSummaryColor);
            SetLayout(strip, -1f, BagSummaryHeight, 1f, 0f);
            var image = strip.GetComponent<Image>();
            image.sprite = GetPixelButtonBodySprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var title = AddStyledText(strip, GetSelectedBagViewLabel(), 26, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.Dark);
            title.rectTransform.anchorMin = new Vector2(0.055f, 0f);
            title.rectTransform.anchorMax = new Vector2(0.50f, 1f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;
            title.raycastTarget = false;

            var count = AddStyledText(strip, GetSelectedBagViewCountText(), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleRight, UiTextStyle.Body, UiTextSurface.Dark);
            count.rectTransform.anchorMin = new Vector2(0.50f, 0f);
            count.rectTransform.anchorMax = new Vector2(0.945f, 1f);
            count.rectTransform.offsetMin = Vector2.zero;
            count.rectTransform.offsetMax = Vector2.zero;
            count.raycastTarget = false;
        }

        private string GetSelectedBagViewLabel()
        {
            if (selectedBagView == BagView.Currency)
            {
                return Tr("TXT_UI_BAG_TAB_CURRENCY");
            }

            return selectedBagView == BagView.Other
                ? Tr("TXT_UI_BAG_TAB_OTHER")
                : Tr("TXT_UI_BAG_TAB_EQUIPMENT");
        }

        private string GetSelectedBagViewCountText()
        {
            if (selectedBagView == BagView.Equipment)
            {
                var count = runtime != null && runtime.State != null && runtime.State.Inscriptions != null
                    ? runtime.State.Inscriptions.Count
                    : 0;
                return count + "/" + BagEquipmentCapacity;
            }

            if (selectedBagView == BagView.Currency)
            {
                return CountCurrencyBagItems().ToString();
            }

            return "0";
        }

        private int CountCurrencyBagItems()
        {
            var count = 2;
            if (runtime == null || runtime.Store == null || runtime.Store.StackableItemDefinitions == null)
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

        private void BuildCurrencyBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "CurrencyBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreateBagGrid(panel, "CurrencyBagGrid");

            var renderedSlots = 0;
            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_DIAMOND"), "diamond", runtime.State.Diamond, AccentColor);
            renderedSlots++;
            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_GOLD"), "gold", runtime.State.Gold, new Color(0.94f, 0.62f, 0.16f, 1f));
            renderedSlots++;
            foreach (var item in runtime.Store.StackableItemDefinitions)
            {
                if (item != null && item.ItemType == "Currency")
                {
                    BuildCurrencyBagSlot(grid, FormatStackableItemName(item.Id), item.IconId, GetStackableItemCount(item.Id), ElementIconColor(item.Element));
                    renderedSlots++;
                }
            }

            FillBagGridEmptySlots(grid, renderedSlots);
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
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            var scrollImage = scroll.GetComponent<Image>();
            scrollImage.color = BagGridColor;
            scrollImage.sprite = GetBattleCardShapeSprite();
            scrollImage.type = Image.Type.Sliced;
            scrollImage.raycastTarget = false;

            var viewport = CreatePanel(scrollRect, "Viewport", Color.white);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var gridLayout = content.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = InscriptionBookBagColumns;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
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

        private RectTransform CreateBagItemSlot(RectTransform parent, string name, bool hasItem, Color accent)
        {
            var slotColor = hasItem ? BagSlotColor : BagSlotEmptyColor;
            var slot = CreatePanel(parent, name, slotColor);
            var image = slot.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = hasItem;

            var inset = CreatePanel(slot, "BagSlotInset", hasItem ? BagSlotInsetColor : new Color(0.095f, 0.066f, 0.036f, 0.18f));
            inset.anchorMin = new Vector2(0.08f, 0.08f);
            inset.anchorMax = new Vector2(0.92f, 0.92f);
            inset.offsetMin = Vector2.zero;
            inset.offsetMax = Vector2.zero;
            inset.GetComponent<Image>().raycastTarget = false;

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
                markerImage.color = new Color(accent.r, accent.g, accent.b, 0.72f);
                markerImage.raycastTarget = false;
            }

            return slot;
        }

        private void AddBagSlotCount(RectTransform slot, string count)
        {
            var countText = AddStyledText(slot, count, 22, FontStyle.Bold, AccentColor, TextAnchor.LowerRight, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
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

            var card = CreatePanel(panel, "BagEmptyHint", new Color(0.700f, 0.545f, 0.305f, 0.86f));
            var cardLayoutElement = card.gameObject.AddComponent<LayoutElement>();
            cardLayoutElement.ignoreLayout = true;
            card.anchorMin = new Vector2(0.16f, 0.72f);
            card.anchorMax = new Vector2(0.84f, 0.90f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;
            ApplyBattleCardShape(card, new Color(0.700f, 0.545f, 0.305f, 0.86f));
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
            tabsImage.sprite = GetPixelButtonBodySprite();
            tabsImage.type = Image.Type.Sliced;
            tabsImage.raycastTarget = false;

            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            AddBagTabButton(tabs, BagView.Equipment, Tr("TXT_UI_BAG_TAB_EQUIPMENT"));
            AddBagTabButton(tabs, BagView.Currency, Tr("TXT_UI_BAG_TAB_CURRENCY"));
            AddBagTabButton(tabs, BagView.Other, Tr("TXT_UI_BAG_TAB_OTHER"));
        }

        private void AddBagTabButton(RectTransform parent, BagView view, string label)
        {
            var active = selectedBagView == view;
            var button = CreateTextButton(parent, label, -1f, BagTabButtonHeight, active ? AccentColor : CardColor, delegate
            {
                selectedBagView = view;
                RefreshAll();
            });
            SetLayout(button.GetComponent<RectTransform>(), -1f, BagTabButtonHeight, 1f, 0f);
        }
    }
}
