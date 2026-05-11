using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed class BattleUnitGridFitter : MonoBehaviour
    {
        public int Columns = 3;
        public int Rows = 2;
        public float MinGap = 6f;
        public float CardAspectHeightPerWidth = 1f;
        public bool UseAspectRatio = true;
        public float CardWidthScale = 1f;
        public float CardHeightScale = 1f;
        public float TopPaddingWeight = 1f;
        public float RowGapWeight = 1f;
        public float BottomPaddingWeight = 1f;
        public int RecommendedSourceWidth = 1024;
        public bool LogCellSize;
        public string DebugLabel;

        private GridLayoutGroup grid;
        private RectTransform rect;
        private Vector2 lastSize;
        private Vector2 loggedCellSize;
        private bool dirty = true;
        private Coroutine deferredFit;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnEnable()
        {
            dirty = true;
            lastSize = Vector2.zero;
            if (deferredFit != null)
            {
                StopCoroutine(deferredFit);
            }

            deferredFit = StartCoroutine(DeferredFit());
        }

        private void OnDisable()
        {
            if (deferredFit != null)
            {
                StopCoroutine(deferredFit);
                deferredFit = null;
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            dirty = true;
        }

        private void OnTransformChildrenChanged()
        {
            dirty = true;
        }

        private void LateUpdate()
        {
            FitIfNeeded();
        }

        private IEnumerator DeferredFit()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            dirty = true;
            FitIfNeeded();
            deferredFit = null;
        }

        private void CacheComponents()
        {
            if (grid == null)
            {
                grid = GetComponent<GridLayoutGroup>();
            }

            if (rect == null)
            {
                rect = GetComponent<RectTransform>();
            }
        }

        private void FitIfNeeded()
        {
            CacheComponents();
            if (grid == null || rect == null)
            {
                return;
            }

            var size = rect.rect.size;
            if (size.x <= 0f || size.y <= 0f || (!dirty && Approximately(lastSize, size)))
            {
                return;
            }

            dirty = false;
            lastSize = size;
            Fit(size);
        }

        private void Fit(Vector2 size)
        {
            var columns = Mathf.Max(1, Columns);
            var rows = Mathf.Max(1, Rows);
            var minGap = Mathf.Max(0f, MinGap);

            var maxCellWidth = (size.x - minGap * (columns + 1)) / columns;
            var maxCellHeight = (size.y - minGap * (rows + 1)) / rows;
            if (maxCellWidth <= 0f || maxCellHeight <= 0f)
            {
                return;
            }

            var widthScale = Mathf.Clamp(CardWidthScale, 0.1f, 1f);
            var heightScale = Mathf.Clamp(CardHeightScale, 0.1f, 1f);
            var cellWidth = maxCellWidth * widthScale;
            var cellHeight = maxCellHeight * heightScale;
            if (UseAspectRatio)
            {
                var ratio = Mathf.Max(0.01f, CardAspectHeightPerWidth);
                cellHeight = cellWidth * ratio;
                if (cellHeight > maxCellHeight)
                {
                    cellHeight = maxCellHeight;
                    cellWidth = cellHeight / ratio * widthScale;
                }
            }

            var horizontalGap = Mathf.Max(minGap, (size.x - cellWidth * columns) / (columns + 1));
            var verticalFree = Mathf.Max(0f, size.y - cellHeight * rows);
            var rowGapCount = Mathf.Max(0, rows - 1);
            var topWeight = Mathf.Max(0.01f, TopPaddingWeight);
            var rowWeight = rowGapCount > 0 ? Mathf.Max(0.01f, RowGapWeight) * rowGapCount : 0f;
            var bottomWeight = Mathf.Max(0.01f, BottomPaddingWeight);
            var totalWeight = topWeight + rowWeight + bottomWeight;
            var topPadding = Mathf.Max(minGap, verticalFree * topWeight / totalWeight);
            var verticalGap = rowGapCount > 0 ? Mathf.Max(minGap, verticalFree * rowWeight / totalWeight / rowGapCount) : 0f;
            var bottomPadding = Mathf.Max(minGap, verticalFree * bottomWeight / totalWeight);

            grid.cellSize = new Vector2(cellWidth, cellHeight);
            grid.spacing = new Vector2(horizontalGap, verticalGap);
            grid.padding = new RectOffset(
                Mathf.RoundToInt(horizontalGap),
                Mathf.RoundToInt(horizontalGap),
                Mathf.RoundToInt(topPadding),
                Mathf.RoundToInt(bottomPadding));
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);

            LogSizeIfNeeded(new Vector2(cellWidth, cellHeight));
        }

        private void LogSizeIfNeeded(Vector2 cellSize)
        {
            if (!LogCellSize || Approximately(loggedCellSize, cellSize))
            {
                return;
            }

            loggedCellSize = cellSize;
            var sourceWidth = Mathf.Max(1, RecommendedSourceWidth);
            var sourceHeight = Mathf.RoundToInt(sourceWidth * cellSize.y / cellSize.x);
            var label = string.IsNullOrWhiteSpace(DebugLabel) ? name : DebugLabel;
            Debug.Log(
                "[BattleUnitGridFitter] "
                + label
                + " cellSize="
                + cellSize.x.ToString("0.##")
                + "x"
                + cellSize.y.ToString("0.##")
                + " recommend="
                + sourceWidth
                + "x"
                + sourceHeight);
        }

        private static bool Approximately(Vector2 left, Vector2 right)
        {
            return Mathf.Abs(left.x - right.x) < 0.01f && Mathf.Abs(left.y - right.y) < 0.01f;
        }
    }
}
