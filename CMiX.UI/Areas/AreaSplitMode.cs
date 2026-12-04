// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Input;
using CMiX.UI.Interaction;

namespace CMiX.UI.Areas
{
    // The placement of a split, as in Blender: a line follows the pointer in the area under it. A commit splits that area at the line.
    public sealed class AreaSplitMode : IModeTemporary
    {
        private const double Half = 0.5;

        private readonly PanelAreas panel;
        private bool ended;

        public AreaSplitMode(PanelAreas panel, AreaLeaf area, SplitDirection direction, Rect bounds, double least)
        {
            this.panel = panel;
            Area = area;
            Direction = direction;
            Bounds = bounds;
            Least = least;
        }

        // The area that a commit splits. It follows the pointer across the areas.
        public AreaLeaf Area { get; private set; }

        public SplitDirection Direction { get; }

        // The bounds of the host of the area, in the panel.
        public Rect Bounds { get; private set; }

        // The least size of each of the two new areas.
        public double Least { get; }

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

        // Puts the line at the point. Each of the two parts keeps the least size. An area too small for two parts gets the line in its middle.
        public void MoveTo(Point pointInPanel)
        {
            var low = Start + Least;
            var high = Start + Length - Least;
            if (low > high)
            {
                Position = Start + Length * Half;
                return;
            }

            var position = pointInPanel.Y;
            if (Direction == SplitDirection.Horizontal)
            {
                position = pointInPanel.X;
            }

            Position = Math.Clamp(position, low, high);
        }

        // Makes the area the target of the split and puts the line at the point in its host.
        public void MoveTo(AreaLeaf area, Rect hostBounds, Point pointInPanel)
        {
            Area = area;
            Bounds = hostBounds;
            MoveTo(pointInPanel);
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
