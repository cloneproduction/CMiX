// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// Raises Changed when an entry comes, goes, moves, a card opens or closes or a search mark changes, and HiddenChanged when an entry is hidden or shown. Call Watch again after a change.
public sealed class TreeNodeWatch
{
    private readonly List<TreeNode> watchedNodes = [];
    private readonly List<INotifyCollectionChanged> watchedLists = [];

    public event EventHandler? Changed;

    // The entries under the entry get a new IsUnderHiddenParent at the same time.
    public event EventHandler? HiddenChanged;

    public void Watch(IEnumerable<TreeNode> roots)
    {
        Unwatch();
        WatchList(roots);
    }

    public void Unwatch()
    {
        foreach (var node in watchedNodes)
        {
            node.PropertyChanged -= OnNodeChanged;
            node.Search.PropertyChanged -= OnSearchChanged;
            node.Visibility.PropertyChanged -= OnVisibilityChanged;
        }

        foreach (var list in watchedLists)
            list.CollectionChanged -= OnListChanged;

        watchedNodes.Clear();
        watchedLists.Clear();
    }

    private void WatchList(IEnumerable<TreeNode> nodes)
    {
        if (nodes is INotifyCollectionChanged list)
        {
            list.CollectionChanged += OnListChanged;
            watchedLists.Add(list);
        }

        foreach (var node in nodes)
        {
            node.PropertyChanged += OnNodeChanged;
            node.Search.PropertyChanged += OnSearchChanged;
            node.Visibility.PropertyChanged += OnVisibilityChanged;
            watchedNodes.Add(node);
            WatchList(node.Children);
        }
    }

    private void OnNodeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TreeNode.IsExpanded))
            Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnSearchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TreeNodeSearch.IsSearchMatch) or nameof(TreeNodeSearch.HasSearchMatchBelow))
            Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnVisibilityChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TreeNodeVisibility.IsHidden) or nameof(TreeNodeVisibility.IsMutedBySolo))
            HiddenChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        Changed?.Invoke(this, EventArgs.Empty);
}
