using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private enum WorldMapTileKind
        {
            Grass,
            Road,
            Forest,
            Water,
            Mountain,
            Tower,
            City,
            Portal
        }

        private struct WorldMapEntrance
        {
            public string Id;
            public int X;
            public int Y;
            public string Label;
            public string IconKey;
            public Color Color;
            public Action Action;
        }

        private const int WorldMapWidth = 13;
        private const int WorldMapHeight = 9;
        private const float WorldMapMoveStepSeconds = 0.12f;

        private static readonly Vector2Int WorldMapTowerTile = new Vector2Int(6, 4);
        private static readonly Vector2Int WorldMapCityTile = new Vector2Int(2, 6);

        private void BuildWorldMapModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "WorldMapModule", PanelColor);
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var map = CreatePanel(module, "TileWorldMap", new Color(0.10f, 0.16f, 0.10f, 1f));
            Stretch(map);
            BuildWorldMapGrid(map);
            BuildWorldMapEntrances(map);
            BuildWorldMapParty(map);
            BuildWorldMapHud(map, stage);
            AddMainSectionFrame(module);
        }

        private void BuildWorldMapGrid(RectTransform parent)
        {
            var gridRoot = CreateContainer(parent, "WorldMapGrid");
            gridRoot.anchorMin = new Vector2(0.035f, 0.06f);
            gridRoot.anchorMax = new Vector2(0.965f, 0.92f);
            gridRoot.offsetMin = Vector2.zero;
            gridRoot.offsetMax = Vector2.zero;

            var layout = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = WorldMapWidth;
            layout.spacing = new Vector2(2f, 2f);
            layout.cellSize = new Vector2(52f, 52f);
            layout.childAlignment = TextAnchor.MiddleCenter;

            for (var y = WorldMapHeight - 1; y >= 0; y--)
            {
                for (var x = 0; x < WorldMapWidth; x++)
                {
                    BuildWorldMapTile(gridRoot, x, y);
                }
            }
        }

        private void BuildWorldMapTile(RectTransform parent, int x, int y)
        {
            var kind = ResolveWorldMapTileKind(x, y);
            var tile = CreatePanel(parent, "WorldTile_" + x + "_" + y, ResolveWorldMapTileColor(kind, x, y));
            var image = tile.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            AddCardButton(tile, delegate { TryMoveWorldMapPartyTo(new Vector2Int(x, y), null); });

            if (kind == WorldMapTileKind.Forest || kind == WorldMapTileKind.Mountain || kind == WorldMapTileKind.Water)
            {
                var mark = AddCompactText(tile, ResolveWorldMapTileMark(kind), 20, FontStyle.Bold, new Color(0f, 0f, 0f, 0.34f), TextAnchor.MiddleCenter);
                mark.raycastTarget = false;
                Stretch(mark.rectTransform);
            }
        }

        private void BuildWorldMapEntrances(RectTransform parent)
        {
            foreach (var entrance in CreateWorldMapEntrances())
            {
                var node = CreatePanel(parent, "WorldEntrance_" + entrance.Id, entrance.Color);
                PlaceWorldMapOverlay(node, entrance.X, entrance.Y, new Vector2(74f, 74f));
                node.GetComponent<Image>().sprite = GetBattleCardShapeSprite();
                node.GetComponent<Image>().type = Image.Type.Sliced;
                AddCardButton(node, delegate
                {
                    TryMoveWorldMapPartyTo(new Vector2Int(entrance.X, entrance.Y), entrance.Action);
                });

                AddIconImage(node, entrance.IconKey, 42f);
                var label = AddCompactText(node, entrance.Label, 15, FontStyle.Bold, TextColor, TextAnchor.LowerCenter);
                label.raycastTarget = false;
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.36f);
                label.rectTransform.offsetMin = new Vector2(4f, 1f);
                label.rectTransform.offsetMax = new Vector2(-4f, 0f);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 15;
                AddTextOutline(label);
            }
        }

        private List<WorldMapEntrance> CreateWorldMapEntrances()
        {
            return new List<WorldMapEntrance>
            {
                new WorldMapEntrance
                {
                    Id = "city",
                    X = WorldMapCityTile.x,
                    Y = WorldMapCityTile.y,
                    Label = Tr("TXT_UI_ADVENTURE"),
                    IconKey = "home",
                    Color = new Color(0.38f, 0.25f, 0.12f, 1f),
                    Action = null
                },
                new WorldMapEntrance
                {
                    Id = "tower",
                    X = WorldMapTowerTile.x,
                    Y = WorldMapTowerTile.y,
                    Label = Tr("TXT_UI_MAIN_STORY_CHAPTERS"),
                    IconKey = "tower",
                    Color = AccentColor,
                    Action = StartWorldMapTowerBattle
                },
                new WorldMapEntrance
                {
                    Id = "past",
                    X = 10,
                    Y = 2,
                    Label = Tr("TXT_UI_TERRITORY_TOWER_LIST"),
                    IconKey = "tower_gate",
                    Color = new Color(0.39f, 0.22f, 0.14f, 1f),
                    Action = delegate
                    {
                        activePanel = MainPanel.Dungeon;
                        selectedAdventureView = AdventureView.Territory;
                        RefreshAll();
                    }
                }
            };
        }

        private void BuildWorldMapParty(RectTransform parent)
        {
            EnsureWorldMapPartyTiles();
            worldMapPartyPieceRects.Clear();
            var team = GetTowerTeamMembers();
            var count = Mathf.Clamp(team.Count, 1, 5);
            for (var i = count - 1; i >= 0; i--)
            {
                var piece = CreatePanel(parent, "WorldPartyPiece_" + i, i == 0 ? AccentColor : ResolveWorldMapPartyColor(i));
                PlaceWorldMapOverlay(piece, worldMapPartyTiles[i].x, worldMapPartyTiles[i].y, i == 0 ? new Vector2(42f, 42f) : new Vector2(34f, 34f));
                var image = piece.GetComponent<Image>();
                image.sprite = CreateCircleSprite(image.color, new Color(0.05f, 0.035f, 0.02f, 1f));
                image.raycastTarget = false;
                if (i == 0)
                {
                    AddIconImage(piece, "role_wind_attack", 24f);
                }

                worldMapPartyPieceRects.Add(piece);
            }
        }

        private void BuildWorldMapHud(RectTransform parent, TowerStageRecord stage)
        {
            var hud = CreatePanel(parent, "WorldMapHud", new Color(0.035f, 0.025f, 0.018f, 0.76f));
            hud.anchorMin = new Vector2(0.035f, 0.92f);
            hud.anchorMax = new Vector2(0.965f, 0.99f);
            hud.offsetMin = Vector2.zero;
            hud.offsetMax = Vector2.zero;
            hud.GetComponent<Image>().raycastTarget = false;

            var layout = hud.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 4, 4);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            AddIconImage(hud, "nav_explore", 34f);
            var text = AddCompactText(hud, Tr("TXT_UI_CURRENT_STAGE_VALUE", runtime.State.CurrentStage), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(text.rectTransform, -1f, 42f, 1f, 0f);
            AddTextOutline(text);

            var action = runtime.CanChallengeBoss() ? Tr("TXT_UI_TERRITORY_CHALLENGE") : Tr("TXT_UI_START_BATTLE");
            var button = CreateCompactTextButton(hud, action, 132f, 42f, AccentColor, StartWorldMapTowerBattle);
            button.GetComponent<RectTransform>().name = "WorldMapTowerBattleButton";
        }

        private void TryMoveWorldMapPartyTo(Vector2Int target, Action onArrive)
        {
            if (!IsWorldMapWalkable(target.x, target.y) || battlePlaying || activeBattle != null || worldMapTowerCoroutine != null)
            {
                return;
            }

            StartWorldMapPartyMoveTo(target, onArrive);
        }

        private void StartWorldMapPartyMoveTo(Vector2Int target, Action onArrive)
        {
            EnsureWorldMapPartyTiles();
            var path = FindWorldMapPath(worldMapPartyTiles[0], target);
            if (path.Count == 0)
            {
                return;
            }

            if (worldMapMoveCoroutine != null)
            {
                StopCoroutine(worldMapMoveCoroutine);
            }

            worldMapMoveCoroutine = StartCoroutine(AnimateWorldMapPartyPath(path, onArrive));
        }

        private IEnumerator AnimateWorldMapPartyPath(List<Vector2Int> path, Action onArrive)
        {
            for (var i = 0; i < path.Count; i++)
            {
                var previous = new List<Vector2Int>(worldMapPartyTiles);
                worldMapPartyTiles[0] = path[i];
                for (var p = 1; p < worldMapPartyTiles.Count; p++)
                {
                    worldMapPartyTiles[p] = previous[Mathf.Min(p - 1, previous.Count - 1)];
                }

                RefreshAll();
                yield return new WaitForSeconds(WorldMapMoveStepSeconds);
            }

            worldMapMoveCoroutine = null;
            onArrive?.Invoke();
        }

        private void StartWorldMapTowerBattle()
        {
            if (worldMapTowerCoroutine != null || battlePlaying || activeBattle != null || dungeonBattlePlaying)
            {
                return;
            }

            worldMapTowerCoroutine = StartCoroutine(StartWorldMapTowerBattleRoutine());
        }

        private IEnumerator StartWorldMapTowerBattleRoutine()
        {
            if (runtime == null || runtime.State == null)
            {
                worldMapTowerCoroutine = null;
                yield break;
            }

            EnsureWorldMapPartyTiles();
            if (worldMapPartyTiles[0] != WorldMapTowerTile)
            {
                StartWorldMapPartyMoveTo(WorldMapTowerTile, null);
                while (worldMapMoveCoroutine != null)
                {
                    yield return null;
                }
            }

            var boss = runtime.CanChallengeBoss();
            yield return PlayBattle(boss);
            worldMapTowerCoroutine = null;
        }

        private List<Vector2Int> FindWorldMapPath(Vector2Int start, Vector2Int target)
        {
            var result = new List<Vector2Int>();
            if (start == target)
            {
                return result;
            }

            var queue = new Queue<Vector2Int>();
            var visited = new HashSet<Vector2Int> { start };
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            queue.Enqueue(start);

            var dirs = new[]
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1)
            };

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == target)
                {
                    break;
                }

                foreach (var dir in dirs)
                {
                    var next = current + dir;
                    if (!visited.Contains(next) && IsWorldMapWalkable(next.x, next.y))
                    {
                        visited.Add(next);
                        previous[next] = current;
                        queue.Enqueue(next);
                    }
                }
            }

            if (!previous.ContainsKey(target))
            {
                return result;
            }

            var cursor = target;
            while (cursor != start)
            {
                result.Insert(0, cursor);
                cursor = previous[cursor];
            }

            return result;
        }

        private void EnsureWorldMapPartyTiles()
        {
            if (worldMapPartyTiles.Count > 0)
            {
                return;
            }

            worldMapPartyTiles.Add(new Vector2Int(2, 5));
            worldMapPartyTiles.Add(new Vector2Int(2, 6));
            worldMapPartyTiles.Add(new Vector2Int(1, 6));
            worldMapPartyTiles.Add(new Vector2Int(1, 5));
            worldMapPartyTiles.Add(new Vector2Int(1, 4));
        }

        private bool IsWorldMapWalkable(int x, int y)
        {
            if (x < 0 || x >= WorldMapWidth || y < 0 || y >= WorldMapHeight)
            {
                return false;
            }

            var kind = ResolveWorldMapTileKind(x, y);
            return kind != WorldMapTileKind.Water
                && kind != WorldMapTileKind.Mountain
                && kind != WorldMapTileKind.Forest;
        }

        private WorldMapTileKind ResolveWorldMapTileKind(int x, int y)
        {
            if (x == WorldMapTowerTile.x && y == WorldMapTowerTile.y)
            {
                return WorldMapTileKind.Tower;
            }

            if (x == WorldMapCityTile.x && y == WorldMapCityTile.y)
            {
                return WorldMapTileKind.City;
            }

            if (x == 10 && y == 2)
            {
                return WorldMapTileKind.Portal;
            }

            if ((y == 0 && x > 0 && x < 5) || (x == 11 && y > 4) || (x == 0 && y == 8))
            {
                return WorldMapTileKind.Water;
            }

            if ((x == 8 && y >= 5) || (x == 9 && y == 6) || (x == 4 && y == 8))
            {
                return WorldMapTileKind.Mountain;
            }

            if ((x == 1 && y == 2) || (x == 2 && y == 2) || (x == 3 && y == 1) || (x == 4 && y == 7) || (x == 5 && y == 7))
            {
                return WorldMapTileKind.Forest;
            }

            if ((y == 5 && x >= 2 && x <= 8)
                || (x == 6 && y >= 3 && y <= 6)
                || (y == 3 && x >= 6 && x <= 10)
                || (x == 10 && y >= 2 && y <= 3)
                || (x == 2 && y >= 5 && y <= 6))
            {
                return WorldMapTileKind.Road;
            }

            return WorldMapTileKind.Grass;
        }

        private Color ResolveWorldMapTileColor(WorldMapTileKind kind, int x, int y)
        {
            switch (kind)
            {
                case WorldMapTileKind.Road:
                    return new Color(0.46f, 0.35f, 0.17f, 1f);
                case WorldMapTileKind.Forest:
                    return new Color(0.10f, 0.28f, 0.13f, 1f);
                case WorldMapTileKind.Water:
                    return new Color(0.09f, 0.24f, 0.36f, 1f);
                case WorldMapTileKind.Mountain:
                    return new Color(0.31f, 0.29f, 0.25f, 1f);
                case WorldMapTileKind.Tower:
                    return new Color(0.40f, 0.29f, 0.18f, 1f);
                case WorldMapTileKind.City:
                    return new Color(0.32f, 0.22f, 0.12f, 1f);
                case WorldMapTileKind.Portal:
                    return new Color(0.24f, 0.16f, 0.31f, 1f);
                default:
                    var offset = ((x + y) % 2) * 0.035f;
                    return new Color(0.18f + offset, 0.36f + offset, 0.15f, 1f);
            }
        }

        private string ResolveWorldMapTileMark(WorldMapTileKind kind)
        {
            switch (kind)
            {
                case WorldMapTileKind.Forest:
                    return "F";
                case WorldMapTileKind.Water:
                    return "~";
                case WorldMapTileKind.Mountain:
                    return "^";
                default:
                    return string.Empty;
            }
        }

        private Color ResolveWorldMapPartyColor(int index)
        {
            switch (index)
            {
                case 1:
                    return new Color(0.30f, 0.64f, 1f, 1f);
                case 2:
                    return new Color(1f, 0.38f, 0.24f, 1f);
                case 3:
                    return new Color(0.34f, 0.72f, 0.28f, 1f);
                default:
                    return new Color(0.78f, 0.68f, 0.42f, 1f);
            }
        }

        private void PlaceWorldMapOverlay(RectTransform rect, int x, int y, Vector2 size)
        {
            rect.anchorMin = ResolveWorldMapTileAnchor(x, y);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            rect.SetAsLastSibling();
        }

        private Vector2 ResolveWorldMapTileAnchor(int x, int y)
        {
            const float minX = 0.035f;
            const float maxX = 0.965f;
            const float minY = 0.06f;
            const float maxY = 0.92f;
            var stepX = (maxX - minX) / WorldMapWidth;
            var stepY = (maxY - minY) / WorldMapHeight;
            return new Vector2(minX + stepX * (x + 0.5f), minY + stepY * (y + 0.5f));
        }
    }
}
