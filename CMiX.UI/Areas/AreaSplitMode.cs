// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Input;
using CMiX.UI.Modes;

namespace CMiX.UI.Areas
{
    // The placement of a split, as in Blender: a line follows the pointer in the area under it. A commit splits that area at the line.
    internal sealed class AreaSplitMode : IModeTemporary
    {
        private const double Half = 0.5;

        private readonly PanelAreas panel;
        private bool ended;
        private double leastHeight;

        public AreaSplitMode(PanelAreas panel, AreaLeaf area, SplitDirection direction, Rect bounds, double leastHeight)
        {
            this.panel = panel;
            Area = area;
            Direction = direction;
            Bounds = bounds;
            this.leastHeight = leastHeight;
        }

        // The area that a commit splits. It follows the pointer across the areas.
        public AreaLeaf Area { get; private set; }

        public SplitDirection Direction { get; }

        // The bounds of the host of the area, in the panel.
        public Rect Bounds { get; private set; }

        // The position of the line in the panel: an X when the areas go side by side, else a Y.
        public double Position { get; private set; }

        // The resize cursor of the edge that a commit creates.
        public StandardCursorType CursorType
        {
            get
            {
                if (Direction == SplitDirection.Horizontal)
                {
                    return StandardCursorType.SizeWestEast;
                }

                return StandardCursorType.SizeNorthSouth;
            }
        }

        public bool IsInMode => !ended;

        // The share of the first area: the position of the line over the length of the area.
        public double Ratio
        {
            get
            {
                if (Length <= 0)
                {
                    return Half;
                }

                return (Position - Start) / Length;
            }
        }

        private double Start
        {
            get
            {
                if (Direction == SplitDirection.Horizontal)
                {
                    return Bounds.X;
                }

                return Bounds.Y;
            }
        }

        private double Length
        {
            get
            {
                if (Direction == SplitDirection.Horizontal)
                {
                    return Bounds.Width;
                }

                return Bounds.Height;
            }
        }

        // Puts the line at the point, inside the bounds of the area. A line on an edge of the area gives no split.
        // A line across the area keeps the least height of the area from the top edge and from the bottom edge, so each new area can show its bar.
        // An area lower than two least heights gets the line in its middle.
        public void MoveTo(Point pointInPanel)
        {
            if (Direction == SplitDirection.Horizontal)
            {
                Position = Math.Clamp(pointInPanel.X, Start, Start + Length);
                return;
            }

            var low = Start + leastHeight;
            var high = Start + Length - leastHeight;
            if (low > high)
            {
                Position = Start + Length * Half;
                return;
            }

            Position = Math.Clamp(pointInPanel.Y, low, high);
        }

        // Makes the area the target of the split and puts the line at the point in its host.
        public void MoveTo(AreaLeaf area, Rect hostBounds, double areaLeastHeight, Point pointInPanel)
        {
            Area = area;
            Bounds = hostBounds;
            leastHeight = areaLeastHeight;
            MoveTo(pointInPanel);
        }

        // Takes the area of the panel at the point. Over an edge or a gap, the mode keeps its last area and line.
        // The highlight of the target covers its host, so the mode finds the area by its bounds and not by the pointer events of the host.
        internal void MoveToAreaAt(Point pointInPanel)
        {
            var all = new Rect(panel.Bounds.Size);
            foreach (var leaf in panel.LeavesShown())
            {
                var hostBounds = panel.HostBoundsOf(leaf, all);
                if (!hostBounds.Contains(pointInPanel))
                {
                    continue;
                }

                MoveTo(leaf, hostBounds, panel.LeastHeightOf(leaf), pointInPanel);
                panel.InvalidateArrange();
                return;
            }
        }

        // The line goes across the area at the position of the mode, centered on it.
        internal Rect LineBounds(double lineSize)
        {
            if (Direction == SplitDirection.Horizontal)
            {
                return new Rect(Position - lineSize / 2, Bounds.Y, lineSize, Bounds.Height);
            }

            return new Rect(Bounds.X, Position - lineSize / 2, Bounds.Width, lineSize);
        }

        public void CommitMode()
        {
            if (ended)
            {
                return;
            }

            var ratio = Ratio;
            End();
            if (panel.Tree == null || !AreaSplitShare.IsShare(ratio))
            {
                return;
            }

            panel.Tree.SplitAreaAt(Area, Direction, ratio);
        }

        public void CancelMode()
        {
            if (ended)
            {
                return;
            }

            End();
        }

        private void End()
        {
            ended = true;
            panel.EndSplit(this);
        }
    }
}
