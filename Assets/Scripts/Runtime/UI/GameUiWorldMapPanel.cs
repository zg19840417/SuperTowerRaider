using System;
using SuperTower.Runtime;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private Sprite autoTowerWorldMapSprite;

        private void BuildWorldMapModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "WorldMapModule", new Color(0.065f, 0.095f, 0.070f, 1f));
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var mapContent = CreatePanel(module, "WorldMapContent", new Color(0f, 0f, 0f, 0f));
            Stretch(mapContent);
            mapContent.GetComponent<Image>().raycastTarget = false;
            var mapFitter = mapContent.gameObject.AddComponent<AspectRatioFitter>();
            mapFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            mapFitter.aspectRatio = GetAutoTowerWorldMapAspectRatio();

            BuildAutoTowerWorldMapBackground(mapContent);
            BuildAutoTowerWorldMapTowerNodes(mapContent);
            BuildAutoTowerWorldMapHud(module);
        }

        private void BuildAutoTowerWorldMapBackground(RectTransform parent)
        {
            var bg = CreatePanel(parent, "WorldMapBackground", new Color(0.12f, 0.26f, 0.14f, 1f));
            Stretch(bg);
            var image = bg.GetComponent<Image>();
            image.raycastTarget = false;

            var sprite = LoadAutoTowerWorldMapSprite();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = Color.white;
                return;
            }

            AddAutoTowerWorldMapFallbackRegions(bg);
        }

        private void AddAutoTowerWorldMapFallbackRegions(RectTransform parent)
        {
            AddAutoTowerWorldMapRegion(parent, "RegionWater", new Vector2(0.00f, 0.00f), new Vector2(0.33f, 0.34f), new Color(0.08f, 0.29f, 0.42f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionForest", new Vector2(0.04f, 0.54f), new Vector2(0.38f, 0.98f), new Color(0.08f, 0.32f, 0.16f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionHills", new Vector2(0.68f, 0.48f), new Vector2(1.00f, 1.00f), new Color(0.34f, 0.31f, 0.22f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionDark", new Vector2(0.68f, 0.00f), new Vector2(1.00f, 0.45f), new Color(0.16f, 0.10f, 0.22f, 1f));
            AddAutoTowerWorldMapRegion(parent, "RegionRoad", new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.52f), new Color(0.45f, 0.34f, 0.17f, 1f));
        }

        private Sprite LoadAutoTowerWorldMapSprite()
        {
            if (autoTowerWorldMapSprite != null)
            {
                return autoTowerWorldMapSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/WorldMap/auto_tower_world_map");
            if (texture == null)
            {
                return null;
            }

            autoTowerWorldMapSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return autoTowerWorldMapSprite;
        }

        private float GetAutoTowerWorldMapAspectRatio()
        {
            var sprite = LoadAutoTowerWorldMapSprite();
            if (sprite != null && sprite.rect.height > 0f)
            {
                return sprite.rect.width / sprite.rect.height;
            }

            return 1672f / 941f;
        }

        private void AddAutoTowerWorldMapRegion(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var region = CreatePanel(parent, name, color);
            region.anchorMin = min;
            region.anchorMax = max;
            region.offsetMin = Vector2.zero;
            region.offsetMax = Vector2.zero;
            region.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildAutoTowerWorldMapTowerNodes(RectTransform parent)
        {
            if (runtime == null || runtime.Store == null || runtime.State == null)
            {
                return;
            }

            foreach (var tower in runtime.Store.AutoTowerDefinitions)
            {
                if (tower == null)
                {
                    continue;
                }

                BuildWorldMapTowerNode(parent, tower);
            }
        }

        private void BuildWorldMapTowerNode(RectTransform parent, AutoTowerDefinitionRecord tower)
        {
            var unlocked = runtime.AutoTowers.IsUnlocked(runtime.State, tower);
            var current = runtime.State.CurrentAutoTowerId == tower.Id;
            var progress = FindAutoTowerProgress(tower.Id);
            var color = unlocked ? ResolveAutoTowerColor(tower) : EmptyCardColor;
            if (current)
            {
                color = Color.Lerp(color, AccentColor, 0.35f);
            }

            var node = CreatePanel(parent, "AutoTowerNode_" + tower.Id, new Color(0f, 0f, 0f, 0.01f));
            node.anchorMin = ResolveAutoTowerMapAnchor(tower);
            node.anchorMax = node.anchorMin;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(current ? 132f : 116f, current ? 124f : 108f);
            node.anchoredPosition = Vector2.zero;
            AddCardButton(node, delegate
            {
                if (unlocked)
                {
                    if (runtime.SwitchAutoTower(tower.Id, out var reason))
                    {
                        AddLog(runtime.Language.Get(tower.NameTextId) + " " + Tr("TXT_UI_AUTO_TOWER_CURRENT"), false);
                        SaveGameSilently();
                    }
                    else
                    {
                        AddLog(reason, true);
                    }

                    RefreshAll();
                    return;
                }

                AddLog(FormatAutoTowerLockReason(tower), true);
            });

            BuildAutoTowerMapMarker(node, color, unlocked, current);

            var label = AddStyledText(node, runtime.Language.Get(tower.NameTextId), 17, FontStyle.Bold, TextColor, TextAnchor.LowerCenter, UiTextStyle.Body, UiTextSurface.Dark);
            label.rectTransform.anchorMin = new Vector2(0.04f, 0.00f);
            label.rectTransform.anchorMax = new Vector2(0.96f, 0.24f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 17;

            if (current || !unlocked)
            {
                var badge = CreatePanel(node, "AutoTowerBadge", current ? AccentColor : new Color(0.08f, 0.06f, 0.04f, 0.92f));
                badge.anchorMin = new Vector2(0.18f, 0.78f);
                badge.anchorMax = new Vector2(0.82f, 0.98f);
                badge.offsetMin = Vector2.zero;
                badge.offsetMax = Vector2.zero;
                var badgeText = AddStyledText(badge, current ? Tr("TXT_UI_AUTO_TOWER_CURRENT") : Tr("TXT_UI_AUTO_TOWER_LOCKED"), 18, FontStyle.Bold, current ? Color.black : MutedTextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Dark);
                Stretch(badgeText.rectTransform);
            }

            var progressBadge = CreatePanel(node, "AutoTowerProgressBadge", new Color(0.04f, 0.03f, 0.02f, 0.88f));
            progressBadge.anchorMin = new Vector2(0.70f, 0.25f);
            progressBadge.anchorMax = new Vector2(0.98f, 0.46f);
            progressBadge.offsetMin = Vector2.zero;
            progressBadge.offsetMax = Vector2.zero;
            var progressText = AddStyledText(progressBadge, Mathf.Max(0, progress.HighestClearedStage).ToString(), 18, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            progressText.rectTransform.anchorMin = Vector2.zero;
            progressText.rectTransform.anchorMax = Vector2.one;
            progressText.rectTransform.offsetMin = Vector2.zero;
            progressText.rectTransform.offsetMax = Vector2.zero;
        }

        private static Vector2 ResolveAutoTowerMapAnchor(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            if (tower.Id == "tower_origin")
            {
                return new Vector2(0.50f, 0.49f);
            }

            if (tower.Id == "tower_water")
            {
                return new Vector2(0.16f, 0.37f);
            }

            if (tower.Id == "tower_fire")
            {
                return new Vector2(0.39f, 0.76f);
            }

            if (tower.Id == "tower_wind")
            {
                return new Vector2(0.18f, 0.76f);
            }

            if (tower.Id == "tower_light")
            {
                return new Vector2(0.64f, 0.75f);
            }

            if (tower.Id == "tower_dark")
            {
                return new Vector2(0.67f, 0.24f);
            }

            if (tower.Id == "tower_water_giant")
            {
                return new Vector2(0.33f, 0.21f);
            }

            if (tower.Id == "tower_fire_dragon")
            {
                return new Vector2(0.41f, 0.79f);
            }

            if (tower.Id == "tower_wind_punisher")
            {
                return new Vector2(0.87f, 0.73f);
            }

            if (tower.Id == "tower_light_fortress")
            {
                return new Vector2(0.66f, 0.40f);
            }

            if (tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(0.85f, 0.31f);
            }

            return new Vector2(Mathf.Clamp01(tower.MapNodeX / 100f), Mathf.Clamp01(tower.MapNodeY / 100f));
        }

        private void BuildAutoTowerMapMarker(RectTransform node, Color baseColor, bool unlocked, bool current)
        {
            var markerColor = unlocked ? baseColor : DesaturateForLocked(baseColor);
            var baseAlpha = current ? 0.62f : unlocked ? 0.26f : 0.38f;
            AddLandmarkBlock(node, "TowerTouchHalo", new Vector2(0.12f, 0.30f), new Vector2(0.88f, 0.56f), new Color(0.02f, 0.018f, 0.012f, baseAlpha));
            AddLandmarkBlock(node, "TowerMarkerBase", new Vector2(0.24f, 0.32f), new Vector2(0.76f, 0.46f), Color.Lerp(markerColor, Color.black, 0.35f));

            if (current)
            {
                AddLandmarkBlock(node, "CurrentFlagPole", new Vector2(0.53f, 0.68f), new Vector2(0.56f, 0.96f), new Color(0.08f, 0.055f, 0.025f, 1f));
                AddLandmarkBlock(node, "CurrentFlag", new Vector2(0.56f, 0.82f), new Vector2(0.78f, 0.94f), AccentColor);
            }
        }

        private RectTransform AddLandmarkBlock(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var block = CreatePanel(parent, name, color);
            block.anchorMin = min;
            block.anchorMax = max;
            block.offsetMin = Vector2.zero;
            block.offsetMax = Vector2.zero;
            var image = block.GetComponent<Image>();
            if (image != null)
            {
                image.raycastTarget = false;
            }

            return block;
        }

        private static Color DesaturateForLocked(Color color)
        {
            var gray = (color.r + color.g + color.b) / 3f;
            return new Color(
                Mathf.Lerp(gray, color.r, 0.18f),
                Mathf.Lerp(gray, color.g, 0.18f),
                Mathf.Lerp(gray, color.b, 0.18f),
                0.92f);
        }

        private void BuildAutoTowerWorldMapHud(RectTransform parent)
        {
            var tower = runtime.AutoTowers.GetCurrentTower(runtime.State);
            var progress = FindAutoTowerProgress(tower.Id);
            var hud = CreatePanel(parent, "WorldMapHud", new Color(0.035f, 0.025f, 0.018f, 0.82f));
            hud.anchorMin = new Vector2(0.035f, 0.88f);
            hud.anchorMax = new Vector2(0.965f, 0.985f);
            hud.offsetMin = Vector2.zero;
            hud.offsetMax = Vector2.zero;
            hud.GetComponent<Image>().raycastTarget = false;

            var layout = hud.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 6, 6);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            AddIconImage(hud, ResolveAutoTowerIconKey(tower), 42f);
            var text = AddStyledText(
                hud,
                runtime.Language.Get(tower.NameTextId) + "  " + string.Format(Tr("TXT_UI_AUTO_TOWER_PROGRESS"), Math.Max(progress.HighestClearedStage, runtime.State.CurrentStage), tower.MaxStage),
                24,
                FontStyle.Bold,
                TextColor,
                TextAnchor.MiddleLeft,
                UiTextStyle.Body,
                UiTextSurface.Dark);
            SetLayout(text.rectTransform, -1f, 50f, 1f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private AutoTowerProgressState FindAutoTowerProgress(string towerId)
        {
            if (runtime == null || runtime.State == null || runtime.State.AutoTowerProgress == null)
            {
                return new AutoTowerProgressState { TowerId = towerId };
            }

            foreach (var progress in runtime.State.AutoTowerProgress)
            {
                if (progress != null && progress.TowerId == towerId)
                {
                    return progress;
                }
            }

            return new AutoTowerProgressState { TowerId = towerId };
        }

        private string FormatAutoTowerLockReason(AutoTowerDefinitionRecord tower)
        {
            if (tower == null || tower.UnlockType != "TowerStage")
            {
                return Tr("TXT_UI_AUTO_TOWER_LOCKED");
            }

            var sourceName = tower.UnlockTowerId;
            if (runtime.Store.AutoTowerDefinitionById.TryGetValue(tower.UnlockTowerId, out var source))
            {
                sourceName = runtime.Language.Get(source.NameTextId);
            }

            return string.Format(Tr("TXT_UI_AUTO_TOWER_LOCK_REASON"), sourceName, tower.UnlockStage);
        }

        private static Color ResolveAutoTowerColor(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return CardColor;
            }

            switch (tower.Element)
            {
                case RuntimeGameRules.ElementWater:
                    return new Color(0.18f, 0.45f, 0.72f, 1f);
                case RuntimeGameRules.ElementFire:
                    return new Color(0.72f, 0.26f, 0.13f, 1f);
                case RuntimeGameRules.ElementWind:
                    return new Color(0.22f, 0.56f, 0.22f, 1f);
                case RuntimeGameRules.ElementLight:
                    return new Color(0.82f, 0.72f, 0.36f, 1f);
                case RuntimeGameRules.ElementDark:
                    return new Color(0.34f, 0.22f, 0.52f, 1f);
                default:
                    return CardColor;
            }
        }

        private static string ResolveAutoTowerIconKey(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return "tower";
            }

            if (tower.TowerType == "Trial")
            {
                if (tower.Id.Contains("dragon"))
                {
                    return "role_fire_attack";
                }

                if (tower.Id.Contains("giant"))
                {
                    return "role_water_defense";
                }

                if (tower.Id.Contains("necropolis"))
                {
                    return "role_dark_support";
                }

                return "tower_gate";
            }

            return string.IsNullOrWhiteSpace(tower.IconId) ? "tower" : tower.IconId;
        }
    }
}
