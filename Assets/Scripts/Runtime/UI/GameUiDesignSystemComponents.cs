using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private enum UiComponentButtonKind
        {
            Primary,
            Secondary,
            Selected,
            Danger,
            Disabled,
            ResourceAction
        }

        private RectTransform CreateUiSurfacePanel(RectTransform parent, string name, Color color)
        {
            return CreateUiSurfacePanel(parent, name, color, false);
        }

        private RectTransform CreateUiSurfacePanel(RectTransform parent, string name, Color color, bool raycastTarget)
        {
            var panel = CreatePanel(parent, name, color);
            ApplyBattleCardShape(panel, color);
            SetUiComponentRaycastTarget(panel, raycastTarget);
            return panel;
        }

        private void ApplyUiSkin(RectTransform rect, string resourceName, Vector4 border, Color tint)
        {
            if (rect == null)
            {
                return;
            }

            var image = rect.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            var sprite = LoadUiSkinSprite(resourceName, border);
            if (sprite == null)
            {
                ApplyBattleCardShape(rect, tint);
                return;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        private RectTransform CreateUiDivider(RectTransform parent, string name, float preferredHeight = 2f)
        {
            var divider = CreatePanel(parent, name, new Color(0.545f, 0.398f, 0.212f, 0.36f));
            SetLayout(divider, -1f, preferredHeight, 1f, 0f);
            SetUiComponentRaycastTarget(divider, false);
            return divider;
        }

        private Text CreateUiSectionTitle(RectTransform parent, string text, float height = 40f)
        {
            var title = AddStyledText(parent, text, 26, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel, UiTextSurface.Dark);
            SetLayout(title.rectTransform, -1f, height, 1f, 0f);
            return title;
        }

        private Button CreateUiTextButton(
            RectTransform parent,
            string label,
            float width,
            float height,
            UiComponentButtonKind kind,
            UnityEngine.Events.UnityAction onClick)
        {
            return CreateUiTextButton(parent, label, width, height, kind, 28, UiFontSizeBadgeMin, onClick);
        }

        private Button CreateUiTextButton(
            RectTransform parent,
            string label,
            float width,
            float height,
            Color semanticColor,
            int fontSize,
            int minFontSize,
            UnityEngine.Events.UnityAction onClick)
        {
            return CreateUiTextButton(parent, label, width, height, ResolveUiComponentButtonKind(semanticColor), fontSize, minFontSize, onClick);
        }

        private Button CreateUiTextButton(
            RectTransform parent,
            string label,
            float width,
            float height,
            UiComponentButtonKind kind,
            int fontSize,
            int minFontSize,
            UnityEngine.Events.UnityAction onClick)
        {
            var color = ResolveUiComponentButtonColor(kind);
            var buttonObject = new GameObject(label + "UiButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            SetLayout(rect, width, height, width < 0f ? 1f : 0f, 0f);
            var image = AddImage(buttonObject, color);
            ApplyUiSkin(rect, ResolveUiComponentButtonSkinName(kind), new Vector4(34f, 34f, 28f, 28f), color);
            AddUiButtonFrame(rect, kind);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.interactable = kind != UiComponentButtonKind.Disabled;
            AddButtonClick(button, onClick);

            var text = AddStyledText(rect, label, fontSize, FontStyle.Bold, ResolveUiComponentButtonTextColor(kind), TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12f, 6f);
            text.rectTransform.offsetMax = new Vector2(-12f, -6f);
            ApplyUiTextStyle(text, UiTextStyle.Button, UiTextSurface.Button);
            ApplyButtonTextFit(text, fontSize, minFontSize);
            return button;
        }

        private Button CreateUiTabButton(
            RectTransform parent,
            string label,
            float width,
            float height,
            bool selected,
            UnityEngine.Events.UnityAction onClick)
        {
            return CreateUiTextButton(
                parent,
                label,
                width,
                height,
                selected ? UiComponentButtonKind.Selected : UiComponentButtonKind.Secondary,
                onClick);
        }

        private Button CreateUiResourceActionButton(
            RectTransform parent,
            string actionLabel,
            string iconKey,
            int cost,
            bool canAfford,
            UnityEngine.Events.UnityAction onClick)
        {
            var kind = canAfford ? UiComponentButtonKind.ResourceAction : UiComponentButtonKind.Disabled;
            var bodyColor = ResolveUiComponentButtonColor(kind);
            var buttonObject = new GameObject(actionLabel + "ResourceActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, -1f, 52f, 1f, 0f);
            var image = AddImage(buttonObject, bodyColor);
            ApplyUiSkin(buttonRect, ResolveUiComponentButtonSkinName(kind), new Vector4(34f, 34f, 28f, 28f), bodyColor);
            AddUiButtonFrame(buttonRect, kind);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.interactable = canAfford;
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var ticket = CreateUiResourceTicket(buttonRect, iconKey, cost, canAfford);
            SetLayout(ticket, 104f, 28f, 0f, 0f);

            var actionText = AddStyledText(buttonRect, actionLabel, 26, FontStyle.Bold, canAfford ? AccentColor : MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
            actionText.resizeTextForBestFit = true;
            actionText.resizeTextMinSize = 20;
            actionText.resizeTextMaxSize = 26;
            SetLayout(actionText.rectTransform, 72f, 32f, 0f, 0f);
            return button;
        }

        private RectTransform CreateUiResourceTicket(RectTransform parent, string iconKey, int value, bool enabled)
        {
            var ticketColor = enabled
                ? new Color(0.045f, 0.034f, 0.024f, 0.88f)
                : new Color(0.050f, 0.045f, 0.040f, 0.54f);
            var ticket = CreatePanel(parent, "ResourceTicket", ticketColor);
            ApplyBattleCardShape(ticket, ticketColor);
            SetUiComponentRaycastTarget(ticket, false);

            var layout = ticket.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;

            AddIconImage(ticket, iconKey, 22f);
            var costText = AddStyledText(ticket, value.ToString(), 23, FontStyle.Bold, enabled ? TextColor : MutedTextColor, TextAnchor.MiddleLeft, UiTextStyle.Button, UiTextSurface.Dark);
            costText.resizeTextForBestFit = true;
            costText.resizeTextMinSize = 18;
            costText.resizeTextMaxSize = 23;
            SetLayout(costText.rectTransform, 58f, 26f, 0f, 0f);
            return ticket;
        }

        private RectTransform CreateUiStorageSlot(RectTransform parent, string name, Color? accent = null)
        {
            return CreateUiStorageSlot(parent, name, new Color(0.070f, 0.052f, 0.038f, 0.92f), false, accent);
        }

        private RectTransform CreateUiStorageSlot(RectTransform parent, string name, Color bodyColor, bool interactable, Color? accent = null)
        {
            var slot = CreateUiSurfacePanel(parent, name, bodyColor, interactable);
            ApplyUiSkin(slot, "ui_slot_item", new Vector4(24f, 24f, 24f, 24f), bodyColor);
            AddUiStorageSlotFrame(slot, interactable ? 0.76f : 0.52f);
            if (accent.HasValue)
            {
                var marker = CreatePanel(slot, "SlotAccent", accent.Value);
                var markerImage = marker.GetComponent<Image>();
                markerImage.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Primary);
                markerImage.type = Image.Type.Sliced;
                markerImage.color = new Color(accent.Value.r, accent.Value.g, accent.Value.b, 0.76f);
                SetUiComponentRaycastTarget(marker, false);
                SetUiIgnoreLayout(marker);
                marker.anchorMin = new Vector2(0f, 0f);
                marker.anchorMax = new Vector2(1f, 0f);
                marker.pivot = new Vector2(0.5f, 0f);
                marker.offsetMin = new Vector2(4f, 2f);
                marker.offsetMax = new Vector2(-4f, 5f);
            }

            return slot;
        }

        private RectTransform CreateUiModalPanel(RectTransform parent, string name)
        {
            var panel = CreateUiSurfacePanel(parent, name, PanelColor);
            ApplyUiSkin(panel, "ui_panel_modal", new Vector4(40f, 40f, 40f, 40f), PanelColor);
            return panel;
        }

        private RectTransform CreateUiListItem(RectTransform parent, string name, Color color, bool interactable = false)
        {
            var item = CreateUiSurfacePanel(parent, name, color, interactable);
            AddUiStorageSlotFrame(item, 0.58f);
            return item;
        }

        private RectTransform CreateUiInfoBadge(RectTransform parent, string name, Color color)
        {
            var badge = CreateUiSurfacePanel(parent, name, color);
            AddUiStorageSlotFrame(badge, 0.42f);
            return badge;
        }

        private RectTransform CreateUiProgressTrack(RectTransform parent, string name, Color color)
        {
            var track = CreateUiSurfacePanel(parent, name, color);
            AddUiStorageSlotFrame(track, 0.38f);
            return track;
        }

        private static void AddUiStorageSlotFrame(RectTransform target, float alpha)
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

            outline.effectColor = new Color(0.460f, 0.380f, 0.290f, alpha);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private void AddUiButtonFrame(RectTransform rect, UiComponentButtonKind kind)
        {
            var canHighlight = kind != UiComponentButtonKind.Disabled;
            var rustAlpha = kind == UiComponentButtonKind.Selected ? 0.96f : kind == UiComponentButtonKind.ResourceAction ? 0.92f : 0.24f;
            var goldAlpha = kind == UiComponentButtonKind.ResourceAction ? 0.36f : canHighlight ? 0.24f : 0.08f;

            var top = CreatePanel(rect, "UiButtonTopLight", new Color(0.835f, 0.604f, 0.208f, goldAlpha));
            SetUiComponentRaycastTarget(top, false);
            SetUiIgnoreLayout(top);
            top.anchorMin = new Vector2(0.05f, 1f);
            top.anchorMax = new Vector2(0.95f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(0f, -4f);
            top.offsetMax = new Vector2(0f, -1f);

            var rim = CreatePanel(rect, "UiButtonBronzeRim", new Color(0.545f, 0.398f, 0.212f, canHighlight ? 0.34f : 0.12f));
            SetUiComponentRaycastTarget(rim, false);
            SetUiIgnoreLayout(rim);
            rim.anchorMin = new Vector2(0.04f, 0.96f);
            rim.anchorMax = new Vector2(0.96f, 0.96f);
            rim.pivot = new Vector2(0.5f, 1f);
            rim.offsetMin = new Vector2(0f, -1f);
            rim.offsetMax = new Vector2(0f, 1f);

            var bottom = CreatePanel(rect, "UiButtonBottomShade", new Color(0.025f, 0.020f, 0.014f, 0.32f));
            SetUiComponentRaycastTarget(bottom, false);
            SetUiIgnoreLayout(bottom);
            bottom.anchorMin = new Vector2(0.05f, 0f);
            bottom.anchorMax = new Vector2(0.95f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.offsetMin = new Vector2(0f, 1f);
            bottom.offsetMax = new Vector2(0f, 5f);

            if (kind == UiComponentButtonKind.Selected || kind == UiComponentButtonKind.ResourceAction)
            {
                var side = CreatePanel(rect, "UiButtonRustSide", new Color(0.560f, 0.247f, 0.184f, rustAlpha));
                SetUiComponentRaycastTarget(side, false);
                SetUiIgnoreLayout(side);
                side.anchorMin = new Vector2(0f, 0.18f);
                side.anchorMax = new Vector2(0f, 0.82f);
                side.pivot = new Vector2(0f, 0.5f);
                side.offsetMin = new Vector2(1f, 0f);
                side.offsetMax = new Vector2(5f, 0f);
                side.SetAsFirstSibling();
            }

            bottom.SetAsFirstSibling();
            rim.SetAsFirstSibling();
            top.SetAsFirstSibling();
        }

        private static Color ResolveUiComponentButtonColor(UiComponentButtonKind kind)
        {
            switch (kind)
            {
                case UiComponentButtonKind.Primary:
                    return new Color(0.835f, 0.604f, 0.208f, 0.98f);
                case UiComponentButtonKind.Selected:
                    return new Color(0.560f, 0.247f, 0.184f, 0.98f);
                case UiComponentButtonKind.Danger:
                    return new Color(0.430f, 0.142f, 0.122f, 0.96f);
                case UiComponentButtonKind.Disabled:
                    return new Color(0.145f, 0.125f, 0.106f, 0.70f);
                case UiComponentButtonKind.ResourceAction:
                case UiComponentButtonKind.Secondary:
                default:
                    return new Color(0.190f, 0.158f, 0.130f, 0.98f);
            }
        }

        private UiComponentButtonKind ResolveUiComponentButtonKind(Color color)
        {
            if (ColorsApproximatelyEqual(color, AccentColor))
            {
                return UiComponentButtonKind.Primary;
            }

            if (color.r > 0.42f && color.g < 0.24f && color.b < 0.20f)
            {
                return UiComponentButtonKind.Danger;
            }

            if (color.r > 0.44f && color.g > 0.18f && color.g < 0.34f && color.b < 0.25f)
            {
                return UiComponentButtonKind.Selected;
            }

            return UiComponentButtonKind.Secondary;
        }

        private static string ResolveUiComponentButtonSkinName(UiComponentButtonKind kind)
        {
            switch (kind)
            {
                case UiComponentButtonKind.Primary:
                case UiComponentButtonKind.ResourceAction:
                    return "ui_button_primary";
                case UiComponentButtonKind.Selected:
                    return "ui_tab_active";
                case UiComponentButtonKind.Danger:
                    return "ui_button_danger";
                case UiComponentButtonKind.Disabled:
                    return "ui_button_disabled";
                case UiComponentButtonKind.Secondary:
                default:
                    return "ui_button_secondary";
            }
        }

        private static Color ResolveUiComponentButtonTextColor(UiComponentButtonKind kind)
        {
            return kind == UiComponentButtonKind.Disabled
                ? new Color(0.68f, 0.62f, 0.52f, 1f)
                : new Color(1.00f, 0.94f, 0.72f, 1f);
        }

        private static void SetUiIgnoreLayout(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            var layout = rect.gameObject.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = rect.gameObject.AddComponent<LayoutElement>();
            }

            layout.ignoreLayout = true;
        }

        private static void SetUiComponentRaycastTarget(RectTransform rect, bool enabled)
        {
            if (rect == null)
            {
                return;
            }

            var graphics = rect.GetComponentsInChildren<Graphic>(true);
            for (var i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = enabled;
            }
        }
    }
}
