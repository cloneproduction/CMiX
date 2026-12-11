// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views.Tree.Input
{
    // The menus of the tree: a right click, the Menu key, W and Shift+A.
    internal sealed class TreeMenus : TreeBehavior
    {
        private ProjectTree? tree;

        private Control Host => Context.Scroller;

        private PanelAdd PanelAdd => Context.PanelAdd;

        private TreeEntryReveal Reveal => Part<TreeEntryReveal>();

        protected override void OnWatch(ProjectTree attached)
        {
            tree = attached;
            Host.AddHandler(Control.ContextRequestedEvent, OnContextRequested, RoutingStrategies.Bubble);
        }

        // A set menu adds its own handler, so the menu goes too, and the handler of the next watch runs first.
        protected override void OnUnwatch()
        {
            var host = Host;
            host.RemoveHandler(Control.ContextRequestedEvent, OnContextRequested);
            host.ContextMenu?.Close();
            host.ContextMenu = null;
            tree = null;
        }

        // The panel puts its anchor entry on the point: the add picked last, else the search field.
        public void OpenAddAtTarget(ProjectTree target)
        {
            EntryTree? entry = null;
            if (target.TargetNode is { } node)
                entry = Reveal.ShownEntryOf(node);

            var anchor = PopupAnchor.Point(ShortcutPoint(entry), null, Host);
            PanelAdd.Open(PopupPlace.UnderCursor, anchor, target.GetAddGroups(target.TargetNode), new PanelAddOptions(PanelAdd.Title));
        }

        // A target entry that is not shown opens no menu.
        public void OpenMenuAtTarget(ProjectTree target)
        {
            if (target.TargetNode is not { } node)
                OpenMenu(null, ShortcutPoint(null));
            else if (Reveal.ShownEntryOf(node) is { } entry)
                OpenMenu(entry, ShortcutPoint(entry));
        }

        // A shortcut opens at the pointer while the pointer is over the tree, else on the target entry.
        private Point ShortcutPoint(EntryTree? targetEntry)
        {
            var pointer = Part<TreeLastPointer>();
            if (pointer.IsOverTree)
                return CursorPoint.OfPointer(pointer.Last, Host);

            return PointWithoutPointer(targetEntry);
        }

        // A menu set during the event does not open on that event, so it opens here.
        private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
        {
            if (Part<TreeGrab>().IsGrabbing)
            {
                e.Handled = true;
                return;
            }

            if (e.TryGetPosition(Host, out _))
            {
                if (EntryTree.Of(e.Source)?.DataContext is TreeNode node && tree != null)
                    tree.CursorNode = node;

                if (OpenMenu(EntryTree.Of(e.Source), CursorPoint.Of(e, Host, null)))
                    e.Handled = true;
                return;
            }

            var entry = EntryTree.Of(e.Source) ?? (tree?.TargetNode is { } target ? Reveal.ShownEntryOf(target) : null);
            if (OpenMenu(entry, PointWithoutPointer(entry)))
                e.Handled = true;
        }

        // No entry opens the menu of the project.
        private bool OpenMenu(EntryTree? entry, Point point)
        {
            if (PrepareMenu(entry) is not { } menu)
                return false;

            ContextMenuTitled.OpenUnderCursor(menu, Host, point);
            return true;
        }

        // A key opens the menu on the middle of the entry, else on the focused control.
        private Point PointWithoutPointer(EntryTree? entry)
        {
            if (entry != null && TopLevel.GetTopLevel(Host) is { } window && TreeEntryAnchor.CenterOf(entry, window) is { } middle)
                return middle;

            return CursorPoint.OfFocus(Host, null);
        }

        private ContextMenu? PrepareMenu(EntryTree? entry)
        {
            Host.ContextMenu?.Close();

            var menu = entry?.DataContext is TreeNode node && tree != null ? CreateMenu(entry, node, tree)
                : entry == null && tree != null ? CreateSpaceMenu(tree)
                : null;
            Host.ContextMenu = menu;
            if (menu == null)
                return null;

            menu.Opened += OnMenuOpenedOrClosed;
            menu.Closed += OnMenuOpenedOrClosed;
            return menu;
        }

        private void OnMenuOpenedOrClosed(object? sender, RoutedEventArgs e) => Part<TreeHints>().Update();

        private ContextMenu CreateSpaceMenu(ProjectTree project) =>
            ContextMenuPrefab.Create(Host, EntryMenuKind.Group, () => null, Array.Empty<MenuItemAdd>(), () => "Project",
                addPanel: new MenuItemAddPanel(PanelAdd, () => project.GetAddGroups(null), Primary: true),
                gestureOf: command => project.Shortcuts[command]);

        private ContextMenu CreateMenu(EntryTree entry, TreeNode node, ProjectTree project)
        {
            return ContextMenuPrefab.Create(
                entry,
                TreeMenuKind.Of(node),
                () => TargetPlace.Reached(node.Owner, node.Item),
                Array.Empty<MenuItemAdd>(),
                () => node.Header,
                addPanel: new MenuItemAddPanel(PanelAdd, () => project.GetAddGroups(node), Primary: true),
                gestureOf: command => project.Shortcuts[command]);
        }
    }
}
