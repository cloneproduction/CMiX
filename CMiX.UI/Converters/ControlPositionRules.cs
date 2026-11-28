// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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

        // A control of a row takes the place of its row. A control with a vertical position or All has its own place.
        private static ControlPosition PlaceInColumn(ControlPosition position, ControlPosition column)
        {
            if (position is ControlPosition.Left or ControlPosition.None or ControlPosition.Right)
                return column;
            return position;
        }
    }
}
