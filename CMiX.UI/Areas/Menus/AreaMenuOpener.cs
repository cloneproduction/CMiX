// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Areas.Menus
{
    // Opens the Area menu at a right click on a host or an edge.
    internal sealed class AreaMenuOpener
    {
        private ContextMenu? menu;
        private Control? owner;

        // The open Area menu of the host or the edge, or null.
        public ContextMenu? OpenMenuOf(Control control)
        {
            if (control == owner && menu?.IsOpen == true)
            {
                return menu;
            }

            return null;
        }

        public void Attach(Control control, Func<List<MenuAction?>> entries) =>
            control.AddHandler(Control.ContextRequestedEvent, (_, e) => Open(control, entries, e));

        // A menu of a control inside the host gets a line and the entry Area, each time it opens.
        public void AttachToMenusIn(Control host, Func<List<MenuAction?>> entries) =>
            host.AddHandler(ContextMenuTitled.EntriesRequestedEvent, (_, e) => AddAreaEntry(host, entries, e));

        // Only a right click that no content handles comes here. A popup and the parts of RightClickRules keep their right click.
        private void Open(Control control, Func<List<MenuAction?>> entries, ContextRequestedEventArgs e)
        {
            if (ContextMenuGuard.FromPopup(control, e) || (e.Source is Visual source && RightClickRules.IsKeptBelow(source, control)))
            {
                return;
            }

            menu?.Close();
            owner = control;
            menu = MenuArea.Build(control, entries());
            ContextMenuTitled.OpenUnderCursor(menu, control, CursorPoint.Of(e, control, control));
            e.Handled = true;
        }

        private static void AddAreaEntry(Control host, Func<List<MenuAction?>> entries, MenuEntriesRequestedEventArgs e)
        {
            if (e.Source == host)
            {
                return;
            }

            var submenu = new List<MenuItem>();
            foreach (var action in entries())
            {
                if (action == null)
                    submenu.Add(new MenuItem { Header = ContextMenuTitled.LineHeader });
                else
                    submenu.Add(ContextMenuTitled.EntryOf(action));
            }

            var entry = new MenuItem { Header = MenuArea.Title, ItemsSource = submenu };
            MenuAnchor.SetId(entry, MenuArea.EntryId);
            e.AddLine();
            e.Add(entry);
            e.Handled = true;
        }
    }
}
