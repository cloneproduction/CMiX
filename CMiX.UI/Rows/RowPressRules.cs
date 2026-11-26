// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Rows
{
    // What a click, a double click and a drag do on each part of the header of a row. The second click of a double click is a normal click, except on the name.
    public static class RowPressRules
    {
        public static bool ClickSelects(RowHeaderPart part) => part == RowHeaderPart.Name || part == RowHeaderPart.Empty;

        // A row with nothing to open ignores this.
        public static bool ClickOpensAndCloses(RowHeaderPart part) =>
            part == RowHeaderPart.Disclosure || part == RowHeaderPart.KindIcon || part == RowHeaderPart.Empty;

        public static bool DoubleClickRenames(RowHeaderPart part) => part == RowHeaderPart.Name;

        // The drag moves the item after the threshold.
        public static bool DragMoves(RowHeaderPart part) => part == RowHeaderPart.Name || part == RowHeaderPart.Empty;
    }
}
