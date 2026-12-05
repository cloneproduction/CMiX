// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Menus
{
    // The icon of a menu entry. The theme of the entry gives it the size of the menu icons.
    public static class MenuItemIcon
    {
        public static MenuItem Set(MenuItem entry, string iconKey)
        {
            entry.Icon = new AppIcon { IconKey = iconKey };
            return entry;
        }
    }
}
