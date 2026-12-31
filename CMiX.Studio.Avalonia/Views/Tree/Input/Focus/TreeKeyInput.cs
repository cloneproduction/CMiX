// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Focus;

// The keys of the tree that need the focus in its entries. The arrow keys move the cursor and select nothing.
// Tree.Open is not a KeyBinding: a KeyBinding also gets the held Enter that picked in a popup (see PopupHeldEnter).
internal sealed class TreeKeyInput : TreeBehavior
{
    private ProjectTree? tree;
    private TreeCursor? cursor;

    protected override void OnWatch(ProjectTree attached)
    {
        tree = attached;
        cursor = new TreeCursor(attached, Context.Entries.ShownEntries);
        Context.Scroller.AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    protected override void OnUnwatch()
    {
        Context.Scroller.RemoveHandler(InputElement.KeyDownEvent, OnKeyDownTunnel);
        tree = null;
        cursor = null;
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (tree is null || cursor is null || TreeFocus.IsInTextBox(e.Source))
            return;

        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && tree.Search.IsSearchActive && !tree.Drag.IsDragging)
        {
            tree.Search.ClearSearchText();
            e.Handled = true;
            return;
        }

        if (tree.Shortcuts[ShortcutCommands.TreeInspect] is { } inspectGesture && inspectGesture.Matches(e))
        {
            if (tree.ViewCommands.InspectCursorCommand.CanExecute(null))
                tree.ViewCommands.InspectCursorCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (tree.Shortcuts[ShortcutCommands.TreeOpen] is { } openGesture && openGesture.Matches(e) && tree.ViewCommands.OpenSelectedCommand.CanExecute(null))
        {
            tree.ViewCommands.OpenSelectedCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (!IsNavigationKey(e.Key))
            return;

        e.Handled = true;
        if (e.KeyModifiers != KeyModifiers.None)
            return;

        MoveCursor(cursor, e.Key);
        if (tree.Selection.CursorNode is { } node)
            Part<TreeCursorFocus>().FocusEntryLater(node, DispatcherPriority.Loaded);
    }

    private static bool IsNavigationKey(Key key) =>
        key is Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End or Key.Left or Key.Right;

    private void MoveCursor(TreeCursor moving, Key key)
    {
        switch (key)
        {
            case Key.Up: moving.Move(-1); break;
            case Key.Down: moving.Move(1); break;
            case Key.PageUp: moving.Move(-EntriesInView()); break;
            case Key.PageDown: moving.Move(EntriesInView()); break;
            case Key.Home: moving.MoveToFirst(); break;
            case Key.End: moving.MoveToLast(); break;
            case Key.Left: moving.MoveOut(); break;
            case Key.Right: moving.MoveIn(); break;
        }
    }

    private int EntriesInView()
    {
        var entries = Context.Entries;
        var pitch = entries.Sizes.Pitch;
        return entries.FindAncestorOfType<ScrollViewer>() is { } scroller && pitch > 0 ? Math.Max(1, (int)(scroller.Viewport.Height / pitch)) : 1;
    }
}
