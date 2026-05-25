using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const int BagGridVisibleSlotMinimum = 30;
        private const float BagTabBarHeight = 72f;
        private const float BagTabButtonHeight = 56f;
        private const float BagPanelPaddingHorizontal = 18f;
        private const float BagGridPaddingHorizontal = 22f;
        private const float BagGridPaddingVertical = 20f;
        private const float BagGridSlotSpacing = 14f;
        private static readonly Color BagBoardColor = new Color(0.485f, 0.345f, 0.175f, 0.94f);
        private static readonly Color BagGridColor = new Color(0.245f, 0.175f, 0.095f, 0.68f);
        private static readonly Color BagSlotColor = new Color(0.505f, 0.365f, 0.190f, 0.84f);
        private static readonly Color BagSlotEmptyColor = new Color(0.245f, 0.175f, 0.095f, 0.28f);
        private static readonly Color BagSlotInsetColor = new Color(0.095f, 0.066f, 0.036f, 0.34f);
        private static readonly Color BagTabsColor = new Color(0.330f, 0.220f, 0.105f, 0.72f);

        private void BuildBagPanel(RectTransform parent)
        {
            NormalizeSelectedBagView();
            AddSectionHeader(parent, Tr("TXT_UI_BAG_TITLE"), "bag");

            var board = CreatePanel(parent, "BagPanel", BagBoardColor);
            ApplyBattleCardShape(board, BagBoardColor);
            SetLayout(board, -1f, -1f, 1f, 1f);
            var layout = board.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)BagPanelPaddingHorizontal, (int)BagPanelPaddingHorizontal, 16, 14);
            layout.spacing = 12f;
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
            contentLayout.childForceExpandHeight = true;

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

        private void BuildCurrencyBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "CurrencyBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreateBagGrid(panel, "CurrencyBagGrid");
            var gridImage = grid.GetComponent<Image>();
            gridImage.raycastTarget = false;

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

            AddBagSlotLabel(slot, label);

            var iconRoot = CreatePanel(slot, "CurrencyIconRoot", Color.clear);
            iconRoot.anchorMin = new Vector2(0.5f, 0.5f);
            iconRoot.anchorMax = new Vector2(0.5f, 0.5f);
            iconRoot.pivot = new Vector2(0.5f, 0.5f);
            iconRoot.sizeDelta = new Vector2(56f, 56f);
            iconRoot.anchoredPosition = new Vector2(0f, -2f);
            iconRoot.GetComponent<Image>().raycastTarget = false;
            var icon = AddIconImage(iconRoot, iconKey, 56f);
            icon.color = icons.ContainsKey(iconKey) ? Color.white : color;
            icon.raycastTarget = false;

            AddBagSlotCount(slot, GameUiDisplayRules.FormatLargeNumber(count));
        }

        private RectTransform CreateBagGrid(RectTransform parent, string name)
        {
            var grid = CreatePanel(parent, name, BagGridColor);
            SetLayout(grid, -1f, -1f, 1f, 1f);
            Stretch(grid);
            var gridImage = grid.GetComponent<Image>();
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            gridImage.raycastTarget = false;
            var gridElement = grid.GetComponent<LayoutElement>();
            gridElement.minHeight = 760f;
            var gridLayout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            gridLayout.Columns = InscriptionBookBagColumns;
            gridLayout.Spacing = BagGridSlotSpacing;
            gridLayout.padding = new RectOffset((int)BagGridPaddingHorizontal, (int)BagGridPaddingHorizontal, (int)BagGridPaddingVertical, (int)BagGridPaddingVertical);
            return grid;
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
                marker.sizeDelta = new Vector2(0f, 5f);
                marker.anchoredPosition = Vector2.zero;
                var markerImage = marker.GetComponent<Image>();
                markerImage.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Primary);
                markerImage.type = Image.Type.Sliced;
                markerImage.color = new Color(accent.r, accent.g, accent.b, 0.72f);
                markerImage.raycastTarget = false;
            }

            return slot;
        }

        private void AddBagSlotLabel(RectTransform slot, string label)
        {
            var labelText = AddStyledText(slot, label, 18, FontStyle.Bold, TextColor, TextAnchor.UpperCenter, UiTextStyle.Body, UiTextSurface.Dark);
            labelText.rectTransform.anchorMin = new Vector2(0.08f, 0.66f);
            labelText.rectTransform.anchorMax = new Vector2(0.92f, 0.96f);
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;
            labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
            labelText.verticalOverflow = VerticalWrapMode.Truncate;
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = 14;
            labelText.resizeTextMaxSize = 18;
            labelText.raycastTarget = false;
        }

        private void AddBagSlotCount(RectTransform slot, string count)
        {
            var countText = AddStyledText(slot, count, 20, FontStyle.Bold, AccentColor, TextAnchor.LowerRight, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            countText.rectTransform.anchorMin = new Vector2(0.08f, 0.05f);
            countText.rectTransform.anchorMax = new Vector2(0.95f, 0.34f);
            countText.rectTransform.offsetMin = Vector2.zero;
            countText.rectTransform.offsetMax = Vector2.zero;
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            countText.verticalOverflow = VerticalWrapMode.Truncate;
            countText.resizeTextForBestFit = true;
            countText.resizeTextMinSize = 16;
            countText.resizeTextMaxSize = 20;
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
            var grid = CreateBagGrid(parent, "BagEmptyGrid");
            FillBagGridEmptySlots(grid, 0);

            var card = CreatePanel(grid, "BagEmptyHint", new Color(0.130f, 0.090f, 0.050f, 0.82f));
            var cardLayoutElement = card.gameObject.AddComponent<LayoutElement>();
            cardLayoutElement.ignoreLayout = true;
            card.anchorMin = new Vector2(0.12f, 0.70f);
            card.anchorMax = new Vector2(0.88f, 0.90f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;
            card.GetComponent<Image>().raycastTarget = false;
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            AddIconImage(card, "bag", 34f);
            var titleText = AddCompactText(card, title, UiFontSizeCompactMin, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(titleText.rectTransform, -1f, 28f, 1f, 0f);
            var hintText = AddCompactText(card, hint, UiFontSizeBadgeMin, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleCenter);
            SetLayout(hintText.rectTransform, -1f, 24f, 1f, 0f);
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
