// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree;

public sealed class TreeViewSet : IEntryCloser
{
    private readonly List<TreeViewHooks> views = [];

    public void Attach(TreeViewHooks view)
    {
        if (!views.Contains(view))
            views.Add(view);
    }

    public void Detach(TreeViewHooks view) => views.Remove(view);

    // Focus in the entries, else focus in the side panel, else the pointer, else the first view.
    public TreeViewHooks? ActiveView() =>
        views.Find(view => view.IsTreeFocused()) ?? views.Find(view => view.IsPanelFocused())
        ?? PointedView() ?? (views.Count > 0 ? views[0] : null);

    private TreeViewHooks? PointedView() => views.Find(view => view.IsPointerOverTree());

    public bool IsActiveView(TreeViewHooks view) => ReferenceEquals(ActiveView(), view);

    // Null when no view is attached, or when the active view gives no shown entries.
    public IReadOnlyList<TreeEntry>? ShownEntriesOfActiveView() => ActiveView()?.ShownEntries?.Invoke();

    public bool IsPointerOverTree() => views.Exists(view => view.IsPointerOverTree());

    public bool IsTreeFocused() => views.Exists(view => view.IsTreeFocused());

    public bool IsTextBoxFocused() => views.Exists(view => view.IsTextBoxFocused());

    public bool IsFocusInOtherPanel() => views.Count > 0 && views.TrueForAll(view => view.IsFocusInOtherPanel());

    public bool AllowsTreeKey() =>
        !IsTextBoxFocused() && (IsTreeFocused() || IsPointerOverTree() && !IsFocusInOtherPanel());

    // The add key has one case more: the pointer is over the tree and another panel has the focus. No mode and no popup runs then.
    public bool AllowsAddKey() =>
        AllowsTreeKey() || !IsTextBoxFocused() && PointedView() is { } pointed && !pointed.IsInModeOrPopup();

    // The Add menu opens in the view under the pointer, else in the active view.
    public void AddAtTarget() => (PointedView() ?? ActiveView())?.AddAtTarget();

    public void ToggleDragEntry()
    {
        foreach (var view in views.ToArray())
            view.ToggleDragEntry();
    }

    public void CancelDrag()
    {
        foreach (var view in views.ToArray())
            view.CancelDrag();
    }

    public void CloseEntriesInView(TreeNode? anchor, Func<IReadOnlyList<TreeNode>> close)
    {
        if (ActiveView() is { } view)
            view.CloseEntriesInView(anchor, close);
        else
            close();
    }
}
