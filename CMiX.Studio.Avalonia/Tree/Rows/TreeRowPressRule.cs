// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Entries;

namespace CMiX.Studio.Avalonia.Tree.Rows
{
    public static class TreeRowPressRule
    {
        // The icon and the chevron of a card never change the selection. Ctrl wins over Shift.
        public static TreeRowPressAction ActionOf(TreeRowPressKeys keys, EntryPart part)
        {
            if (!EntryPressRules.ClickSelects(part))
            {
                if (keys.IsControlDown)
                    return TreeRowPressAction.Stop;

                return TreeRowPressAction.PassOn;
            }

            if (keys.IsControlDown)
                return TreeRowPressAction.AddOrRemove;

            if (keys.IsShiftDown)
                return TreeRowPressAction.SelectRange;

            return TreeRowPressAction.Select;
        }
    }
}
