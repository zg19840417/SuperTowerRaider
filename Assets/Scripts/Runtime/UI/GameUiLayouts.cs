using System;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    internal sealed class DetailSquareGridLayout : LayoutGroup
    {
        public int Columns = 3;
        public int Rows = 4;
        public float Spacing = 6f;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(0f, 0f, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            var cellSize = CalculateCellSize();
            var height = padding.vertical + Rows * cellSize + Math.Max(0, Rows - 1) * Spacing;
            SetLayoutInputForAxis(height, height, 1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            ApplyLayout();
        }

        public override void SetLayoutVertical()
        {
            ApplyLayout();
        }

        private float CalculateCellSize()
        {
            var availableWidth = rectTransform.rect.width - padding.horizontal - Math.Max(0, Columns - 1) * Spacing;
            var availableHeight = rectTransform.rect.height - padding.vertical - Math.Max(0, Rows - 1) * Spacing;
            if (availableWidth <= 0f)
            {
                return 0f;
            }

            if (availableHeight <= 0f)
            {
                return availableWidth / Math.Max(1, Columns);
            }

            return Math.Min(availableWidth / Math.Max(1, Columns), availableHeight / Math.Max(1, Rows));
        }

        private void ApplyLayout()
        {
            var cellSize = CalculateCellSize();
            var totalWidth = Columns * cellSize + Math.Max(0, Columns - 1) * Spacing;
            var totalHeight = Rows * cellSize + Math.Max(0, Rows - 1) * Spacing;
            var startX = padding.left + Math.Max(0f, (rectTransform.rect.width - padding.horizontal - totalWidth) * 0.5f);
            var startY = padding.top + Math.Max(0f, (rectTransform.rect.height - padding.vertical - totalHeight) * 0.5f);

            for (var i = 0; i < rectChildren.Count; i++)
            {
                var child = rectChildren[i];
                var row = i / Math.Max(1, Columns);
                var column = i % Math.Max(1, Columns);
                SetChildAlongAxis(child, 0, startX + column * (cellSize + Spacing), cellSize);
                SetChildAlongAxis(child, 1, startY + row * (cellSize + Spacing), cellSize);
            }
        }
    }

    internal sealed class SkillSkillGridLayout : LayoutGroup
    {
        public float MinTitleHeight = 24f;
        public float MaxTitleHeight = 24f;
        public float CellSpacing = 5f;
        public float CellScale = 0.95f;
        public bool IncludeInscription = true;
        public bool IncludeEngraving = false;
        public bool AlignTop = false;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(0f, 0f, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            var cellSize = CalculateCellSize(out var titleHeight);
            var titleRows = GetTitleRowCount();
            var cellRows = GetCellRowCount();
            var rowCount = titleRows + cellRows;
            var height = rowCount > 0
                ? padding.vertical + titleHeight * titleRows + cellSize * cellRows + CellSpacing * Math.Max(0, rowCount - 1)
                : padding.vertical + titleHeight + cellSize;
            SetLayoutInputForAxis(height, height, 1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            ApplyLayout();
        }

        public override void SetLayoutVertical()
        {
            ApplyLayout();
        }

        private float CalculateCellSize(out float titleHeight)
        {
            var widthCell = (rectTransform.rect.width - padding.horizontal - CellSpacing * 2f) / 3f;
            var titleRows = GetTitleRowCount();
            var cellRows = GetCellRowCount();
            var rowCount = titleRows + cellRows;
            var heightCell = cellRows > 0
                ? (rectTransform.rect.height - padding.vertical - MinTitleHeight * titleRows - CellSpacing * Math.Max(0, rowCount - 1)) / cellRows
                : rectTransform.rect.height - padding.vertical - MinTitleHeight;
            var baseCell = Math.Max(0f, Math.Min(widthCell, heightCell));
            var cellSize = baseCell * Mathf.Clamp(CellScale, 0.1f, 1f);
            if (titleRows <= 1)
            {
                titleHeight = MinTitleHeight;
                return cellSize;
            }

            var availableHeight = rectTransform.rect.height - padding.vertical - CellSpacing * Math.Max(0, rowCount - 1);
            titleHeight = Mathf.Clamp((availableHeight - cellSize * cellRows) / titleRows, MinTitleHeight, MaxTitleHeight);
            return cellSize;
        }

        private void ApplyLayout()
        {
            var cellSize = CalculateCellSize(out var titleHeight);
            var gridWidth = cellSize * 3f + CellSpacing * 2f;
            var titleRows = GetTitleRowCount();
            var cellRows = GetCellRowCount();
            var rowCount = titleRows + cellRows;
            var totalHeight = titleHeight * titleRows + cellSize * cellRows + CellSpacing * Math.Max(0, rowCount - 1);
            var startX = padding.left + Math.Max(0f, (rectTransform.rect.width - padding.horizontal - gridWidth) * 0.5f);
            var startY = (float)padding.top;
            if (!AlignTop)
            {
                startY += Mathf.Max(0f, (rectTransform.rect.height - padding.vertical - totalHeight) * 0.5f);
            }

            if (rectChildren.Count <= 0)
            {
                return;
            }

            SetChildAlongAxis(rectChildren[0], 0, startX, gridWidth);
            SetChildAlongAxis(rectChildren[0], 1, startY, titleHeight);

            var skillY = startY + titleHeight;
            for (var i = 0; i < 3 && i + 1 < rectChildren.Count; i++)
            {
                SetChildAlongAxis(rectChildren[i + 1], 0, startX + i * (cellSize + CellSpacing), cellSize);
                SetChildAlongAxis(rectChildren[i + 1], 1, skillY, cellSize);
            }

            if (!IncludeInscription)
            {
                return;
            }

            var inscriptionTitleIndex = 4;
            var inscriptionTitleY = skillY + cellSize + CellSpacing;
            if (inscriptionTitleIndex < rectChildren.Count)
            {
                SetChildAlongAxis(rectChildren[inscriptionTitleIndex], 0, startX, gridWidth);
                SetChildAlongAxis(rectChildren[inscriptionTitleIndex], 1, inscriptionTitleY, titleHeight);
            }

            var inscriptionStartY = inscriptionTitleY + titleHeight;
            for (var i = 0; i < 6 && i + 5 < rectChildren.Count; i++)
            {
                var row = i / 3;
                var column = i % 3;
                SetChildAlongAxis(rectChildren[i + 5], 0, startX + column * (cellSize + CellSpacing), cellSize);
                SetChildAlongAxis(rectChildren[i + 5], 1, inscriptionStartY + row * (cellSize + CellSpacing), cellSize);
            }

            if (!IncludeEngraving)
            {
                return;
            }

            var engravingTitleIndex = 11;
            var engravingTitleY = inscriptionStartY + cellSize * 2f + CellSpacing * 2f;
            if (engravingTitleIndex < rectChildren.Count)
            {
                SetChildAlongAxis(rectChildren[engravingTitleIndex], 0, startX, gridWidth);
                SetChildAlongAxis(rectChildren[engravingTitleIndex], 1, engravingTitleY, titleHeight);
            }

            var engravingStartY = engravingTitleY + titleHeight;
            for (var i = 0; i < 3 && i + 12 < rectChildren.Count; i++)
            {
                SetChildAlongAxis(rectChildren[i + 12], 0, startX + i * (cellSize + CellSpacing), cellSize);
                SetChildAlongAxis(rectChildren[i + 12], 1, engravingStartY, cellSize);
            }
        }

        private int GetTitleRowCount()
        {
            if (!IncludeInscription)
            {
                return 1;
            }

            return IncludeEngraving ? 3 : 2;
        }

        private int GetCellRowCount()
        {
            if (!IncludeInscription)
            {
                return 1;
            }

            return IncludeEngraving ? 4 : 3;
        }
    }

    internal sealed class BagSquareGridLayout : LayoutGroup
    {
        public int Columns = 6;
        public float Spacing = 14f;
        public float FixedCellSize = 0f;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(0f, 0f, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            var cellSize = CalculateCellSize();
            var rows = Mathf.CeilToInt(rectChildren.Count / (float)Math.Max(1, Columns));
            var height = padding.vertical + rows * cellSize + Math.Max(0, rows - 1) * Spacing;
            SetLayoutInputForAxis(height, height, 1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            ApplyLayout();
        }

        public override void SetLayoutVertical()
        {
            ApplyLayout();
        }

        private float CalculateCellSize()
        {
            if (FixedCellSize > 0f)
            {
                return FixedCellSize;
            }

            var availableWidth = rectTransform.rect.width - padding.horizontal - Math.Max(0, Columns - 1) * Spacing;
            return availableWidth <= 0f ? 0f : availableWidth / Math.Max(1, Columns);
        }

        private void ApplyLayout()
        {
            var cellSize = CalculateCellSize();
            for (var i = 0; i < rectChildren.Count; i++)
            {
                var child = rectChildren[i];
                var row = i / Math.Max(1, Columns);
                var column = i % Math.Max(1, Columns);
                SetChildAlongAxis(child, 0, padding.left + column * (cellSize + Spacing), cellSize);
                SetChildAlongAxis(child, 1, padding.top + row * (cellSize + Spacing), cellSize);
            }
        }
    }

    internal sealed class RecruitResultLadderLayout : LayoutGroup
    {
        public float CardAspect = 1.28f;
        public float TagHeight = 38f;
        public float TagGap = 14f;
        public float ColumnGap = 22f;
        public float RowGap = 10f;
        public float CardWidth = 180f;
        public float TwoColumnCenterOffsetRatio = 0.32f;
        public bool OverlapRows;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(0f, 0f, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            var layout = CalculateLayout();
            var height = padding.vertical + layout.RowCount * layout.CellHeight + Math.Max(0, layout.RowCount - 1) * RowGap;
            SetLayoutInputForAxis(height, height, 1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            ApplyLayout();
        }

        public override void SetLayoutVertical()
        {
            ApplyLayout();
        }

        private LayoutMetrics CalculateLayout()
        {
            var childCount = rectChildren.Count;
            var rowCount = GetRowCount(childCount);
            var cardWidth = Mathf.Max(1f, CardWidth);
            return new LayoutMetrics(rowCount, cardWidth, cardWidth * CardAspect + TagGap + TagHeight);
        }

        private void ApplyLayout()
        {
            var layout = CalculateLayout();
            if (layout.RowCount <= 0 || layout.CardWidth <= 0f)
            {
                return;
            }

            var rowStep = CalculateRowStep(layout);
            var totalHeight = layout.CellHeight + Math.Max(0, layout.RowCount - 1) * rowStep;
            var startY = padding.top + Math.Max(0f, (rectTransform.rect.height - padding.vertical - totalHeight) * 0.5f);
            var availableWidth = Math.Max(1f, rectTransform.rect.width - padding.horizontal);
            var centerX = padding.left + availableWidth * 0.5f;
            var columnCenterOffset = CalculateTwoColumnCenterOffset(availableWidth, layout.CardWidth);
            for (var i = 0; i < rectChildren.Count; i++)
            {
                var row = GetRowIndex(i);
                var single = IsSingleColumnRow(row, i, rectChildren.Count);
                var leftColumn = IsLeftColumn(i);
                var x = single
                    ? centerX - layout.CardWidth * 0.5f
                    : centerX + (leftColumn ? -columnCenterOffset : columnCenterOffset) - layout.CardWidth * 0.5f;
                var y = startY + row * rowStep;
                SetChildAlongAxis(rectChildren[i], 0, x, layout.CardWidth);
                SetChildAlongAxis(rectChildren[i], 1, y, layout.CellHeight);
            }
        }

        private float CalculateTwoColumnCenterOffset(float availableWidth, float cardWidth)
        {
            var minimumOffset = cardWidth * 0.5f + Math.Max(0f, ColumnGap) * 0.5f;
            var maximumOffset = Math.Max(minimumOffset, (availableWidth - cardWidth) * 0.5f);
            var targetOffset = availableWidth * Mathf.Clamp(TwoColumnCenterOffsetRatio, 0.1f, 0.5f);
            return Mathf.Clamp(Math.Max(minimumOffset, targetOffset), minimumOffset, maximumOffset);
        }

        private float CalculateRowStep(LayoutMetrics layout)
        {
            if (!OverlapRows || layout.RowCount <= 1)
            {
                return layout.CellHeight + RowGap;
            }

            var availableHeight = Math.Max(1f, rectTransform.rect.height - padding.vertical);
            return Mathf.Max(RowGap, (availableHeight - layout.CellHeight) / Math.Max(1, layout.RowCount - 1));
        }

        private static int GetRowCount(int childCount)
        {
            if (childCount <= 0)
            {
                return 0;
            }

            if (childCount == 1)
            {
                return 1;
            }

            return 1 + Mathf.CeilToInt((childCount - 1) * 0.75f);
        }

        private static int GetRowIndex(int index)
        {
            switch (index)
            {
                case 0:
                    return 0;
                case 1:
                case 2:
                    return 1;
                case 3:
                    return 2;
                case 4:
                case 5:
                    return 3;
                case 6:
                    return 4;
                case 7:
                case 8:
                    return 5;
                default:
                    return 6 + (index - 9);
            }
        }

        private static bool IsSingleColumnRow(int row, int index, int childCount)
        {
            if (childCount == 1)
            {
                return true;
            }

            return index == 0 || index == 3 || index == 6 || index >= 9;
        }

        private static bool IsLeftColumn(int index)
        {
            return index == 1 || index == 4 || index == 7;
        }

        private readonly struct LayoutMetrics
        {
            public readonly int RowCount;
            public readonly float CardWidth;
            public readonly float CellHeight;

            public LayoutMetrics(int rowCount, float cardWidth, float cellHeight)
            {
                RowCount = rowCount;
                CardWidth = cardWidth;
                CellHeight = cellHeight;
            }
        }
    }
}
