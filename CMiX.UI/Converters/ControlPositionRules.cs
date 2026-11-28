// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Panels;

namespace CMiX.UI.Converters
{
    // The place of a control in a block of joined controls: its place in its row and the place of its row in the column.
    internal static class ControlPositionRules
    {
        public static bool IsFirstOfRow(ControlPosition position) =>
            position is not (ControlPosition.None or ControlPosition.Right);

        public static bool IsLastOfRow(ControlPosition position) =>
            position is not (ControlPosition.None or ControlPosition.Left);

        public static bool IsFirstOfColumn(ControlPosition position, ControlPosition column) =>
            PlaceInColumn(position, column) is ControlPosition.Top or ControlPosition.All;

        public static bool IsLastOfColumn(ControlPosition position, ControlPosition column) =>
            PlaceInColumn(position, column) is ControlPosition.Bottom or ControlPosition.All;

        // Only the outer corners of a block are round. A control that is not stitched is alone in its column.
        public static CornerRadius CornersOf(ControlPosition position, bool stitched, ControlPosition column, double radius)
        {
            var placeOfRow = ControlPosition.All;
            if (stitched)
                placeOfRow = column;

            var top = IsFirstOfColumn(position, placeOfRow);
            var bottom = IsLastOfColumn(position, placeOfRow);
            var left = IsFirstOfRow(position);
            var right = IsLastOfRow(position);
            return new CornerRadius(
                top && left ? radius : 0,
                top && right ? radius : 0,
                bottom && right ? radius : 0,
                bottom && left ? radius : 0);
        }

        // A stitched control keeps its right and bottom edges, the left edge when it is first of its row and the top edge when it is first of its column.
        public static Thickness EdgesOf(ControlPosition position, bool stitched, ControlPosition column, double line)
        {
            if (!stitched)
                return new Thickness(line);

            var left = IsFirstOfRow(position) ? line : 0;
            var top = IsFirstOfColumn(position, column) ? line : 0;
            return new Thickness(left, top, line, line);
        }

        // A control of a row takes the place of its row. A control with a vertical position or All has its own place.
        private static ControlPosition PlaceInColumn(ControlPosition position, ControlPosition column)
        {
            if (position is ControlPosition.Left or ControlPosition.None or ControlPosition.Right)
                return column;
            return position;
        }
    }
}
