// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Rows
{
    // What a click, a double click and a drag do on each part of the header of a row. A double click on the name renames.
    public static class RowPressRules
    {
        public static bool ClickSelects(RowPart part) => part == RowPart.Name || part == RowPart.Empty;

        // A row with nothing to open ignores this.
        public static bool ClickOpensAndCloses(RowPart part) => part == RowPart.Disclosure;

        // A row with nothing to open ignores this.
        public static bool DoubleClickOpensAndCloses(RowPart part) => part == RowPart.KindIcon || part == RowPart.Empty;

        // The drag moves the item after the threshold.
        public static bool DragMoves(RowPart part) => ClickSelects(part);
    }
}
