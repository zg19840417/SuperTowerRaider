using SuperTower.Runtime.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private Sprite autoTowerWorldMapSprite;
        private Sprite autoTowerWorldMapCloudSprite;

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
            mapFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            mapFitter.aspectRatio = GetAutoTowerWorldMapAspectRatio();

            BuildAutoTowerWorldMapBackground(mapContent);
            BuildAutoTowerWorldMapTowerNodes(mapContent);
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

            return 940f / 728f;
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

            var node = CreatePanel(parent, "AutoTowerNode_" + tower.Id, new Color(0f, 0f, 0f, 0.01f));
            node.anchorMin = ResolveAutoTowerMapAnchor(tower);
            node.anchorMax = node.anchorMin;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(current ? 170f : 140f, current ? 150f : 122f);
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

            if (current)
            {
                BuildAutoTowerCurrentMarker(node);
            }

            if (!unlocked)
            {
                BuildAutoTowerLockedCloud(node);
            }
        }

        private void BuildAutoTowerLockedCloud(RectTransform node)
        {
            AddAutoTowerLockedCloudLayer(node, "LockedCloudShadow", new Vector2(0f, -5f), new Vector2(174f, 116f), new Color(0.30f, 0.31f, 0.29f, 0.45f));
            AddAutoTowerLockedCloudLayer(node, "LockedCloudMain", new Vector2(0f, 0f), new Vector2(186f, 124f), Color.white);
            AddAutoTowerLockedCloudLayer(node, "LockedCloudHighlight", new Vector2(-14f, 11f), new Vector2(138f, 82f), new Color(1f, 1f, 1f, 0.62f));
        }

        private void AddAutoTowerLockedCloudLayer(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var cloud = CreatePanel(parent, name, new Color(1f, 1f, 1f, 1f));
            cloud.anchorMin = new Vector2(0.5f, 0.5f);
            cloud.anchorMax = new Vector2(0.5f, 0.5f);
            cloud.pivot = new Vector2(0.5f, 0.5f);
            cloud.anchoredPosition = position;
            cloud.sizeDelta = size;

            var image = cloud.GetComponent<Image>();
            image.sprite = LoadAutoTowerWorldMapCloudSprite();
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = color;
            image.raycastTarget = false;
        }

        private Sprite LoadAutoTowerWorldMapCloudSprite()
        {
            if (autoTowerWorldMapCloudSprite != null)
            {
                return autoTowerWorldMapCloudSprite;
            }

            const int width = 32;
            const int height = 20;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                }
            }

            FillPixelCloudOval(texture, 2, 8, 11, 7, new Color(0.91f, 0.94f, 0.91f, 0.94f));
            FillPixelCloudOval(texture, 8, 5, 13, 9, new Color(0.96f, 0.98f, 0.95f, 0.98f));
            FillPixelCloudOval(texture, 17, 7, 12, 8, new Color(0.91f, 0.94f, 0.91f, 0.94f));
            FillPixelCloudOval(texture, 5, 11, 24, 6, new Color(0.86f, 0.89f, 0.86f, 0.92f));
            texture.Apply(false, true);

            autoTowerWorldMapCloudSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            return autoTowerWorldMapCloudSprite;
        }

        private static void FillPixelCloudOval(Texture2D texture, int left, int bottom, int width, int height, Color color)
        {
            var radiusX = width * 0.5f;
            var radiusY = height * 0.5f;
            var centerX = left + radiusX;
            var centerY = bottom + radiusY;

            for (var y = bottom; y < bottom + height; y++)
            {
                for (var x = left; x < left + width; x++)
                {
                    var dx = (x + 0.5f - centerX) / radiusX;
                    var dy = (y + 0.5f - centerY) / radiusY;
                    if (dx * dx + dy * dy <= 1f)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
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
                return new Vector2(0.12f, 0.46f);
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
                return new Vector2(0.66f, 0.25f);
            }

            if (tower.Id == "tower_water_giant")
            {
                return new Vector2(0.28f, 0.22f);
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
                return new Vector2(0.72f, 0.43f);
            }

            if (tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(0.88f, 0.28f);
            }

            return new Vector2(Mathf.Clamp01(tower.MapNodeX / 100f), Mathf.Clamp01(tower.MapNodeY / 100f));
        }

        private void BuildAutoTowerCurrentMarker(RectTransform node)
        {
            AddLandmarkBlock(node, "CurrentFlagPole", new Vector2(0.50f, 0.58f), new Vector2(0.53f, 0.96f), new Color(0.08f, 0.055f, 0.025f, 1f));
            AddLandmarkBlock(node, "CurrentFlag", new Vector2(0.53f, 0.78f), new Vector2(0.80f, 0.94f), AccentColor);
            AddLandmarkBlock(node, "CurrentFlagTip", new Vector2(0.76f, 0.78f), new Vector2(0.86f, 0.86f), Color.Lerp(AccentColor, Color.black, 0.16f));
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
    }
}
