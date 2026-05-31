using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private Sprite loginBackgroundSprite;

        private void ShowLoginScreen()
        {
            loginScreenVisible = true;
            StopAutomaticTowerRun();
            BuildLoginScreen();
        }

        private void UpdateLoginScreenVisibility()
        {
            if (!loginScreenVisible)
            {
                if (loginLayer != null)
                {
                    loginLayer.gameObject.SetActive(false);
                    ConfigureOverlayLayer(loginLayer, false, false);
                }

                return;
            }

            BuildLoginScreen();
        }

        private void EnterGameFromLogin()
        {
            loginScreenVisible = false;
            activePanel = MainPanel.Camp;
            explorationViewMode = ExplorationViewMode.Map;
            if (loginLayer != null)
            {
                ClearChildren(loginLayer);
                loginLayer.gameObject.SetActive(false);
                ConfigureOverlayLayer(loginLayer, false, false);
            }

            RefreshAll();
        }

        private void BuildLoginScreen()
        {
            if (loginLayer == null)
            {
                return;
            }

            ClearChildren(loginLayer);
            loginLayer.gameObject.SetActive(true);
            ConfigureOverlayLayer(loginLayer, true, true);
            RefreshOverlayLayerOrder();

            var background = CreatePanel(loginLayer, "LoginBackground", new Color(0.055f, 0.072f, 0.078f, 1f));
            Stretch(background);
            background.GetComponent<Image>().raycastTarget = false;
            var hasBackgroundArt = AddLoginBackgroundArt(background);
            AddLoginBackdrop(background, hasBackgroundArt);

            var safe = CreateContainer(loginLayer, "LoginSafe");
            safe.anchorMin = new Vector2(0.055f, 0.045f);
            safe.anchorMax = new Vector2(0.945f, 0.955f);
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;

            AddLoginAgeBadge(safe);
            AddLoginUtilityButtons(safe);
            AddLoginReferenceTitle(safe);
            if (!hasBackgroundArt)
            {
                AddLoginHeroGroup(safe);
            }

            AddLoginServerSelector(safe);
            AddLoginEnterButton(safe);
            AddLoginFooterText(safe);
        }

        private bool AddLoginBackgroundArt(RectTransform parent)
        {
            var sprite = LoadLoginBackgroundSprite();
            if (sprite == null)
            {
                return false;
            }

            var image = parent.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            return true;
        }

        private Sprite LoadLoginBackgroundSprite()
        {
            if (loginBackgroundSprite != null)
            {
                return loginBackgroundSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/Login/login_background");
            if (texture == null)
            {
                return null;
            }

            loginBackgroundSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return loginBackgroundSprite;
        }

        private void AddLoginBackdrop(RectTransform parent, bool hasBackgroundArt)
        {
            if (hasBackgroundArt)
            {
                return;
            }

            var topShade = CreatePanel(parent, "LoginTopShade", new Color(0.030f, 0.039f, 0.046f, 0.64f));
            topShade.GetComponent<Image>().raycastTarget = false;
            topShade.anchorMin = new Vector2(0f, 0.56f);
            topShade.anchorMax = new Vector2(1f, 1f);
            topShade.offsetMin = Vector2.zero;
            topShade.offsetMax = Vector2.zero;

            AddLoginFlameWing(parent, "LeftWing", new Vector2(0f, 0.16f), new Vector2(0.44f, 0.66f), new Color(0.48f, 0.06f, 0.045f, 0.82f));
            AddLoginFlameWing(parent, "RightWing", new Vector2(0.56f, 0.16f), new Vector2(1f, 0.66f), new Color(0.55f, 0.08f, 0.050f, 0.82f));

            var bottom = CreatePanel(parent, "LoginBottomEmbers", new Color(0.22f, 0.055f, 0.026f, 0.82f));
            bottom.GetComponent<Image>().raycastTarget = false;
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0.18f);
            bottom.offsetMin = Vector2.zero;
            bottom.offsetMax = Vector2.zero;

            for (var i = 0; i < 8; i++)
            {
                var ember = CreatePanel(parent, "LoginEmber" + i, new Color(1f, 0.50f, 0.16f, 0.52f));
                ember.anchorMin = new Vector2(0.15f + i * 0.095f, 0.20f + (i % 3) * 0.055f);
                ember.anchorMax = ember.anchorMin;
                ember.pivot = new Vector2(0.5f, 0.5f);
                ember.sizeDelta = new Vector2(7f + i % 2 * 5f, 7f + i % 2 * 5f);
                var emberImage = ember.GetComponent<Image>();
                emberImage.sprite = GetBattleCardShapeSprite();
                emberImage.raycastTarget = false;
            }
        }

        private void AddLoginFlameWing(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var wing = CreatePanel(parent, "Login" + name, color);
            wing.anchorMin = min;
            wing.anchorMax = max;
            wing.offsetMin = Vector2.zero;
            wing.offsetMax = Vector2.zero;
            var wingImage = wing.GetComponent<Image>();
            wingImage.sprite = GetBattleCardShapeSprite();
            wingImage.type = Image.Type.Sliced;
            wingImage.raycastTarget = false;
        }

        private void AddLoginTitle(RectTransform parent)
        {
            var crest = AddText(parent, Tr("TXT_UI_LOGIN_TITLE"), 76, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            crest.rectTransform.anchorMin = new Vector2(0f, 0.80f);
            crest.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            crest.rectTransform.offsetMin = Vector2.zero;
            crest.rectTransform.offsetMax = Vector2.zero;
            crest.horizontalOverflow = HorizontalWrapMode.Wrap;
            crest.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(crest);

            var subtitle = AddText(parent, "Super Tower Raider", 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 0.775f);
            subtitle.rectTransform.anchorMax = new Vector2(1f, 0.815f);
            subtitle.rectTransform.offsetMin = Vector2.zero;
            subtitle.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(subtitle);
        }

        private void AddLoginReferenceTitle(RectTransform parent)
        {
            var crest = AddText(parent, Tr("TXT_UI_LOGIN_TITLE"), 76, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            crest.rectTransform.anchorMin = new Vector2(0f, 0.74f);
            crest.rectTransform.anchorMax = new Vector2(1f, 0.91f);
            crest.rectTransform.offsetMin = Vector2.zero;
            crest.rectTransform.offsetMax = Vector2.zero;
            crest.horizontalOverflow = HorizontalWrapMode.Wrap;
            crest.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(crest);

            var subtitle = AddText(parent, Tr("TXT_UI_LOGIN_SUBTITLE"), 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 0.715f);
            subtitle.rectTransform.anchorMax = new Vector2(1f, 0.755f);
            subtitle.rectTransform.offsetMin = Vector2.zero;
            subtitle.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(subtitle);
        }

        private void AddLoginAgeBadge(RectTransform parent)
        {
            var badge = CreatePanel(parent, "LoginAgeBadge", new Color(0.95f, 0.60f, 0.22f, 0.96f));
            badge.anchorMin = new Vector2(0.015f, 0.945f);
            badge.anchorMax = badge.anchorMin;
            badge.pivot = new Vector2(0f, 1f);
            badge.sizeDelta = new Vector2(112f, 142f);
            badge.anchoredPosition = Vector2.zero;
            ApplyBattleCardShape(badge, badge.GetComponent<Image>().color);
            var layout = badge.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 10, 8);
            layout.spacing = 1f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            AddStyledCompactText(badge, Tr("TXT_UI_LOGIN_AGE"), 42, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Button);
            AddStyledCompactText(badge, Tr("TXT_UI_LOGIN_AGE_HINT"), 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Button);
        }

        private void AddLoginUtilityButtons(RectTransform parent)
        {
            AddLoginUtilityButton(parent, "settings", Tr("TXT_UI_LOGIN_CLEAR_CACHE"), new Vector2(0.015f, 0.770f), true, delegate { ShowLoginPlaceholderModal("TXT_UI_LOGIN_CLEAR_CACHE"); });
            AddLoginUtilityButton(parent, "team", Tr("TXT_UI_LOGIN_CUSTOMER_SERVICE"), new Vector2(0.980f, 0.790f), false, delegate { ShowLoginPlaceholderModal("TXT_UI_LOGIN_CUSTOMER_SERVICE"); });
            AddLoginUtilityButton(parent, "battle", Tr("TXT_UI_LOGIN_NOTICE"), new Vector2(0.980f, 0.690f), false, delegate { ShowLoginPlaceholderModal("TXT_UI_LOGIN_NOTICE"); });
            AddLoginUtilityButton(parent, "load", Tr("TXT_UI_LOGIN_AGREEMENT"), new Vector2(0.980f, 0.590f), false, delegate { ShowLoginPlaceholderModal("TXT_UI_LOGIN_AGREEMENT"); });
            AddLoginUtilityButton(parent, "save", Tr("TXT_UI_LOGIN_PRIVACY"), new Vector2(0.980f, 0.490f), false, delegate { ShowLoginPlaceholderModal("TXT_UI_LOGIN_PRIVACY"); });
        }

        private void AddLoginUtilityButton(RectTransform parent, string iconKey, string label, Vector2 anchor, bool leftSide, UnityEngine.Events.UnityAction onClick)
        {
            var root = CreateContainer(parent, "LoginUtilityButton");
            root.anchorMin = anchor;
            root.anchorMax = anchor;
            root.pivot = new Vector2(leftSide ? 0f : 1f, 0.5f);
            root.sizeDelta = new Vector2(126f, 136f);
            root.anchoredPosition = Vector2.zero;

            var buttonRect = CreateLoginUtilityIconButton(root, iconKey, onClick);
            buttonRect.anchorMin = new Vector2(0.5f, 0.62f);
            buttonRect.anchorMax = buttonRect.anchorMin;
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = Vector2.zero;

            var text = AddStyledCompactText(root, label, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Button);
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            text.rectTransform.offsetMin = new Vector2(0f, 0f);
            text.rectTransform.offsetMax = new Vector2(0f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 20;
        }

        private RectTransform CreateLoginUtilityIconButton(RectTransform parent, string iconKey, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(iconKey + "LoginUtilityButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(88f, 88f);

            var image = AddImage(buttonObject, new Color(0.38f, 0.58f, 0.78f, 0.96f));
            image.sprite = CreateCircleSprite(new Color(0.38f, 0.58f, 0.78f, 0.96f), new Color(0.66f, 0.80f, 0.92f, 1f));
            image.type = Image.Type.Simple;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 12);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            AddIconImage(rect, iconKey, 52f);
            return rect;
        }

        private void AddLoginServerSelector(RectTransform parent)
        {
            var serverObject = new GameObject("LoginServerSelector", typeof(RectTransform), typeof(Image), typeof(Button));
            serverObject.transform.SetParent(parent, false);
            var rect = serverObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.245f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(560f, 58f);
            rect.anchoredPosition = Vector2.zero;

            var image = AddImage(serverObject, new Color(0.08f, 0.055f, 0.040f, 0.54f));
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;

            var button = serverObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, ShowLoginServerListModal);

            var latest = AddStyledText(rect, Tr("TXT_UI_LOGIN_SERVER_LATEST"), 24, FontStyle.Bold, new Color(0.45f, 1f, 0.70f, 1f), TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
            latest.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            latest.rectTransform.anchorMax = new Vector2(0.23f, 1f);
            latest.rectTransform.offsetMin = Vector2.zero;
            latest.rectTransform.offsetMax = Vector2.zero;

            var status = CreatePanel(rect, "LoginServerDot", new Color(1f, 0.22f, 0.10f, 0.96f));
            status.anchorMin = new Vector2(0.28f, 0.5f);
            status.anchorMax = status.anchorMin;
            status.pivot = new Vector2(0.5f, 0.5f);
            status.sizeDelta = new Vector2(28f, 28f);
            status.anchoredPosition = Vector2.zero;
            status.GetComponent<Image>().sprite = CreateCircleSprite(new Color(1f, 0.22f, 0.10f, 0.96f), new Color(1f, 0.70f, 0.28f, 1f));
            status.GetComponent<Image>().raycastTarget = false;

            var current = AddStyledText(rect, Tr("TXT_UI_LOGIN_SERVER_CURRENT"), 25, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, UiTextStyle.Button, UiTextSurface.Dark);
            current.rectTransform.anchorMin = new Vector2(0.33f, 0f);
            current.rectTransform.anchorMax = new Vector2(0.73f, 1f);
            current.rectTransform.offsetMin = Vector2.zero;
            current.rectTransform.offsetMax = Vector2.zero;

            var switchText = AddStyledText(rect, Tr("TXT_UI_LOGIN_SWITCH_SERVER"), 24, FontStyle.Bold, new Color(1f, 0.86f, 0.46f, 1f), TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
            switchText.rectTransform.anchorMin = new Vector2(0.72f, 0f);
            switchText.rectTransform.anchorMax = new Vector2(0.97f, 1f);
            switchText.rectTransform.offsetMin = Vector2.zero;
            switchText.rectTransform.offsetMax = Vector2.zero;
        }

        private void AddLoginEnterButton(RectTransform parent)
        {
            var enterObject = new GameObject("LoginEnterTextButton", typeof(RectTransform), typeof(Image), typeof(Button));
            enterObject.transform.SetParent(parent, false);
            var rect = enterObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.165f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(560f, 92f);
            rect.anchoredPosition = Vector2.zero;

            var hitArea = AddImage(enterObject, new Color(0f, 0f, 0f, 0.01f));
            var button = enterObject.GetComponent<Button>();
            button.targetGraphic = hitArea;
            AddButtonClick(button, EnterGameFromLogin);

            var leftWing = AddStyledText(rect, "--", 42, FontStyle.Bold, new Color(1f, 0.86f, 0.46f, 0.84f), TextAnchor.MiddleRight, UiTextStyle.Button, UiTextSurface.Button);
            leftWing.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftWing.rectTransform.anchorMax = new Vector2(0.23f, 1f);
            leftWing.rectTransform.offsetMin = Vector2.zero;
            leftWing.rectTransform.offsetMax = Vector2.zero;

            var label = AddStyledText(rect, Tr("TXT_UI_LOGIN_ENTER"), 46, FontStyle.Bold, new Color(1f, 0.92f, 0.62f, 1f), TextAnchor.MiddleCenter, UiTextStyle.MainTitle, UiTextSurface.Button);
            label.rectTransform.anchorMin = new Vector2(0.18f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.82f, 1f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;

            var rightWing = AddStyledText(rect, "--", 42, FontStyle.Bold, new Color(1f, 0.86f, 0.46f, 0.84f), TextAnchor.MiddleLeft, UiTextStyle.Button, UiTextSurface.Button);
            rightWing.rectTransform.anchorMin = new Vector2(0.77f, 0f);
            rightWing.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightWing.rectTransform.offsetMin = Vector2.zero;
            rightWing.rectTransform.offsetMax = Vector2.zero;
        }

        private void AddLoginFooterText(RectTransform parent)
        {
            var footer = AddStyledText(parent, Tr("TXT_UI_LOGIN_FOOTER"), 18, FontStyle.Bold, new Color(1f, 0.92f, 0.78f, 0.92f), TextAnchor.LowerCenter, UiTextStyle.Hint, UiTextSurface.Button);
            footer.rectTransform.anchorMin = new Vector2(0.06f, 0.015f);
            footer.rectTransform.anchorMax = new Vector2(0.94f, 0.095f);
            footer.rectTransform.offsetMin = Vector2.zero;
            footer.rectTransform.offsetMax = Vector2.zero;
            footer.horizontalOverflow = HorizontalWrapMode.Wrap;
            footer.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void ShowLoginPlaceholderModal(string titleId)
        {
            ShowSimpleModal(Tr(titleId), Tr("TXT_UI_LOGIN_PLACEHOLDER"));
        }

        private void ShowLoginServerListModal()
        {
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "LoginServerListMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreateUiModalPanel(modalLayer, "LoginServerListPanel");
            panel.anchorMin = new Vector2(0.06f, 0.5f);
            panel.anchorMax = new Vector2(0.94f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(0f, 940f);

            var title = AddStyledText(panel, Tr("TXT_UI_LOGIN_SERVER_LIST"), 46, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, UiTextStyle.MainTitle, UiTextSurface.Dark);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.88f);
            title.rectTransform.anchorMax = new Vector2(0.80f, 0.98f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var close = CreateUiTextButton(panel, Tr("TXT_UI_CLOSE"), 70f, 70f, UiComponentButtonKind.Danger, HideDetailModal);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.92f, 0.94f);
            closeRect.anchorMax = closeRect.anchorMin;
            closeRect.pivot = new Vector2(0.5f, 0.5f);
            closeRect.anchoredPosition = Vector2.zero;

            var tabs = CreateContainer(panel, "LoginServerTabs");
            tabs.anchorMin = new Vector2(0.04f, 0.12f);
            tabs.anchorMax = new Vector2(0.28f, 0.84f);
            tabs.offsetMin = Vector2.zero;
            tabs.offsetMax = Vector2.zero;
            var tabLayout = tabs.gameObject.AddComponent<VerticalLayoutGroup>();
            tabLayout.spacing = 14f;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            foreach (var id in new[] { "TXT_UI_LOGIN_SERVER_RECENT", "TXT_UI_LOGIN_SERVER_RECOMMENDED", "TXT_UI_LOGIN_SERVER_THEME_01", "TXT_UI_LOGIN_SERVER_THEME_02", "TXT_UI_LOGIN_SERVER_THEME_03" })
            {
                CreateUiTextButton(tabs, Tr(id), -1f, 76f, id == "TXT_UI_LOGIN_SERVER_RECENT" ? UiComponentButtonKind.Primary : UiComponentButtonKind.Secondary, delegate { });
            }

            var list = CreatePanel(panel, "LoginServerListBody", new Color(0.86f, 0.91f, 0.92f, 0.96f));
            list.anchorMin = new Vector2(0.31f, 0.12f);
            list.anchorMax = new Vector2(0.96f, 0.84f);
            list.offsetMin = Vector2.zero;
            list.offsetMax = Vector2.zero;
            ApplyBattleCardShape(list, list.GetComponent<Image>().color);
            AddLoginServerCard(list);

            var legend = AddStyledText(panel, Tr("TXT_UI_LOGIN_SERVER_LEGEND"), 24, FontStyle.Bold, new Color(0.30f, 0.44f, 0.52f, 1f), TextAnchor.MiddleCenter, UiTextStyle.Hint, UiTextSurface.Light);
            legend.rectTransform.anchorMin = new Vector2(0.30f, 0.035f);
            legend.rectTransform.anchorMax = new Vector2(0.96f, 0.10f);
            legend.rectTransform.offsetMin = Vector2.zero;
            legend.rectTransform.offsetMax = Vector2.zero;
        }

        private void AddLoginServerCard(RectTransform parent)
        {
            var card = CreateUiTextButton(parent, Tr("TXT_UI_LOGIN_SERVER_CARD"), 470f, 110f, UiComponentButtonKind.Secondary, delegate
            {
                HideDetailModal();
                BuildLoginScreen();
            });
            var rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.08f, 0.78f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            var dot = CreatePanel(rect, "LoginServerHotDot", new Color(1f, 0.34f, 0.16f, 1f));
            dot.anchorMin = new Vector2(0.08f, 0.5f);
            dot.anchorMax = dot.anchorMin;
            dot.pivot = new Vector2(0.5f, 0.5f);
            dot.sizeDelta = new Vector2(24f, 24f);
            dot.anchoredPosition = Vector2.zero;
            var dotImage = dot.GetComponent<Image>();
            dotImage.sprite = CreateCircleSprite(dotImage.color, new Color(0.40f, 0.10f, 0.03f, 1f));
            dotImage.raycastTarget = false;
        }

        private void AddLoginHeroGroup(RectTransform parent)
        {
            var heroRoot = CreateContainer(parent, "LoginHeroGroup");
            heroRoot.anchorMin = new Vector2(0f, 0.27f);
            heroRoot.anchorMax = new Vector2(1f, 0.76f);
            heroRoot.offsetMin = Vector2.zero;
            heroRoot.offsetMax = Vector2.zero;

            var portraits = ResolveLoginPortraitIds();
            AddLoginPortrait(heroRoot, portraits.Count > 0 ? portraits[0] : string.Empty, "Center", new Vector2(0.5f, 0.60f), new Vector2(460f, 460f), 1.0f, 0);
            AddLoginPortrait(heroRoot, portraits.Count > 1 ? portraits[1] : string.Empty, "LeftFront", new Vector2(0.31f, 0.34f), new Vector2(350f, 350f), 0.88f, -8f);
            AddLoginPortrait(heroRoot, portraits.Count > 2 ? portraits[2] : string.Empty, "RightFront", new Vector2(0.69f, 0.34f), new Vector2(350f, 350f), 0.88f, 8f);
            AddLoginPortrait(heroRoot, portraits.Count > 3 ? portraits[3] : string.Empty, "BottomLeft", new Vector2(0.36f, 0.12f), new Vector2(300f, 300f), 0.75f, 4f);
            AddLoginPortrait(heroRoot, portraits.Count > 4 ? portraits[4] : string.Empty, "BottomRight", new Vector2(0.64f, 0.12f), new Vector2(300f, 300f), 0.75f, -4f);
        }

        private List<string> ResolveLoginPortraitIds()
        {
            var result = new List<string>();
            if (runtime == null || runtime.State == null)
            {
                return result;
            }

            foreach (var character in runtime.State.Characters)
            {
                if (character == null || character.TeamSlot <= 0)
                {
                    continue;
                }

                var portraitId = ResolveCharacterPortraitId(character);
                if (!string.IsNullOrWhiteSpace(portraitId))
                {
                    result.Add(portraitId);
                }
            }

            foreach (var character in runtime.State.Characters)
            {
                if (result.Count >= 5)
                {
                    break;
                }

                var portraitId = ResolveCharacterPortraitId(character);
                if (!string.IsNullOrWhiteSpace(portraitId) && !result.Contains(portraitId))
                {
                    result.Add(portraitId);
                }
            }

            return result;
        }

        private void AddLoginPortrait(RectTransform parent, string portraitId, string name, Vector2 anchor, Vector2 size, float alpha, float tilt)
        {
            var host = CreatePanel(parent, "LoginHero" + name, new Color(0.020f, 0.022f, 0.028f, 0.28f));
            host.anchorMin = anchor;
            host.anchorMax = anchor;
            host.pivot = new Vector2(0.5f, 0.5f);
            host.sizeDelta = size;
            host.anchoredPosition = Vector2.zero;
            host.localEulerAngles = new Vector3(0f, 0f, tilt);
            host.GetComponent<Image>().raycastTarget = false;

            var portrait = LoadCardPortrait(portraitId);
            if (portrait == null)
            {
                var placeholder = AddText(host, "?", 72, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
                Stretch(placeholder.rectTransform);
                AddTextOutline(placeholder);
                return;
            }

            var imageObject = new GameObject("LoginPortraitImage", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(host, false);
            var rect = imageObject.GetComponent<RectTransform>();
            Stretch(rect);
            var image = imageObject.GetComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = true;
            image.color = new Color(1f, 1f, 1f, alpha);
            image.raycastTarget = false;

            var shade = CreatePanel(host, "LoginPortraitShade", new Color(0f, 0f, 0f, 0.18f));
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = false;
        }

        private RectTransform AddLoginActionTray(RectTransform parent)
        {
            var tray = CreatePanel(parent, "LoginActionTray", new Color(0.20f, 0.12f, 0.055f, 0.46f));
            tray.anchorMin = new Vector2(0.15f, 0.025f);
            tray.anchorMax = new Vector2(0.85f, 0.225f);
            tray.offsetMin = Vector2.zero;
            tray.offsetMax = Vector2.zero;

            var image = tray.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = new Color(0.20f, 0.12f, 0.055f, 0.46f);
            image.raycastTarget = false;

            AddLoginTrayTrim(tray, "TopTrim", 1f, new Color(0.92f, 0.62f, 0.25f, 0.30f));
            AddLoginTrayTrim(tray, "BottomTrim", 0f, new Color(0.055f, 0.030f, 0.014f, 0.30f));

            return tray;
        }

        private void AddLoginTrayTrim(RectTransform parent, string name, float anchorY, Color color)
        {
            var trim = CreatePanel(parent, "LoginActionTray" + name, color);
            trim.anchorMin = new Vector2(0.035f, anchorY);
            trim.anchorMax = new Vector2(0.965f, anchorY);
            trim.pivot = new Vector2(0.5f, anchorY);
            trim.anchoredPosition = Vector2.zero;
            trim.sizeDelta = new Vector2(0f, 4f);
            trim.GetComponent<Image>().raycastTarget = false;
        }

        private void AddLoginStartButton(RectTransform parent)
        {
            var button = CreateTextButton(parent, Tr("TXT_UI_LOGIN_ENTER"), 500f, 96f, new Color(0.72f, 0.39f, 0.13f, 1f), EnterGameFromLogin);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.37f);
            rect.anchorMax = new Vector2(0.5f, 0.37f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(500f, 96f);
            rect.anchoredPosition = Vector2.zero;
            ApplyLoginFlatButtonSkin(rect, button.GetComponent<Image>(), true);
            RemoveLoginButtonTexts(rect);
            var text = AddText(rect, Tr("TXT_UI_LOGIN_ENTER"), 40, FontStyle.Bold, new Color(1f, 0.91f, 0.58f, 1f), TextAnchor.MiddleCenter);
            if (text != null)
            {
                text.fontSize = 40;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 32;
                text.resizeTextMaxSize = 40;
                text.color = new Color(1f, 0.91f, 0.58f, 1f);
                Stretch(text.rectTransform);
                SetOffset(text.rectTransform, 28f, 8f, -28f, -8f);
                AddTextOutline(text);
            }
        }

        private void AddLoginTowerRecord(RectTransform parent)
        {
            var currentStage = runtime != null && runtime.State != null ? Mathf.Max(1, runtime.State.CurrentStage) : 1;
            var plate = CreatePanel(parent, "LoginTowerRecordPlate", new Color(0.10f, 0.060f, 0.030f, 0.48f));
            plate.anchorMin = new Vector2(0.18f, 0.66f);
            plate.anchorMax = new Vector2(0.82f, 0.88f);
            plate.offsetMin = Vector2.zero;
            plate.offsetMax = Vector2.zero;
            var plateImage = plate.GetComponent<Image>();
            plateImage.sprite = GetBattleCardShapeSprite();
            plateImage.type = Image.Type.Sliced;
            plateImage.raycastTarget = false;

            var record = AddText(plate, Tr("TXT_UI_LOGIN_TOWER_RECORD", currentStage), 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(record.rectTransform);
            record.rectTransform.offsetMin = Vector2.zero;
            record.rectTransform.offsetMax = Vector2.zero;
            record.horizontalOverflow = HorizontalWrapMode.Wrap;
            record.verticalOverflow = VerticalWrapMode.Truncate;
            record.resizeTextForBestFit = true;
            record.resizeTextMinSize = 22;
            record.resizeTextMaxSize = 28;
            AddTextOutline(record);
        }

        private void AddLoginResetButton(RectTransform parent)
        {
            var button = CreateTextButton(parent, Tr("TXT_UI_LOGIN_RESET_ACCOUNT"), 232f, 50f, new Color(0.34f, 0.095f, 0.055f, 0.92f), ResetAccount);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.115f);
            rect.anchorMax = new Vector2(0.5f, 0.115f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(232f, 50f);
            rect.anchoredPosition = Vector2.zero;
            ApplyLoginFlatButtonSkin(rect, button.GetComponent<Image>(), false);
            RemoveLoginButtonTexts(rect);
            var text = AddText(rect, Tr("TXT_UI_LOGIN_RESET_ACCOUNT"), 23, FontStyle.Bold, new Color(0.95f, 0.70f, 0.54f, 1f), TextAnchor.MiddleCenter);
            if (text != null)
            {
                text.fontSize = 23;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 20;
                text.resizeTextMaxSize = 23;
                text.color = new Color(0.95f, 0.70f, 0.54f, 1f);
                Stretch(text.rectTransform);
                SetOffset(text.rectTransform, 18f, 4f, -18f, -4f);
                AddTextOutline(text);
            }
        }
        private void ApplyLoginFlatButtonSkin(RectTransform buttonRect, Image image, bool primary)
        {
            if (buttonRect == null || image == null)
            {
                return;
            }

            RemoveLoginInheritedButtonSkin(buttonRect);

            image.sprite = GetPixelButtonBodySprite();
            image.type = Image.Type.Sliced;
            image.color = primary
                ? new Color(0.74f, 0.43f, 0.15f, 0.96f)
                : new Color(0.34f, 0.095f, 0.055f, 0.86f);

            var top = CreateButtonSkinLayer(
                buttonRect,
                "LoginButtonTopSheen",
                primary ? new Color(1f, 0.70f, 0.28f, 0.24f) : new Color(0.95f, 0.33f, 0.20f, 0.14f));
            top.anchorMin = new Vector2(0f, 0.58f);
            top.anchorMax = Vector2.one;
            top.offsetMin = new Vector2(8f, 0f);
            top.offsetMax = new Vector2(-8f, -8f);

            var bottom = CreateButtonSkinLayer(
                buttonRect,
                "LoginButtonBottomShade",
                primary ? new Color(0.16f, 0.070f, 0.025f, 0.32f) : new Color(0.09f, 0.022f, 0.014f, 0.44f));
            bottom.anchorMin = Vector2.zero;
            bottom.anchorMax = new Vector2(1f, 0.42f);
            bottom.offsetMin = new Vector2(8f, 8f);
            bottom.offsetMax = new Vector2(-8f, 0f);

            var calmCenter = CreateButtonSkinLayer(
                buttonRect,
                "LoginButtonCalmCenter",
                primary ? new Color(0.82f, 0.48f, 0.17f, 0.52f) : new Color(0.28f, 0.075f, 0.040f, 0.34f));
            calmCenter.anchorMin = new Vector2(0f, 0.20f);
            calmCenter.anchorMax = new Vector2(1f, 0.78f);
            calmCenter.offsetMin = new Vector2(18f, 0f);
            calmCenter.offsetMax = new Vector2(-18f, 0f);
            var calmImage = calmCenter.GetComponent<Image>();
            if (calmImage != null)
            {
                calmImage.sprite = null;
                calmImage.type = Image.Type.Simple;
            }

            var shadow = buttonRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = primary
                ? new Color(0.08f, 0.020f, 0.010f, 0.62f)
                : new Color(0.020f, 0.012f, 0.008f, 0.54f);
            shadow.effectDistance = primary ? new Vector2(0f, -3f) : new Vector2(0f, -2f);

            calmCenter.SetAsFirstSibling();
            bottom.SetAsLastSibling();
            top.SetAsLastSibling();
        }

        private void RemoveLoginInheritedButtonSkin(RectTransform buttonRect)
        {
            RemoveLoginButtonSkinChild(buttonRect, "PixelButtonGoldBorder");
            RemoveLoginButtonSkinChild(buttonRect, "PixelButtonInnerRim");
            RemoveLoginButtonSkinChild(buttonRect, "PixelButtonBottomShade");
            RemoveLoginButtonSkinChild(buttonRect, "PixelButtonTopSheen");
            RemoveLoginButtonSkinChild(buttonRect, "LoginButtonCalmCenter");

            var outline = buttonRect.GetComponent<Outline>();
            if (outline != null)
            {
                Destroy(outline);
            }

            var shadow = buttonRect.GetComponent<Shadow>();
            if (shadow != null)
            {
                Destroy(shadow);
            }
        }

        private void RemoveLoginButtonTexts(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var texts = parent.GetComponentsInChildren<Text>(true);
            foreach (var text in texts)
            {
                if (text != null)
                {
                    Destroy(text.gameObject);
                }
            }
        }

        private void RemoveLoginButtonSkinChild(RectTransform parent, string childName)
        {
            var child = parent == null ? null : parent.Find(childName);
            if (child != null)
            {
                Destroy(child.gameObject);
            }
        }
    }
}
