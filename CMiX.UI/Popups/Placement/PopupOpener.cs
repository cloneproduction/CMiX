// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace CMiX.UI.Popups.Placement
{
    // The control that opened the popup that holds a part.
    public static class PopupOpener
    {
        // The host of a popup has the Popup as its parent. The opener is the target of the popup. A popup with no target opens at its
        // first logical ancestor that is a control, as Avalonia Popup does. Gives null when the part is not in a popup.
        public static Control? Of(Visual? part)
        {
            var host = part?.GetSelfAndVisualAncestors().OfType<IPopupHost>().FirstOrDefault() as StyledElement;
            if (host?.Parent is not Popup popup)
                return null;

            return popup.PlacementTarget ?? popup.FindLogicalAncestorOfType<Control>();
        }
    }
}
