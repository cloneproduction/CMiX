// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using CMiX.UI.Areas.Layout;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Modes;

namespace CMiX.UI.Areas.Splitting
{
    // The placement of a split, as in Blender: a line follows the pointer in the area under it. A commit splits that area at the line.
    internal sealed class AreaSplitMode : IModeTemporary
    {
        private readonly PanelAreas panel;
        private readonly SplitDirection direction;
        private PressEndsMode? press;

        public AreaSplitMode(PanelAreas panel, AreaLeaf area, SplitDirection direction)
        {
            this.panel = panel;
            this.direction = direction;
            Area = area;
        }

        // The area that a commit splits. It follows the pointer across the areas.
        public AreaLeaf Area { get; private set; }

        public double Ratio { get; private set; }

        public bool IsInMode => press != null;

        public void Start(Point point)
        {
            press = PressEndsMode.StartTakingClick(panel, this);
            if (press != null)
            {
                panel.Preview.Start(direction);
                PlaceLine(point);
            }
        }

        // Over an edge, the mode keeps its area and its line.
        public void MoveTo(Point point)
        {
            if (!IsInMode || panel.AreaAt(point) is not { } area)
            {
                return;
            }

            Area = area;
            PlaceLine(point);
        }

        public void CommitMode()
        {
            if (!IsInMode)
            {
                return;
            }

            CancelMode();
            if (AreaSplit.IsShare(Ratio))
            {
                panel.Tree?.SplitAreaAt(Area, direction, Ratio);
            }
        }

        public void CancelMode()
        {
            if (!IsInMode)
            {
                return;
            }

            press!.Dispose();
            press = null;
            panel.Preview.IsVisible = false;
        }

        private void PlaceLine(Point point)
        {
            var bounds = panel.BoundsOf(Area);
            var line = direction.Turn(bounds);
            var position = LinePosition(line, direction.Turn(point).X);
            Ratio = (position - line.X) / line.Width;
            panel.Preview.Show(bounds, position);
        }

        // A line across the area keeps the least height at both ends, so each new area can show its bar. Without the room, the line is in the middle.
        private double LinePosition(Rect line, double wanted)
        {
            var least = 0.0;
            if (direction == SplitDirection.Vertical)
            {
                least = panel.LeastHeightOf(Area);
            }

            if (line.X + least > line.Right - least)
            {
                return line.Center.X;
            }

            return Math.Clamp(wanted, line.X + least, line.Right - least);
        }
    }
}
