// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Menus
{
    // Builds a context menu in the look of the app: the title of the owner above the entries (see PopupTitle).
    // The menu shows no title row while the title is empty.
    // The menu opens with the entry that the user used last in the menus of its key under the pointer, as in Blender (see MenuAnchor).
    // Before the first use it opens on the default entry, else on the first entry. PopupAnchoring places it UnderCursor.
    // The title and the anchor are read each time the menu opens, because both can change after the menu is built.
    public sealed class ContextMenuTitled
    {
        // A MenuItem with this header shows as a line.
        public const string LineHeader = "-";

        // Raised on the owner each time the menu opens. The entries that the handlers add go at the end of the menu until the next opening.
        public static readonly RoutedEvent<MenuEntriesRequestedEventArgs> EntriesRequestedEvent =
            RoutedEvent.Register<ContextMenuTitled, MenuEntriesRequestedEventArgs>("EntriesRequested", RoutingStrategies.Bubble);

        // The builder of a menu, so a context request can place the menu.
        private static readonly AttachedProperty<ContextMenuTitled?> BuilderProperty =
            AvaloniaProperty.RegisterAttached<ContextMenu, ContextMenuTitled?>("Builder", typeof(ContextMenuTitled));

        private readonly Control owner;
        private readonly string menuKey;
        private readonly Func<string> title;
        private readonly string? defaultAnchorId;
        private readonly AvaloniaList<object> items = new();
        private readonly List<MenuItem> actionEntries = new();
        private readonly List<MenuItem> requestedEntries = new();

        // The tunnel runs before the menu of Avalonia opens on the bubble.
        static ContextMenuTitled()
        {
            Control.ContextRequestedEvent.AddClassHandler<Control>(OnContextRequested, RoutingStrategies.Tunnel);
        }

        // The menus with the same key share the entry used last, such as "value" for every value editor.
        // The title is a function, so a rename of the owner shows in the next menu.
        public ContextMenuTitled(Control owner, string menuKey, Func<string> title, string? defaultAnchorId = null)
        {
            this.owner = owner;
            this.menuKey = menuKey;
            this.title = title;
            this.defaultAnchorId = defaultAnchorId;
        }

        // Adds an entry that can open under the pointer. The id has a prefix for its menu, such as "value.copy".
        // A click on the entry is remembered by the window, unless the entry replaces data. An entry with a command marks its click as handled
        // when it runs the command, so the handler also takes handled clicks.
        public MenuItem Action(string id, MenuItem entry)
        {
            MenuAnchor.SetId(entry, id);
            entry.AddHandler(MenuItem.ClickEvent, (_, _) =>
            {
                if (!MenuAnchor.GetReplacesData(entry) && TopLevel.GetTopLevel(owner) is { } window)
                    MenuAnchor.SetLastUsed(window, menuKey, id);
            }, RoutingStrategies.Bubble, handledEventsToo: true);
            actionEntries.Add(entry);
            items.Add(entry);
            return entry;
        }

        public MenuItem Action(string id, string header, Action onClick)
        {
            var entry = Action(id, new MenuItem { Header = header });
            entry.Click += (_, _) => onClick();
            return entry;
        }

        // The click posts the run after the close of the menu, so the menu gives the focus back before the run. A greyed entry does not run.
        public MenuItem Add(MenuAction action)
        {
            var entry = Action(action.Id, new MenuItem { Header = action.Label, InputGesture = action.Gesture, IsEnabled = action.CanRun });
            if (action.Icon != null)
                MenuItemIcon.Set(entry, action.Icon);
            if (action.ReplacesData)
                MenuAnchor.SetReplacesData(entry, true);

            entry.Click += (_, _) =>
            {
                if (action.CanRun)
                    Dispatcher.UIThread.Post(action.Run, DispatcherPriority.Background);
            };
            return entry;
        }

        // A thin line between two groups of entries.
        public void Line() => items.Add(new MenuItem { Header = LineHeader });

        // An entry without an id is a line.
        public void Add(IEnumerable<MenuItem> entries)
        {
            foreach (var entry in entries)
            {
                if (MenuAnchor.GetId(entry) is { } id)
                    Action(id, entry);
                else
                    items.Add(entry);
            }
        }

        public ContextMenu Build()
        {
            var menu = new ContextMenu { ItemsSource = items };
            menu.SetValue(BuilderProperty, this);

            PopupTitle.SetText(menu, title());
            MarkAnchor();

            // Open raises no Opening, so the menu does this work when IsOpen changes.
            menu.PropertyChanged += (_, e) =>
            {
                if (e.Property == MenuBase.IsOpenProperty && menu.IsOpen)
                {
                    PopupTitle.SetText(menu, title());
                    MarkAnchor();
                    RequestEntries();
                }
            };

            return menu;
        }

        // Opens a menu of this class under the cursor. The point is in the coordinates of the window (see CursorPoint).
        // Call it when the menu is built in a handler of ContextRequested, because the request has passed the owner then.
        public static void OpenUnderCursor(ContextMenu menu, Control target, Point point)
        {
            if (menu.GetValue(BuilderProperty) is { } builder)
                builder.PlaceUnderCursor(menu, point, target);

            menu.Open(target);
        }

        // A context request places the menu of each control on its route before the menu opens.
        private static void OnContextRequested(Control control, ContextRequestedEventArgs e)
        {
            if (control.ContextMenu is { } menu && menu.GetValue(BuilderProperty) is { } builder)
                builder.PlaceUnderCursor(menu, CursorPoint.Of(e, control, control), control);
        }

        private void PlaceUnderCursor(ContextMenu menu, Point point, Control target) =>
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(point, MarkAnchor(), target));

        // The entry with the id used last, if this menu has it. Else the default entry. Else the first entry.
        // An entry that replaces data is never the anchor.
        private MenuItem? MarkAnchor()
        {
            var last = TopLevel.GetTopLevel(owner) is { } window ? MenuAnchor.GetLastUsed(window, menuKey) : null;
            var candidates = actionEntries.Where(entry => !MenuAnchor.GetReplacesData(entry)).ToList();
            var anchor = candidates.FirstOrDefault(entry => MenuAnchor.GetId(entry) == last)
                         ?? candidates.FirstOrDefault(entry => MenuAnchor.GetId(entry) == defaultAnchorId)
                         ?? candidates.FirstOrDefault();
            foreach (var entry in actionEntries)
                MenuAnchor.SetIsAnchor(entry, entry == anchor);

            return anchor;
        }

        // The entries of the opening before go first.
        private void RequestEntries()
        {
            foreach (var entry in requestedEntries)
            {
                items.Remove(entry);
            }

            requestedEntries.Clear();
            var args = new MenuEntriesRequestedEventArgs(EntriesRequestedEvent);
            owner.RaiseEvent(args);
            requestedEntries.AddRange(args.Entries);
            items.AddRange(args.Entries);
        }
    }
}
