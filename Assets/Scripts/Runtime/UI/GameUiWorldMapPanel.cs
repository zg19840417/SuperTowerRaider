using SuperTower.Runtime.Data;
using SuperTower.Runtime.Chapters;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private Sprite autoTowerWorldMapSprite;
        private Sprite autoTowerWorldMapFogSprite;

        private void BuildWorldMapModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "WorldMapModule", new Color(0.15f, 0.11f, 0.065f, 1f));
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var mapContent = CreatePanel(module, "WorldMapContent", new Color(0f, 0f, 0f, 0f));
            Stretch(mapContent);
            mapContent.GetComponent<Image>().raycastTarget = false;
            var mapFitter = mapContent.gameObject.AddComponent<AspectRatioFitter>();
            mapFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            mapFitter.aspectRatio = GetAutoTowerWorldMapAspectRatio();

            BuildAutoTowerWorldMapFrame(module);
            BuildAutoTowerWorldMapBackground(mapContent);
            BuildAutoTowerWorldMapIdleWash(mapContent);
            if (HasChapterWorldMap())
            {
                BuildChapterWorldMap(mapContent);
                return;
            }

            BuildAutoTowerWorldMapLockedFog(mapContent);
            BuildAutoTowerWorldMapTowerNodes(mapContent);
            BuildWorldMapAdventureDiaryHint(mapContent);
        }

        private bool HasChapterWorldMap()
        {
            return runtime != null
                && runtime.Store != null
                && runtime.Store.ChapterDefinitions != null
                && runtime.Store.ChapterDefinitions.Length > 0;
        }

        private void BuildChapterWorldMap(RectTransform parent)
        {
            var overview = runtime.GetCurrentChapterOverview();
            if (overview == null || overview.Chapter == null)
            {
                return;
            }

            BuildChapterWorldMapHeader(parent, overview);
            BuildChapterWorldMapTaskPanel(parent, overview);
            foreach (var node in overview.Nodes)
            {
                if (node?.Record != null)
                {
                    BuildChapterWorldMapNode(parent, node);
                }
            }
        }

        private void BuildChapterWorldMapHeader(RectTransform parent, ChapterOverview overview)
        {
            var header = CreatePanel(parent, "ChapterWorldMapHeader", new Color(0.045f, 0.034f, 0.021f, 0.88f));
            header.anchorMin = new Vector2(0.03f, 0.86f);
            header.anchorMax = new Vector2(0.97f, 0.97f);
            header.offsetMin = Vector2.zero;
            header.offsetMax = Vector2.zero;
            ApplyBattleCardShape(header, new Color(0.045f, 0.034f, 0.021f, 0.88f));

            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 6, 6);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = true;

            var title = AddCompactText(header, runtime.Language.Get(overview.Chapter.NameTextId), 26, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, -1f, 1f, 1f);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            AddTextOutline(title);

            var food = AddCompactText(header, string.Format(Tr("TXT_UI_CHAPTER_FOOD"), overview.Food, overview.FoodMax), 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleRight);
            SetLayout(food.rectTransform, 180f, -1f, 0f, 1f);
            food.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddTextOutline(food);
        }

        private void BuildChapterWorldMapTaskPanel(RectTransform parent, ChapterOverview overview)
        {
            var panel = CreatePanel(parent, "ChapterWorldMapTaskPanel", new Color(0.045f, 0.034f, 0.021f, 0.90f));
            panel.anchorMin = new Vector2(0.03f, 0.03f);
            panel.anchorMax = new Vector2(0.97f, 0.21f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            ApplyBattleCardShape(panel, new Color(0.045f, 0.034f, 0.021f, 0.90f));

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 8, 8);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            var active = FindChapterTaskView(overview, ChapterService.StatusActive) ?? FindChapterTaskView(overview, ChapterService.StatusAvailable) ?? FindChapterTaskView(overview, ChapterService.StatusCompleted);
            if (active == null || active.Record == null)
            {
                return;
            }

            var status = Tr(ResolveChapterTaskStatusTextId(active.Status));
            var title = AddCompactText(panel, status + "  " + runtime.Language.Get(active.Record.TitleTextId), 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 34f, 1f, 0f);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            AddTextOutline(title);

            var desc = AddCompactText(panel, runtime.Language.Get(active.Record.DescTextId), 19, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            SetLayout(desc.rectTransform, -1f, 62f, 1f, 0f);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(desc);
        }

        private void BuildChapterWorldMapNode(RectTransform parent, ChapterNodeView view)
        {
            var node = view.Record;
            var root = CreatePanel(parent, "ChapterNode_" + node.NodeId, new Color(0f, 0f, 0f, 0.01f));
            root.anchorMin = ResolveChapterMapAnchor(node);
            root.anchorMax = root.anchorMin;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = view.CurrentObjective ? new Vector2(168f, 106f) : new Vector2(142f, 92f);
            root.anchoredPosition = Vector2.zero;

            var nodeColor = ResolveChapterNodeColor(node, view.Unlocked);
            var body = CreatePanel(root, "Body", nodeColor);
            body.anchorMin = new Vector2(0.08f, 0.18f);
            body.anchorMax = new Vector2(0.92f, 0.82f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            ApplyBattleCardShape(body, nodeColor);
            body.GetComponent<Image>().raycastTarget = false;

            var label = AddCompactText(root, view.Unlocked ? runtime.Language.Get(node.NameTextId) : Tr("TXT_UI_CHAPTER_NODE_LOCKED"), 17, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = new Vector2(0.05f, 0.22f);
            label.rectTransform.anchorMax = new Vector2(0.95f, 0.78f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 17;
            AddTextOutline(label);

            if (view.CurrentObjective)
            {
                BuildChapterCurrentObjectiveMarker(root);
            }

            if (!view.Unlocked)
            {
                AddAutoTowerLockedFogLayer(root, "ChapterNodeFog", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 88f), new Color(0.72f, 0.77f, 0.74f, 0.70f));
            }

            AddCardButton(root, delegate
            {
                var result = ResolveChapterNodeAction(node);
                AddLog(FormatChapterActionResult(result), !result.Success);
                if (result.Success)
                {
                    SaveGameSilently();
                }

                RefreshAll();
            });
        }

        private ChapterTaskView FindChapterTaskView(ChapterOverview overview, string status)
        {
            foreach (var task in overview.Tasks)
            {
                if (task != null && task.Status == status)
                {
                    return task;
                }
            }

            return null;
        }

        private ChapterActionResult ResolveChapterNodeAction(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            if (node.NodeType == "Village")
            {
                return runtime.VisitChapterNode(node.NodeId);
            }

            if (node.NodeType == "Wild")
            {
                return runtime.CompleteChapterWildNode(node.RefId);
            }

            if (node.NodeType == "Dungeon")
            {
                return runtime.CompleteChapterDungeon(node.RefId);
            }

            return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
        }

        private string FormatChapterActionResult(ChapterActionResult result)
        {
            if (result == null || string.IsNullOrWhiteSpace(result.ReasonTextId))
            {
                return Tr("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            var text = Tr(result.ReasonTextId);
            if (!string.IsNullOrWhiteSpace(result.TargetNameTextId))
            {
                text = string.Format(text, runtime.Language.Get(result.TargetNameTextId));
            }

            return text;
        }

        private string ResolveChapterTaskStatusTextId(string status)
        {
            if (status == ChapterService.StatusActive)
            {
                return "TXT_UI_CHAPTER_TASK_ACTIVE";
            }

            if (status == ChapterService.StatusAvailable)
            {
                return "TXT_UI_CHAPTER_TASK_AVAILABLE";
            }

            if (status == ChapterService.StatusCompleted)
            {
                return "TXT_UI_CHAPTER_TASK_COMPLETED";
            }

            return "TXT_UI_CHAPTER_TASK_LOCKED";
        }

        private static Vector2 ResolveChapterMapAnchor(ChapterMapNodeRecord node)
        {
            if (node == null)
            {
                return new Vector2(0.5f, 0.5f);
            }

            return new Vector2(Mathf.Clamp01(node.MapX / 100f), Mathf.Clamp01(node.MapY / 100f));
        }

        private static Color ResolveChapterNodeColor(ChapterMapNodeRecord node, bool unlocked)
        {
            if (!unlocked)
            {
                return new Color(0.12f, 0.11f, 0.10f, 0.88f);
            }

            if (node.NodeType == "Village")
            {
                return new Color(0.36f, 0.25f, 0.10f, 0.94f);
            }

            if (node.NodeType == "Dungeon")
            {
                return new Color(0.22f, 0.12f, 0.26f, 0.94f);
            }

            return new Color(0.15f, 0.25f, 0.10f, 0.94f);
        }

        private void BuildChapterCurrentObjectiveMarker(RectTransform node)
        {
            var marker = CreatePanel(node, "CurrentObjectiveMarker", AccentColor);
            marker.anchorMin = new Vector2(0.40f, 0.82f);
            marker.anchorMax = new Vector2(0.60f, 1.02f);
            marker.offsetMin = Vector2.zero;
            marker.offsetMax = Vector2.zero;
            marker.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildAutoTowerWorldMapFrame(RectTransform parent)
        {
            var topTrim = CreatePanel(parent, "WorldMapTopTrim", new Color(0.88f, 0.60f, 0.26f, 0.42f));
            topTrim.anchorMin = new Vector2(0f, 1f);
            topTrim.anchorMax = new Vector2(1f, 1f);
            topTrim.pivot = new Vector2(0.5f, 1f);
            topTrim.anchoredPosition = Vector2.zero;
            topTrim.sizeDelta = new Vector2(0f, 4f);
            topTrim.GetComponent<Image>().raycastTarget = false;

            var innerShade = CreatePanel(parent, "WorldMapInnerStageShadow", new Color(0.035f, 0.022f, 0.014f, 0.28f));
            innerShade.anchorMin = new Vector2(0f, 0.92f);
            innerShade.anchorMax = new Vector2(1f, 1f);
            innerShade.offsetMin = Vector2.zero;
            innerShade.offsetMax = Vector2.zero;
            innerShade.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildAutoTowerWorldMapIdleWash(RectTransform parent)
        {
            var wash = CreatePanel(parent, "WorldMapIdleWash", new Color(0.86f, 0.70f, 0.43f, 0.24f));
            Stretch(wash);
            wash.GetComponent<Image>().raycastTarget = false;

            var calmShade = CreatePanel(parent, "WorldMapIdleCalmShade", new Color(0.08f, 0.055f, 0.030f, 0.16f));
            Stretch(calmShade);
            calmShade.GetComponent<Image>().raycastTarget = false;

            var topShade = CreatePanel(parent, "WorldMapIdleTopShade", new Color(0.06f, 0.04f, 0.025f, 0.18f));
            topShade.anchorMin = new Vector2(0f, 0.72f);
            topShade.anchorMax = new Vector2(1f, 1f);
            topShade.offsetMin = Vector2.zero;
            topShade.offsetMax = Vector2.zero;
            topShade.GetComponent<Image>().raycastTarget = false;

            var bottomShade = CreatePanel(parent, "WorldMapIdleBottomShade", new Color(0.04f, 0.03f, 0.02f, 0.16f));
            bottomShade.anchorMin = new Vector2(0f, 0f);
            bottomShade.anchorMax = new Vector2(1f, 0.24f);
            bottomShade.offsetMin = Vector2.zero;
            bottomShade.offsetMax = Vector2.zero;
            bottomShade.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildWorldMapAdventureDiaryHint(RectTransform parent)
        {
            if (!IsAdventureDiaryUnlocked())
            {
                return;
            }

            var hint = CreatePanel(parent, "WorldMapAdventureDiaryHint", new Color(0.045f, 0.034f, 0.021f, 0.90f));
            hint.anchorMin = new Vector2(0.03f, 0.03f);
            hint.anchorMax = new Vector2(0.97f, 0.16f);
            hint.offsetMin = Vector2.zero;
            hint.offsetMax = Vector2.zero;
            ApplyBattleCardShape(hint, new Color(0.045f, 0.034f, 0.021f, 0.90f));
            var layout = hint.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 8, 8);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var icon = AddIconImage(hint, "tower", 42f);
            SetLayout(icon.rectTransform, 42f, 42f, 0f, 0f);
            var text = AddCompactText(hint, FormatAdventureDiaryCurrentGoal(), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, -1f, 1f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 15;
            text.resizeTextMaxSize = 22;
            AddTextOutline(text);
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

        private void BuildAutoTowerWorldMapLockedFog(RectTransform parent)
        {
            if (runtime == null || runtime.Store == null || runtime.State == null)
            {
                return;
            }

            foreach (var tower in runtime.Store.AutoTowerDefinitions)
            {
                if (tower == null || runtime.AutoTowers.IsUnlocked(runtime.State, tower))
                {
                    continue;
                }

                BuildAutoTowerLockedFog(parent, tower);
            }
        }

        private void BuildAutoTowerLockedFog(RectTransform parent, AutoTowerDefinitionRecord tower)
        {
            var anchor = ResolveAutoTowerMapAnchor(tower);
            AddAutoTowerLockedFogLayer(parent, "LockedFogShadow_" + tower.Id, anchor, ResolveAutoTowerFogOffset(tower) + new Vector2(0f, -8f), ResolveAutoTowerFogSize(tower) * 1.08f, new Color(0.10f, 0.12f, 0.12f, 0.42f));
            AddAutoTowerLockedFogLayer(parent, "LockedFog_" + tower.Id, anchor, ResolveAutoTowerFogOffset(tower), ResolveAutoTowerFogSize(tower), new Color(0.62f, 0.67f, 0.64f, 0.66f));
            AddAutoTowerLockedFogLayer(parent, "LockedFogLight_" + tower.Id, anchor, ResolveAutoTowerFogOffset(tower) + new Vector2(-18f, 15f), ResolveAutoTowerFogSize(tower) * 0.72f, new Color(0.82f, 0.86f, 0.82f, 0.28f));
        }

        private void AddAutoTowerLockedFogLayer(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var fog = CreatePanel(parent, name, new Color(1f, 1f, 1f, 1f));
            fog.anchorMin = anchor;
            fog.anchorMax = anchor;
            fog.pivot = new Vector2(0.5f, 0.5f);
            fog.anchoredPosition = position;
            fog.sizeDelta = size;

            var image = fog.GetComponent<Image>();
            image.sprite = LoadAutoTowerWorldMapFogSprite();
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = color;
            image.raycastTarget = false;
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
        }

        private Sprite LoadAutoTowerWorldMapFogSprite()
        {
            if (autoTowerWorldMapFogSprite != null)
            {
                return autoTowerWorldMapFogSprite;
            }

            const int width = 56;
            const int height = 34;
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

            FillPixelFogOval(texture, 1, 9, 24, 14, new Color(1f, 1f, 1f, 0.68f));
            FillPixelFogOval(texture, 12, 5, 28, 20, new Color(1f, 1f, 1f, 0.82f));
            FillPixelFogOval(texture, 29, 8, 24, 15, new Color(1f, 1f, 1f, 0.72f));
            FillPixelFogOval(texture, 6, 17, 42, 10, new Color(1f, 1f, 1f, 0.54f));
            FillPixelFogOval(texture, 8, 4, 36, 8, new Color(1f, 1f, 1f, 0.42f));
            DitherPixelFog(texture);
            texture.Apply(false, true);

            autoTowerWorldMapFogSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            return autoTowerWorldMapFogSprite;
        }

        private static void FillPixelFogOval(Texture2D texture, int left, int bottom, int width, int height, Color color)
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

        private static void DitherPixelFog(Texture2D texture)
        {
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    var color = texture.GetPixel(x, y);
                    if (color.a <= 0f)
                    {
                        continue;
                    }

                    var pattern = (x * 7 + y * 11) % 9;
                    color.a *= pattern < 2 ? 0.72f : 1f;
                    texture.SetPixel(x, y, color);
                }
            }
        }

        private static Vector2 ResolveAutoTowerFogOffset(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return Vector2.zero;
            }

            if (tower.Id == "tower_fire_dragon")
            {
                return new Vector2(0f, 18f);
            }

            if (tower.Id == "tower_wind_punisher")
            {
                return new Vector2(0f, 6f);
            }

            if (tower.Id == "tower_light_fortress")
            {
                return new Vector2(8f, 0f);
            }

            if (tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(8f, -4f);
            }

            return Vector2.zero;
        }

        private static Vector2 ResolveAutoTowerFogSize(AutoTowerDefinitionRecord tower)
        {
            if (tower == null)
            {
                return new Vector2(270f, 170f);
            }

            if (tower.Id == "tower_fire_dragon" || tower.Id == "tower_wind_punisher")
            {
                return new Vector2(310f, 188f);
            }

            if (tower.Id == "tower_dark" || tower.Id == "tower_dark_necropolis")
            {
                return new Vector2(300f, 176f);
            }

            return new Vector2(270f, 164f);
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
