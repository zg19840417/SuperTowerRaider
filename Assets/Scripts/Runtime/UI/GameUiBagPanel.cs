using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildBagPanel(RectTransform parent)
        {
            NormalizeSelectedBagView();
            AddSectionHeader(parent, Tr("TXT_UI_BAG_TITLE"), "bag");
            BuildBagPanelContent(parent);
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
            if (selectedBagView == BagView.Currency)
            {
                BuildCurrencyBagPanel(parent);
            }
            else if (selectedBagView == BagView.Other)
            {
                BuildCompactBagEmptyCard(parent, Tr("TXT_UI_BAG_OTHER_EMPTY"), Tr("TXT_UI_BAG_OTHER_EMPTY_HINT"));
            }
            else
            {
                BuildInscriptionBookBagPanel(parent);
            }

            BuildBagTabs(parent);
        }

        private void BuildCurrencyBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "CurrencyBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreatePanel(panel, "CurrencyBagGrid", new Color(0.070f, 0.048f, 0.030f, 0.96f));
            grid.anchorMin = new Vector2(0.02f, 0.12f);
            grid.anchorMax = new Vector2(0.98f, 0.98f);
            grid.offsetMin = Vector2.zero;
            grid.offsetMax = Vector2.zero;
            var gridImage = grid.GetComponent<Image>();
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            gridImage.raycastTarget = false;
            var gridLayout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            gridLayout.Columns = InscriptionBookBagColumns;
            gridLayout.Spacing = 14f;
            gridLayout.padding = new RectOffset(18, 18, 18, 18);

            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_DIAMOND"), "diamond", runtime.State.Diamond, AccentColor);
            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_GOLD"), "gold", runtime.State.Gold, new Color(0.94f, 0.62f, 0.16f, 1f));
            foreach (var item in runtime.Store.StackableItemDefinitions)
            {
                if (item != null && item.ItemType == "Currency")
                {
                    BuildCurrencyBagSlot(grid, FormatStackableItemName(item.Id), item.IconId, GetStackableItemCount(item.Id), ElementIconColor(item.Element));
                }
            }
        }

        private void BuildCurrencyBagSlot(RectTransform parent, string label, string iconKey, int count, Color color)
        {
            var slot = CreatePanel(parent, "CurrencyBagSlot", new Color(0.155f, 0.112f, 0.072f, 1f));
            var image = slot.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            AddCardButton(slot, delegate { AddLog(label + "：" + GameUiDisplayRules.FormatLargeNumber(count), false); });

            var inset = CreatePanel(slot, "CurrencySlotInset", new Color(0.025f, 0.018f, 0.012f, 0.22f));
            inset.anchorMin = new Vector2(0.08f, 0.08f);
            inset.anchorMax = new Vector2(0.92f, 0.92f);
            inset.offsetMin = Vector2.zero;
            inset.offsetMax = Vector2.zero;
            inset.GetComponent<Image>().raycastTarget = false;

            var iconRoot = CreatePanel(slot, "CurrencyIconRoot", Color.clear);
            iconRoot.anchorMin = new Vector2(0.5f, 0.5f);
            iconRoot.anchorMax = new Vector2(0.5f, 0.5f);
            iconRoot.pivot = new Vector2(0.5f, 0.5f);
            iconRoot.sizeDelta = new Vector2(56f, 56f);
            iconRoot.anchoredPosition = Vector2.zero;
            iconRoot.GetComponent<Image>().raycastTarget = false;
            var icon = AddIconImage(iconRoot, iconKey, 56f);
            icon.color = icons.ContainsKey(iconKey) ? Color.white : color;
            icon.raycastTarget = false;

            var countText = AddStyledText(slot, GameUiDisplayRules.FormatLargeNumber(count), 18, FontStyle.Bold, AccentColor, TextAnchor.LowerRight, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            countText.rectTransform.anchorMin = new Vector2(0.08f, 0.05f);
            countText.rectTransform.anchorMax = new Vector2(0.95f, 0.34f);
            countText.rectTransform.offsetMin = Vector2.zero;
            countText.rectTransform.offsetMax = Vector2.zero;
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            countText.verticalOverflow = VerticalWrapMode.Truncate;
            countText.raycastTarget = false;
        }

        private void BuildBagTabs(RectTransform parent)
        {
            var tabs = CreatePanel(parent, "BagTabs", new Color(0.08f, 0.055f, 0.032f, 0.90f));
            SetLayout(tabs, -1f, 72f, 1f, 0f);
            tabs.anchorMin = new Vector2(0.02f, 0.00f);
            tabs.anchorMax = new Vector2(0.98f, 0.00f);
            tabs.pivot = new Vector2(0.5f, 0f);
            tabs.offsetMin = new Vector2(0f, 8f);
            tabs.offsetMax = new Vector2(0f, 80f);
            var tabsImage = tabs.GetComponent<Image>();
            tabsImage.sprite = GetPixelButtonBodySprite();
            tabsImage.type = Image.Type.Sliced;
            tabsImage.raycastTarget = false;

            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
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
            var button = CreateCompactTextButton(parent, label, -1f, 56f, active ? AccentColor : CardColor, delegate
            {
                selectedBagView = view;
                RefreshAll();
            });
            SetLayout(button.GetComponent<RectTransform>(), -1f, 56f, 1f, 0f);
        }
    }
}
