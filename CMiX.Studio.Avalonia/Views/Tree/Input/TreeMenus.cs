// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Managers;
using CMiX.UI.Menus;
using CMiX.UI.Popups;

namespace CMiX.Studio.Avalonia.Views
{
    // The menus of the tree: a right click, the Menu key, W and Shift+A.
    internal sealed class TreeMenus : TreeBehavior
    {
        private ProjectTree? tree;

        private Control Host => Context.Scroller;

        private AddPanel AddPanel => Context.AddPanel;

        private TreeRowReveal Reveal => Part<TreeRowReveal>();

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

        // With no target, or a target row that is not shown, the panel opens under the pointer.
        public void OpenAddAtTarget(ProjectTree target)
        {
            var point = target.TargetNode is { } node && Reveal.ShownRowOf(node) is { } row ? TreeRowAnchor.CenterOf(row, Host) : null;
            AddPanel.OpenAtPoint(Host, point ?? Part<TreeLastPointer>().Last, target.GetAddGroups(target.TargetNode), AddPanel.Title);
        }

        // A target row that is not shown opens no menu.
        public void OpenMenuAtTarget(ProjectTree target)
        {
            if (target.TargetNode is not { } node)
                OpenMenu(null, CursorPoint.OfPointer(Part<TreeLastPointer>().Last, Host));
            else if (Reveal.ShownRowOf(node) is { } row)
                OpenMenu(row, PointWithoutPointer(row));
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
                if (RowTree.Of(e.Source)?.DataContext is TreeNode node && tree != null)
                    tree.CursorNode = node;

                if (OpenMenu(RowTree.Of(e.Source), CursorPoint.Of(e, Host, null)))
                    e.Handled = true;
                return;
            }

            var row = RowTree.Of(e.Source) ?? (tree?.TargetNode is { } target ? Reveal.ShownRowOf(target) : null);
            if (OpenMenu(row, PointWithoutPointer(row)))
                e.Handled = true;
        }

        // No row opens the menu of the project.
        private bool OpenMenu(RowTree? row, Point point)
        {
            if (PrepareMenu(row) is not { } menu)
                return false;

            ContextMenuTitled.OpenUnderCursor(menu, Host, point);
            return true;
        }

        // A key opens the menu on the middle of the row, else on the focused control.
        private Point PointWithoutPointer(RowTree? row)
        {
            if (row != null && TopLevel.GetTopLevel(Host) is { } window && TreeRowAnchor.CenterOf(row, window) is { } middle)
                return middle;

            return CursorPoint.OfFocus(Host, null);
        }

        private ContextMenu? PrepareMenu(RowTree? row)
        {
            Host.ContextMenu?.Close();

            var menu = row?.DataContext is TreeNode node && tree != null ? CreateMenu(row, node, tree)
                : row == null && tree != null ? CreateSpaceMenu(tree)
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
            PrefabRowMenu.Create(Host, RowMenuKind.Group, () => null, Array.Empty<RowMenuAdd>(), () => "Project",
                addRow: new AddMenuRow(AddPanel, () => project.GetAddGroups(null)),
                gestureOf: command => project.Shortcuts[command]);

        private ContextMenu CreateMenu(RowTree row, TreeNode node, ProjectTree project)
        {
            return PrefabRowMenu.Create(
                row,
                TreeMenuKind.Of(node),
                () => node.Owner != null && node.Item != null ? (node.Owner, node.Item) : null,
                Array.Empty<RowMenuAdd>(),
                () => node.Header,
                addRow: new AddMenuRow(AddPanel, () => project.GetAddGroups(node)),
                gestureOf: command => project.Shortcuts[command]);
        }
    }
}
