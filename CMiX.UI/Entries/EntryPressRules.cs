// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Entries
{
    // What a click, a double click and a drag do on each part of the header of an entry. A double click on the name renames.
    // An entry with nothing to open ignores the rules that open and close.
    public static class EntryPressRules
    {
        public static bool ClickSelects(EntryPart part) => part == EntryPart.Name || part == EntryPart.Empty;

        public static bool ClickOpensAndCloses(EntryPart part) => part == EntryPart.Disclosure;

        public static bool DoubleClickOpensAndCloses(EntryPart part) => part == EntryPart.KindIcon || part == EntryPart.Empty;

        // The drag moves the item after the threshold.
        public static bool DragMoves(EntryPart part) => ClickSelects(part);
    }
}
