// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Areas.Tree;

namespace CMiX.UI.Areas.Layout
{
    // Exchanges X and Y of a stacked split. So the code of a split knows only X and Width. A second turn gives the first value again.
    internal static class SplitAxis
    {
        public static Rect Turn(this SplitDirection direction, Rect rect)
        {
            if (direction == SplitDirection.Horizontal)
            {
                return rect;
            }

            return new Rect(rect.Y, rect.X, rect.Height, rect.Width);
        }

        public static Point Turn(this SplitDirection direction, Point point)
        {
            if (direction == SplitDirection.Horizontal)
            {
                return point;
            }

            return new Point(point.Y, point.X);
        }
    }
}
