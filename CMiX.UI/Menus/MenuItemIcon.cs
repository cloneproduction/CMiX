// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Menus
{
    // The icon of a menu row. The theme of the row gives it the size of the menu icons.
    public static class MenuItemIcon
    {
        public static MenuItem Set(MenuItem row, string iconKey)
        {
            row.Icon = new AppIcon { IconKey = iconKey };
            return row;
        }
    }
}
