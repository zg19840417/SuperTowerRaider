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
        private void BuildWorldMapModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "WorldMapModule", new Color(0.065f, 0.095f, 0.070f, 1f));
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            BuildAutoTowerWorldMapBackground(module);
            BuildAutoTowerWorldMapTowerNodes(module);
            BuildAutoTowerWorldMapHud(module);
        }

        private void BuildAutoTowerWorldMapBackground(RectTransform parent)
        {
            var bg = CreatePanel(parent, "WorldMapBackground", new Color(0.12f, 0.26f, 0.14f, 1f));
            Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = false;

            AddAutoTowerWorldMapRegion(bg, "RegionWater", new Vector2(0.00f, 0.00f), new Vector2(0.33f, 0.34f), new Color(0.08f, 0.29f, 0.42f, 1f));
            AddAutoTowerWorldMapRegion(bg, "RegionForest", new Vector2(0.04f, 0.54f), new Vector2(0.38f, 0.98f), new Color(0.08f, 0.32f, 0.16f, 1f));
            AddAutoTowerWorldMapRegion(bg, "RegionHills", new Vector2(0.68f, 0.48f), new Vector2(1.00f, 1.00f), new Color(0.34f, 0.31f, 0.22f, 1f));
            AddAutoTowerWorldMapRegion(bg, "RegionDark", new Vector2(0.68f, 0.00f), new Vector2(1.00f, 0.45f), new Color(0.16f, 0.10f, 0.22f, 1f));
            AddAutoTowerWorldMapRegion(bg, "RegionRoad", new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.52f), new Color(0.45f, 0.34f, 0.17f, 1f));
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
            node.anchorMin = new Vector2(Mathf.Clamp01(tower.MapNodeX / 100f), Mathf.Clamp01(tower.MapNodeY / 100f));
            node.anchorMax = node.anchorMin;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(current ? 172f : 150f, current ? 164f : 144f);
            node.anchoredPosition = ResolveAutoTowerNodeOffset(tower);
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

            BuildAutoTowerLandmark(node, tower, color, unlocked, current);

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

        private static Vector2 ResolveAutoTowerNodeOffset(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return Vector2.zero;
            }

            if (tower.MapNodeY <= 24)
            {
                return new Vector2(0f, 18f);
            }

            if (tower.MapNodeY <= 35)
            {
                return new Vector2(0f, 8f);
            }

            if (tower.MapNodeY >= 76)
            {
                return new Vector2(0f, -22f);
            }

            return Vector2.zero;
        }

        private void BuildAutoTowerLandmark(RectTransform node, AutoTowerDefinitionRecord tower, Color baseColor, bool unlocked, bool current)
        {
            var landmarkColor = unlocked ? baseColor : DesaturateForLocked(baseColor);
            var dark = Color.Lerp(landmarkColor, Color.black, unlocked ? 0.42f : 0.58f);
            var light = Color.Lerp(landmarkColor, Color.white, unlocked ? 0.30f : 0.12f);

            AddLandmarkBlock(node, "LandmarkShadow", new Vector2(0.16f, 0.18f), new Vector2(0.84f, 0.27f), new Color(0.02f, 0.015f, 0.01f, current ? 0.72f : 0.56f));
            AddLandmarkBlock(node, "LandmarkBase", new Vector2(0.20f, 0.24f), new Vector2(0.80f, 0.34f), dark);

            if (tower.TowerType == "Trial")
            {
                BuildTrialTowerLandmark(node, tower, landmarkColor, dark, light);
            }
            else if (tower.TowerType == "Element")
            {
                BuildElementTowerLandmark(node, tower, landmarkColor, dark, light);
            }
            else
            {
                BuildOriginTowerLandmark(node, landmarkColor, dark, light);
            }

            if (current)
            {
                AddLandmarkBlock(node, "CurrentFlagPole", new Vector2(0.53f, 0.68f), new Vector2(0.56f, 0.96f), new Color(0.08f, 0.055f, 0.025f, 1f));
                AddLandmarkBlock(node, "CurrentFlag", new Vector2(0.56f, 0.82f), new Vector2(0.78f, 0.94f), AccentColor);
            }
        }

        private void BuildOriginTowerLandmark(RectTransform node, Color baseColor, Color dark, Color light)
        {
            AddLandmarkBlock(node, "OriginKeep", new Vector2(0.34f, 0.30f), new Vector2(0.66f, 0.78f), baseColor);
            AddLandmarkBlock(node, "OriginLeftTower", new Vector2(0.21f, 0.32f), new Vector2(0.40f, 0.66f), Color.Lerp(baseColor, dark, 0.20f));
            AddLandmarkBlock(node, "OriginRightTower", new Vector2(0.60f, 0.32f), new Vector2(0.79f, 0.66f), Color.Lerp(baseColor, dark, 0.20f));
            AddLandmarkBlock(node, "OriginRoof", new Vector2(0.29f, 0.74f), new Vector2(0.71f, 0.86f), light);
            AddLandmarkBlock(node, "OriginDoor", new Vector2(0.45f, 0.30f), new Vector2(0.55f, 0.48f), new Color(0.08f, 0.045f, 0.025f, 1f));
        }

        private void BuildElementTowerLandmark(RectTransform node, AutoTowerDefinitionRecord tower, Color baseColor, Color dark, Color light)
        {
            AddLandmarkBlock(node, "ElementBody", new Vector2(0.39f, 0.28f), new Vector2(0.61f, 0.78f), baseColor);
            AddLandmarkBlock(node, "ElementLeftWing", new Vector2(0.27f, 0.36f), new Vector2(0.41f, 0.62f), dark);
            AddLandmarkBlock(node, "ElementRightWing", new Vector2(0.59f, 0.36f), new Vector2(0.73f, 0.62f), dark);
            AddLandmarkBlock(node, "ElementCrown", new Vector2(0.33f, 0.76f), new Vector2(0.67f, 0.88f), light);

            if (tower.Element == RuntimeGameRules.ElementWind)
            {
                AddLandmarkBlock(node, "WindVaneH", new Vector2(0.26f, 0.63f), new Vector2(0.74f, 0.69f), light);
                AddLandmarkBlock(node, "WindVaneV", new Vector2(0.47f, 0.52f), new Vector2(0.53f, 0.80f), light);
            }
            else if (tower.Element == RuntimeGameRules.ElementLight)
            {
                AddLandmarkBlock(node, "LightBell", new Vector2(0.43f, 0.60f), new Vector2(0.57f, 0.74f), new Color(1f, 0.88f, 0.42f, 1f));
            }
            else if (tower.Element == RuntimeGameRules.ElementDark)
            {
                AddLandmarkBlock(node, "DarkGate", new Vector2(0.43f, 0.28f), new Vector2(0.57f, 0.54f), new Color(0.035f, 0.025f, 0.055f, 1f));
            }
            else
            {
                AddLandmarkBlock(node, "ElementCore", new Vector2(0.44f, 0.55f), new Vector2(0.56f, 0.68f), light);
            }
        }

        private void BuildTrialTowerLandmark(RectTransform node, AutoTowerDefinitionRecord tower, Color baseColor, Color dark, Color light)
        {
            if (tower.Id.Contains("giant"))
            {
                AddLandmarkBlock(node, "GiantLegs", new Vector2(0.34f, 0.28f), new Vector2(0.66f, 0.48f), dark);
                AddLandmarkBlock(node, "GiantTorso", new Vector2(0.28f, 0.44f), new Vector2(0.72f, 0.72f), baseColor);
                AddLandmarkBlock(node, "GiantHead", new Vector2(0.39f, 0.68f), new Vector2(0.61f, 0.86f), light);
                AddLandmarkBlock(node, "GiantArmLeft", new Vector2(0.18f, 0.46f), new Vector2(0.32f, 0.68f), dark);
                AddLandmarkBlock(node, "GiantArmRight", new Vector2(0.68f, 0.46f), new Vector2(0.82f, 0.68f), dark);
                return;
            }

            if (tower.Id.Contains("dragon"))
            {
                AddLandmarkBlock(node, "DragonTower", new Vector2(0.38f, 0.28f), new Vector2(0.62f, 0.67f), baseColor);
                AddLandmarkBlock(node, "DragonBody", new Vector2(0.30f, 0.62f), new Vector2(0.70f, 0.78f), light);
                AddLandmarkBlock(node, "DragonWingLeft", new Vector2(0.14f, 0.58f), new Vector2(0.35f, 0.82f), dark);
                AddLandmarkBlock(node, "DragonWingRight", new Vector2(0.65f, 0.58f), new Vector2(0.86f, 0.82f), dark);
                AddLandmarkBlock(node, "DragonHead", new Vector2(0.66f, 0.70f), new Vector2(0.82f, 0.84f), light);
                return;
            }

            if (tower.Id.Contains("punisher"))
            {
                AddLandmarkBlock(node, "PunisherSpire", new Vector2(0.45f, 0.28f), new Vector2(0.55f, 0.90f), light);
                AddLandmarkBlock(node, "PunisherBladeLeft", new Vector2(0.25f, 0.48f), new Vector2(0.47f, 0.60f), dark);
                AddLandmarkBlock(node, "PunisherBladeRight", new Vector2(0.53f, 0.58f), new Vector2(0.76f, 0.70f), dark);
                AddLandmarkBlock(node, "PunisherCore", new Vector2(0.36f, 0.30f), new Vector2(0.64f, 0.48f), baseColor);
                return;
            }

            if (tower.Id.Contains("fortress"))
            {
                AddLandmarkBlock(node, "FortressWall", new Vector2(0.20f, 0.30f), new Vector2(0.80f, 0.56f), baseColor);
                AddLandmarkBlock(node, "FortressLeftTurret", new Vector2(0.22f, 0.48f), new Vector2(0.38f, 0.76f), dark);
                AddLandmarkBlock(node, "FortressCore", new Vector2(0.42f, 0.44f), new Vector2(0.58f, 0.84f), light);
                AddLandmarkBlock(node, "FortressRightTurret", new Vector2(0.62f, 0.48f), new Vector2(0.78f, 0.76f), dark);
                return;
            }

            AddLandmarkBlock(node, "NecropolisAltar", new Vector2(0.28f, 0.30f), new Vector2(0.72f, 0.54f), baseColor);
            AddLandmarkBlock(node, "NecropolisObeliskLeft", new Vector2(0.20f, 0.38f), new Vector2(0.34f, 0.82f), dark);
            AddLandmarkBlock(node, "NecropolisObeliskRight", new Vector2(0.66f, 0.38f), new Vector2(0.80f, 0.82f), dark);
            AddLandmarkBlock(node, "NecropolisCandle", new Vector2(0.45f, 0.54f), new Vector2(0.55f, 0.76f), light);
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
