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
            if (loginLayer != null)
            {
                ClearChildren(loginLayer);
                loginLayer.gameObject.SetActive(false);
                ConfigureOverlayLayer(loginLayer, false, false);
            }

            RefreshAll();
            EnsureTowerAutomationRunning();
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

            AddLoginTitle(safe);
            if (!hasBackgroundArt)
            {
                AddLoginHeroGroup(safe);
            }

            var actionTray = AddLoginActionTray(safe);
            AddLoginTowerRecord(actionTray);
            AddLoginStartButton(actionTray);
            AddLoginResetButton(actionTray);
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
            var crest = AddText(parent, "超能爬塔团", 76, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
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
            var button = CreateTextButton(parent, "开始游戏", 500f, 96f, new Color(0.72f, 0.39f, 0.13f, 1f), EnterGameFromLogin);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.37f);
            rect.anchorMax = new Vector2(0.5f, 0.37f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(500f, 96f);
            rect.anchoredPosition = Vector2.zero;
            ApplyLoginFlatButtonSkin(rect, button.GetComponent<Image>(), true);
            RemoveLoginButtonTexts(rect);
            var text = AddText(rect, "开始游戏", 40, FontStyle.Bold, new Color(1f, 0.91f, 0.58f, 1f), TextAnchor.MiddleCenter);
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

            var record = AddText(plate, "主塔记录：第" + currentStage + "层", 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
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
            var button = CreateTextButton(parent, "重置账号", 232f, 50f, new Color(0.34f, 0.095f, 0.055f, 0.92f), ResetAccount);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.115f);
            rect.anchorMax = new Vector2(0.5f, 0.115f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(232f, 50f);
            rect.anchoredPosition = Vector2.zero;
            ApplyLoginFlatButtonSkin(rect, button.GetComponent<Image>(), false);
            RemoveLoginButtonTexts(rect);
            var text = AddText(rect, "重置账号", 23, FontStyle.Bold, new Color(0.95f, 0.70f, 0.54f, 1f), TextAnchor.MiddleCenter);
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
