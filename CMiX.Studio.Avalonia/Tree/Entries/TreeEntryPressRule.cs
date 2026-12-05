// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Entries;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    public static class TreeEntryPressRule
    {
        // The icon and the chevron of a card never change the selection. Ctrl wins over Shift.
        public static TreeEntryPressAction ActionOf(TreeEntryPressKeys keys, EntryPart part)
        {
            if (!EntryPressRules.ClickSelects(part))
            {
                if (keys.IsControlDown)
                    return TreeEntryPressAction.Stop;

                return TreeEntryPressAction.PassOn;
            }

            if (keys.IsControlDown)
                return TreeEntryPressAction.AddOrRemove;

            if (keys.IsShiftDown)
                return TreeEntryPressAction.SelectRange;

            return TreeEntryPressAction.Select;
        }
    }
}
