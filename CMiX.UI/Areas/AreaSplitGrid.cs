// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;

namespace CMiX.UI.Areas
{
    // The Grid of one split in the grid layer of a PanelAreas: a cell for each child and the edge in the middle.
    // The edge takes only the room that its overlap leaves.
    internal sealed class AreaSplitGrid
    {
        private const string HorizontalClass = "horizontal";
        private const string VerticalClass = "vertical";
        private const int FirstCell = 0;
        private const int EdgeCell = 1;
        private const int SecondCell = 2;

        private readonly PanelAreas panel;
        private readonly AreaSplit split;
        private Control? first;
        private Control? second;

        private AreaSplitGrid(PanelAreas panel, AreaSplit split, Grid grid, GridSplitterEdge edge)
        {
            this.panel = panel;
            this.split = split;
            Grid = grid;
            Edge = edge;
        }

        public Grid Grid { get; }

        public GridSplitterEdge Edge { get; }

        // Makes the Grid of the split with its edge. The end of a drag of the edge writes the ratio.
        internal static AreaSplitGrid Create(PanelAreas panel, AreaSplit split)
        {
            var grid = new AreaSplitGrid(panel, split, new Grid(), CreateEdge());
            grid.Grid.Children.Add(grid.Edge);
            grid.Edge.DragCompleted += (s, e) => grid.WriteRatio();
            return grid;
        }

        private static GridSplitterEdge CreateEdge()
        {
            var edge = new GridSplitterEdge { ResizeBehavior = GridResizeBehavior.PreviousAndNext };
            edge.Classes.Add(PanelAreas.EdgeClass);
            return edge;
        }

        // The Grid has a cell for each child and the edge in the middle.
        internal void LayOutCells()
        {
            Grid.ColumnDefinitions.Clear();
            Grid.RowDefinitions.Clear();
            for (var cell = FirstCell; cell <= SecondCell; cell++)
            {
                if (split.Direction == SplitDirection.Horizontal)
                {
                    Grid.ColumnDefinitions.Add(CreateColumn(cell));
                }
                else
                {
                    Grid.RowDefinitions.Add(CreateRow(cell));
                }
            }

            ApplyRatio();
            ApplyLeastHeight();
            TurnEdge();
            PositionCell(CellAt(AreaSide.First), AreaSide.First);
            PositionCell(CellAt(AreaSide.Second), AreaSide.Second);
        }

        private static ColumnDefinition CreateColumn(int cell)
        {
            if (cell == EdgeCell)
            {
                return new ColumnDefinition(GridLength.Auto);
            }

            return new ColumnDefinition();
        }

        private static RowDefinition CreateRow(int cell)
        {
            if (cell == EdgeCell)
            {
                return new RowDefinition(GridLength.Auto);
            }

            return new RowDefinition();
        }

        private void TurnEdge()
        {
            if (split.Direction == SplitDirection.Horizontal)
            {
                Edge.Classes.Set(VerticalClass, false);
                Edge.Classes.Set(HorizontalClass, true);
                Edge.ResizeDirection = GridResizeDirection.Columns;
            }
            else
            {
                Edge.Classes.Set(HorizontalClass, false);
                Edge.Classes.Set(VerticalClass, true);
                Edge.ResizeDirection = GridResizeDirection.Rows;
            }

            ApplyOverlap();
            SetCell(Edge, split.Direction, EdgeCell);
        }

        // The overlap puts the edge over the line between the two cells, so the edge takes no room of its own.
        internal void ApplyOverlap()
        {
            Edge.Margin = panel.EdgeOverlap(split.Direction);
        }

        // Puts the control in the column of the cell when the direction is Horizontal, else in the row of the cell.
        private static void SetCell(Control view, SplitDirection direction, int cell)
        {
            if (direction == SplitDirection.Horizontal)
            {
                Grid.SetColumn(view, cell);
                Grid.SetRow(view, FirstCell);
            }
            else
            {
                Grid.SetColumn(view, FirstCell);
                Grid.SetRow(view, cell);
            }
        }

        internal void ApplyRatio()
        {
            var firstLength = AreaSplitShare.FirstLength(split.Ratio);
            var secondLength = AreaSplitShare.SecondLength(split.Ratio);
            if (split.Direction == SplitDirection.Horizontal)
            {
                Grid.ColumnDefinitions[FirstCell].Width = firstLength;
                Grid.ColumnDefinitions[SecondCell].Width = secondLength;
            }
            else
            {
                Grid.RowDefinitions[FirstCell].Height = firstLength;
                Grid.RowDefinitions[SecondCell].Height = secondLength;
            }
        }

        // Each cell of a stacked split is never lower than the least height of the area that it shows.
        // A split side by side keeps the height of its cells free.
        internal void ApplyLeastHeight()
        {
            if (split.Direction == SplitDirection.Horizontal)
            {
                return;
            }

            Grid.RowDefinitions[FirstCell].MinHeight = panel.LeastHeightOf(split.First);
            Grid.RowDefinitions[SecondCell].MinHeight = panel.LeastHeightOf(split.Second);
        }

        // The splitter leaves the sizes of the two cells as star lengths. Their share is the new ratio.
        private void WriteRatio()
        {
            double firstLength;
            double secondLength;
            if (split.Direction == SplitDirection.Horizontal)
            {
                firstLength = Grid.ColumnDefinitions[FirstCell].Width.Value;
                secondLength = Grid.ColumnDefinitions[SecondCell].Width.Value;
            }
            else
            {
                firstLength = Grid.RowDefinitions[FirstCell].Height.Value;
                secondLength = Grid.RowDefinitions[SecondCell].Height.Value;
            }

            var ratio = AreaSplitShare.RatioOf(firstLength, secondLength);
            if (ratio == null)
            {
                return;
            }

            // An equal ratio raises no change, so the cells take the star lengths here.
            if (split.Ratio == ratio.Value)
            {
                ApplyRatio();
                return;
            }

            split.Ratio = ratio.Value;
        }

        // Puts the view of each child in its cell. The edge stays the last child, so it lies over the cells.
        internal void PlaceCells()
        {
            Grid.Children.RemoveAll(Grid.Children.Where(child => child != Edge).ToList());
            PlaceCell(AreaSide.First);
            PlaceCell(AreaSide.Second);
        }

        private void PlaceCell(AreaSide side)
        {
            var view = panel.ViewOf(split.ChildAt(side));
            PositionCell(view, side);
            Grid.Children.Insert(0, view);
            SetCellAt(side, view);
        }

        private void PositionCell(Control? view, AreaSide side)
        {
            if (view == null)
            {
                return;
            }

            var cell = FirstCell;
            if (side == AreaSide.Second)
            {
                cell = SecondCell;
            }

            SetCell(view, split.Direction, cell);
        }

        private Control? CellAt(AreaSide side)
        {
            if (side == AreaSide.First)
            {
                return first;
            }

            return second;
        }

        private void SetCellAt(AreaSide side, Control view)
        {
            if (side == AreaSide.First)
            {
                first = view;
            }
            else
            {
                second = view;
            }
        }
    }
}
