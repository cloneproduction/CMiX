// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using CMiX.UI.Popups;

namespace CMiX.UI.Menus
{
    // Builds a context menu in the look of the app: the title of the owner above the rows (see PopupTitle).
    // The menu shows no title row while the title is empty.
    // The menu opens with the row that the user used last in the menus of its key under the pointer, as in Blender (see MenuAnchor).
    // Before the first use it opens on the default row, else on the first row.
    // The title and the anchor are read each time the menu opens, because both can change after the menu is built.
    public sealed class ContextMenuTitled
    {
        // A MenuItem with this header shows as a line.
        public const string LineHeader = "-";

        // Raised on the owner each time the menu opens. The rows that the handlers add go at the end of the menu until the next opening.
        public static readonly RoutedEvent<MenuRowsRequestedEventArgs> RowsRequestedEvent =
            RoutedEvent.Register<ContextMenuTitled, MenuRowsRequestedEventArgs>("RowsRequested", RoutingStrategies.Bubble);

        private readonly Control owner;
        private readonly string menuKey;
        private readonly Func<string> title;
        private readonly string? defaultAnchorId;
        private readonly AvaloniaList<object> items = new();
        private readonly List<MenuItem> actionRows = new();
        private readonly List<MenuItem> requestedRows = new();

        // The menus with the same key share the row used last, such as "value" for every value editor.
        // The title is a function, so a rename of the owner shows in the next menu.
        public ContextMenuTitled(Control owner, string menuKey, Func<string> title, string? defaultAnchorId = null)
        {
            this.owner = owner;
            this.menuKey = menuKey;
            this.title = title;
            this.defaultAnchorId = defaultAnchorId;
        }

        // Adds a row that can open under the pointer. The id has a prefix for its menu, such as "value.copy".
        // A click on the row is remembered by the window, unless the row replaces data. A row with a command marks its click as handled
        // when it runs the command, so the handler also takes handled clicks.
        public MenuItem Action(string id, MenuItem row)
        {
            MenuAnchor.SetId(row, id);
            row.AddHandler(MenuItem.ClickEvent, (_, _) =>
            {
                if (!MenuAnchor.GetReplacesData(row) && TopLevel.GetTopLevel(owner) is { } window)
                    MenuAnchor.SetLastUsed(window, menuKey, id);
            }, RoutingStrategies.Bubble, handledEventsToo: true);
            actionRows.Add(row);
            items.Add(row);
            return row;
        }

        public MenuItem Action(string id, string header, Action onClick)
        {
            var row = Action(id, new MenuItem { Header = header });
            row.Click += (_, _) => onClick();
            return row;
        }

        // A thin line between two groups of rows.
        public void Line() => items.Add(new MenuItem { Header = LineHeader });

        public ContextMenu Build()
        {
            var menu = new ContextMenu { ItemsSource = items };

            // The current row, if this menu has one. Else the row with the id used last, if this menu has it. Else the default row.
            // Else the first row. A row that replaces data is never the anchor.
            void MarkAnchor()
            {
                var last = TopLevel.GetTopLevel(owner) is { } window ? MenuAnchor.GetLastUsed(window, menuKey) : null;
                var candidates = actionRows.Where(row => !MenuAnchor.GetReplacesData(row)).ToList();
                var anchor = candidates.FirstOrDefault(MenuAnchor.GetIsCurrent)
                             ?? candidates.FirstOrDefault(row => MenuAnchor.GetId(row) == last)
                             ?? candidates.FirstOrDefault(row => MenuAnchor.GetId(row) == defaultAnchorId)
                             ?? candidates.FirstOrDefault();
                foreach (var row in actionRows)
                    MenuAnchor.SetIsAnchor(row, row == anchor);
            }

            PopupTitle.SetText(menu, title());
            MarkAnchor();

            // Open raises no Opening, so the menu does this work when IsOpen changes.
            menu.PropertyChanged += (_, e) =>
            {
                if (e.Property == MenuBase.IsOpenProperty && menu.IsOpen)
                {
                    PopupTitle.SetText(menu, title());
                    MarkAnchor();
                    RequestRows();
                }
            };
            if (owner.TryFindResource("ContextMenuDefault", out var theme) && theme is ControlTheme controlTheme)
                menu.Theme = controlTheme;

            return menu;
        }

        // The rows of the opening before go first.
        private void RequestRows()
        {
            foreach (var row in requestedRows)
            {
                items.Remove(row);
            }

            requestedRows.Clear();
            var args = new MenuRowsRequestedEventArgs(RowsRequestedEvent);
            owner.RaiseEvent(args);
            requestedRows.AddRange(args.Rows);
            items.AddRange(args.Rows);
        }
    }
}
