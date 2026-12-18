// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Menus
{
    // The rules of a right click inside a host that opens its own menu.
    public static class RightClickRules
    {
        // True when a text box or a control with a menu holds the part below the host. That control keeps the right click.
        public static bool IsKeptBelow(Visual part, Control host)
        {
            if (!VisualContainment.Contains(host, part))
            {
                return false;
            }

            for (var at = part; at != null && at != host; at = at.GetVisualParent())
            {
                if (at is TextBox || HasMenu(at))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasMenu(Visual visual)
        {
            if (visual is not Control control)
            {
                return false;
            }

            return control.ContextMenu != null || ContextMenuOpener.HasMenu(control);
        }
    }
}
