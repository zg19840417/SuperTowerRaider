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
        public float TitleColumnWidth = 30f;
        public float TitleColumnGap = 6f;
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
            var cellSize = CalculateCellSize();
            var cellRows = GetCellRowCount();
            var height = cellRows > 0
                ? padding.vertical + cellSize * cellRows + CellSpacing * Math.Max(0, cellRows - 1)
                : padding.vertical + cellSize;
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
            var titleWidth = Mathf.Max(0f, TitleColumnWidth);
            var titleGap = titleWidth > 0f ? Mathf.Max(0f, TitleColumnGap) : 0f;
            var widthCell = (rectTransform.rect.width - padding.horizontal - titleWidth - titleGap - CellSpacing * 2f) / 3f;
            var cellRows = GetCellRowCount();
            var heightCell = cellRows > 0
                ? (rectTransform.rect.height - padding.vertical - CellSpacing * Math.Max(0, cellRows - 1)) / cellRows
                : rectTransform.rect.height - padding.vertical;
            var baseCell = Math.Max(0f, Math.Min(widthCell, heightCell));
            return baseCell * Mathf.Clamp(CellScale, 0.1f, 1f);
        }

        private void ApplyLayout()
        {
            var cellSize = CalculateCellSize();
            var titleWidth = Mathf.Max(0f, TitleColumnWidth);
            var titleGap = titleWidth > 0f ? Mathf.Max(0f, TitleColumnGap) : 0f;
            var gridWidth = cellSize * 3f + CellSpacing * 2f;
            var cellRows = GetCellRowCount();
            var totalWidth = titleWidth + titleGap + gridWidth;
            var totalHeight = cellSize * cellRows + CellSpacing * Math.Max(0, cellRows - 1);
            var startX = padding.left + Math.Max(0f, (rectTransform.rect.width - padding.horizontal - totalWidth) * 0.5f);
            var gridStartX = startX + titleWidth + titleGap;
            var startY = (float)padding.top;
            if (!AlignTop)
            {
                startY += Mathf.Max(0f, (rectTransform.rect.height - padding.vertical - totalHeight) * 0.5f);
            }

            if (rectChildren.Count <= 0)
            {
                return;
            }

            var childIndex = 0;
            var skillFrame = GetOptionalGroupFrame(ref childIndex);
            if (skillFrame != null)
            {
                SetChildAlongAxis(skillFrame, 0, gridStartX - 4f, Mathf.Max(0f, gridWidth + 8f));
                SetChildAlongAxis(skillFrame, 1, startY - 4f, Mathf.Max(0f, cellSize + 8f));
            }

            if (childIndex >= rectChildren.Count)
            {
                return;
            }

            SetChildAlongAxis(rectChildren[childIndex], 0, startX, titleWidth);
            SetChildAlongAxis(rectChildren[childIndex], 1, startY, cellSize);
            childIndex++;

            var skillY = startY;
            for (var i = 0; i < 3 && childIndex < rectChildren.Count; i++, childIndex++)
            {
                SetChildAlongAxis(rectChildren[childIndex], 0, gridStartX + i * (cellSize + CellSpacing), cellSize);
                SetChildAlongAxis(rectChildren[childIndex], 1, skillY, cellSize);
            }

            if (!IncludeInscription)
            {
                return;
            }

            var inscriptionTitleY = skillY + cellSize + CellSpacing;
            var inscriptionFrame = GetOptionalGroupFrame(ref childIndex);
            if (inscriptionFrame != null)
            {
                SetChildAlongAxis(inscriptionFrame, 0, gridStartX - 4f, Mathf.Max(0f, gridWidth + 8f));
                SetChildAlongAxis(inscriptionFrame, 1, inscriptionTitleY - 4f, Mathf.Max(0f, cellSize * 2f + CellSpacing + 8f));
            }

            if (childIndex < rectChildren.Count)
            {
                SetChildAlongAxis(rectChildren[childIndex], 0, startX, titleWidth);
                SetChildAlongAxis(rectChildren[childIndex], 1, inscriptionTitleY, cellSize * 2f + CellSpacing);
                childIndex++;
            }

            var inscriptionStartY = inscriptionTitleY;
            for (var i = 0; i < 6 && childIndex < rectChildren.Count; i++, childIndex++)
            {
                var row = i / 3;
                var column = i % 3;
                SetChildAlongAxis(rectChildren[childIndex], 0, gridStartX + column * (cellSize + CellSpacing), cellSize);
                SetChildAlongAxis(rectChildren[childIndex], 1, inscriptionStartY + row * (cellSize + CellSpacing), cellSize);
            }

            if (!IncludeEngraving)
            {
                return;
            }

            var engravingTitleY = inscriptionStartY + cellSize * 2f + CellSpacing * 2f;
            var engravingFrame = GetOptionalGroupFrame(ref childIndex);
            if (engravingFrame != null)
            {
                SetChildAlongAxis(engravingFrame, 0, gridStartX - 4f, Mathf.Max(0f, gridWidth + 8f));
                SetChildAlongAxis(engravingFrame, 1, engravingTitleY - 4f, Mathf.Max(0f, cellSize + 8f));
            }

            if (childIndex < rectChildren.Count)
            {
                SetChildAlongAxis(rectChildren[childIndex], 0, startX, titleWidth);
                SetChildAlongAxis(rectChildren[childIndex], 1, engravingTitleY, cellSize);
                childIndex++;
            }

            var engravingStartY = engravingTitleY;
            for (var i = 0; i < 3 && childIndex < rectChildren.Count; i++, childIndex++)
            {
                SetChildAlongAxis(rectChildren[childIndex], 0, gridStartX + i * (cellSize + CellSpacing), cellSize);
                SetChildAlongAxis(rectChildren[childIndex], 1, engravingStartY, cellSize);
            }
        }

        private RectTransform GetOptionalGroupFrame(ref int childIndex)
        {
            if (childIndex >= rectChildren.Count)
            {
                return null;
            }

            var child = rectChildren[childIndex];
            if (child != null && child.name.EndsWith("GroupFrame", StringComparison.Ordinal))
            {
                childIndex++;
                return child;
            }

            return null;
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
