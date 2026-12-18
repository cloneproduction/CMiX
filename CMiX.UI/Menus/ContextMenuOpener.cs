// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Menus
{
    // Builds the context menu of a control at each request and opens it under the cursor.
    // The open menu stays in the ContextMenu of the control. A build that gives null leaves the request to the parents.
    public static class ContextMenuOpener
    {
        private static readonly AttachedProperty<Func<ContextMenu?>?> BuildProperty =
            AvaloniaProperty.RegisterAttached<Control, Func<ContextMenu?>?>("Build", typeof(ContextMenuOpener));

        // The bubble lets the menu of an inner control win. A handled request does not come here.
        static ContextMenuOpener()
        {
            Control.ContextRequestedEvent.AddClassHandler<Control>(OnContextRequested, RoutingStrategies.Bubble);
        }

        public static void Attach(Control owner, Func<ContextMenu?> build) => owner.SetValue(BuildProperty, build);

        // The opener set the ContextMenu of the owner, so it closes and clears it.
        public static void Detach(Control owner)
        {
            if (!HasMenu(owner))
                return;

            owner.ClearValue(BuildProperty);
            owner.ContextMenu?.Close();
            owner.ContextMenu = null;
        }

        public static bool HasMenu(Control owner) => owner.GetValue(BuildProperty) is not null;

        private static void OnContextRequested(Control owner, ContextRequestedEventArgs e)
        {
            if (owner.GetValue(BuildProperty) is not { } build || ContextMenuGuard.FromPopup(owner, e))
                return;

            owner.ContextMenu?.Close();
            if (build() is not { } menu)
                return;

            owner.ContextMenu = menu;
            ContextMenuTitled.OpenUnderCursor(menu, owner, CursorPoint.Of(e, owner, owner));
            e.Handled = true;
        }
    }
}
