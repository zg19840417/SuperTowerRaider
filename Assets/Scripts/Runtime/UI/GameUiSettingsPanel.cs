using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const float SettingsPanelHeight = 602f;
        private const float SettingsActionButtonWidth = 312f;
        private const float SettingsActionButtonHeight = 92f;

        private void BuildSettingsPanel(RectTransform parent)
        {
            AddPlainSectionHeader(parent, Tr("TXT_UI_SETTINGS"));

            var shell = CreatePanel(parent, "SettingsPanelShell", new Color(0.105f, 0.072f, 0.041f, 0.96f));
            SetFixedHeightLayout(shell, SettingsPanelHeight);
            var shellImage = shell.GetComponent<Image>();
            shellImage.sprite = GetBattleCardShapeSprite();
            shellImage.type = Image.Type.Sliced;
            shellImage.raycastTarget = false;

            var shellLayout = shell.gameObject.AddComponent<VerticalLayoutGroup>();
            shellLayout.padding = new RectOffset(54, 54, 24, 26);
            shellLayout.spacing = 20f;
            shellLayout.childAlignment = TextAnchor.UpperCenter;
            shellLayout.childControlWidth = true;
            shellLayout.childControlHeight = false;
            shellLayout.childForceExpandWidth = true;
            shellLayout.childForceExpandHeight = false;

            BuildSettingsAccountPlate(shell);
            BuildSettingsActionGrid(shell);
            BuildSettingsDangerAction(shell);
        }

        private void BuildSettingsAccountPlate(RectTransform parent)
        {
            var plate = CreatePanel(parent, "SettingsAccountPlate", new Color(0.205f, 0.145f, 0.078f, 0.98f));
            SetFixedHeightLayout(plate, 116f);
            var image = plate.GetComponent<Image>();
            image.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Disabled);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var layout = plate.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 12, 14);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = AddStyledText(plate, Tr("TXT_UI_SETTINGS_ACCOUNT_STATUS"), 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel, UiTextSurface.Dark);
            SetLayout(title.rectTransform, -1f, 30f, 1f, 0f);

            var row = CreatePanel(plate, "SettingsAccountStatusRow", new Color(0.095f, 0.066f, 0.038f, 0.96f));
            SetLayout(row, -1f, 44f, 1f, 0f);
            var rowImage = row.GetComponent<Image>();
            rowImage.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Disabled);
            rowImage.type = Image.Type.Sliced;
            rowImage.raycastTarget = false;

            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(18, 18, 4, 4);
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            var reputation = AddStyledText(row, string.Format(Tr("TXT_UI_REPUTATION_VALUE"), runtime.State.LegionReputation), 26, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatValue, UiTextSurface.Dark);
            reputation.horizontalOverflow = HorizontalWrapMode.Wrap;
            reputation.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(reputation.rectTransform, -1f, 36f, 1f, 0f);
        }

        private void BuildSettingsActionGrid(RectTransform parent)
        {
            var grid = CreateContainer(parent, "SettingsMainActionGrid");
            SetFixedHeightLayout(grid, 212f);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 2;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            gridLayout.spacing = new Vector2(20f, 18f);
            gridLayout.cellSize = new Vector2(SettingsActionButtonWidth, SettingsActionButtonHeight);

            CreateSettingsMenuButton(grid, Tr("TXT_UI_SAVE"), "save", CardColor, SaveGame);
            CreateSettingsMenuButton(grid, Tr("TXT_UI_LOAD"), "load", CardColor, LoadGame);
            CreateSettingsMenuButton(grid, Tr("TXT_UI_CODEX"), "nav_bag", CardColor, ShowCodexModal);
        }

        private void BuildSettingsDangerAction(RectTransform parent)
        {
            var dangerPlate = CreatePanel(parent, "SettingsDangerPlate", new Color(0.145f, 0.067f, 0.045f, 0.92f));
            SetFixedHeightLayout(dangerPlate, 108f);
            var image = dangerPlate.GetComponent<Image>();
            image.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Danger);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var layout = dangerPlate.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 18, 18);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var dangerButton = CreateSettingsMenuButton(dangerPlate, Tr("TXT_UI_RESET_ACCOUNT"), "settings", ResolveDangerButtonColor(), ResetAccount);
            SetFixedLayout(dangerButton.GetComponent<RectTransform>(), 460f, 72f);
        }

        private Button CreateSettingsMenuButton(RectTransform parent, string label, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "SettingsMenuButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetFixedLayout(buttonRect, SettingsActionButtonWidth, SettingsActionButtonHeight);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Standard);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, onClick ?? delegate { });

            var layout = buttonObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 22, 12, 12);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            AddSettingsIcon(buttonRect, iconKey, color);
            var text = AddStyledText(buttonRect, label, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.Button, UiTextSurface.Button);
            SetLayout(text.rectTransform, -1f, 58f, 1f, 0f);
            ApplyButtonTextFit(text, 28, 20);
            return button;
        }

        private void AddSettingsIcon(RectTransform parent, string iconKey, Color buttonColor)
        {
            var frame = CreatePanel(parent, "SettingsIconFrame", ColorsApproximatelyEqual(buttonColor, ResolveDangerButtonColor())
                ? new Color(0.19f, 0.052f, 0.032f, 0.96f)
                : new Color(0.11f, 0.078f, 0.045f, 0.96f));
            SetFixedLayout(frame, 46f, 46f);
            var frameImage = frame.GetComponent<Image>();
            frameImage.sprite = GetPixelButtonBodySprite(PixelButtonStyle.Disabled);
            frameImage.type = Image.Type.Sliced;
            frameImage.raycastTarget = false;

            var layout = frame.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddIconImage(frame, iconKey, 32f);
        }

        private static Color ResolveDangerButtonColor()
        {
            return new Color(0.52f, 0.18f, 0.11f, 1f);
        }
    }
}
