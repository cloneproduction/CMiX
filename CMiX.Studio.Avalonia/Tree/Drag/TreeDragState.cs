// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Drag;

// A drag of the tree: when it runs, and where it can go. The rules of the drag look are the rules of the drop itself.
public sealed class TreeDragState : ObservableObject
{
    private readonly TreeSearch search;
    private readonly Func<TreeNode> root;

    private readonly List<TreeNode> marked = [];

    private bool isDragging;

    // The root is made after the parts, so it is read later.
    public TreeDragState(TreeDropRules dropRules, TreeSearch search, Func<TreeNode> root)
    {
        DropRules = dropRules;
        this.search = search;
        this.root = root;
    }

    // Runs after every listener of PropertyChanged, so the commands refresh last.
    internal event Action? DraggingChanged;

    public bool IsDragging
    {
        get => isDragging;
        private set
        {
            if (SetProperty(ref isDragging, value))
                DraggingChanged?.Invoke();
        }
    }

    public TreeDropRules DropRules { get; }

    // Only the row of an item in a list moves. No drag starts in a search.
    public bool CanDrag(TreeNode node) => !search.IsSearchActive && node.Item is not null && node.Owner is not null;

    // The marker shows nothing at a place that the drop refuses.
    public bool CanDrop(TreeNode source, TreeNode target, DropPosition position) =>
        DropRules.CanDrop(source, target, position) && DropRules.RefusalOf(source, target, position) is null;

    public void BeginDrag(TreeNode source) => BeginDrag([source]);

    // A block of entries: an entry is lit only where every node of the block can go.
    public void BeginDrag(IReadOnlyList<TreeNode> sources)
    {
        IsDragging = true;
        MarkEntries(root(), sources);
    }

    public void EndDrag()
    {
        IsDragging = false;
        ClearEntries();
    }

    // The first blocked node gives the reason of an entry.
    private void MarkEntries(TreeNode top, IReadOnlyList<TreeNode> sources)
    {
        marked.Clear();
        MarkEntry(top, top, sources);
    }

    private void ClearEntries()
    {
        foreach (var node in marked)
            node.ClearDragLook();

        marked.Clear();
    }

    // Returns whether the entry or an entry under it takes the drop.
    private bool MarkEntry(TreeNode top, TreeNode node, IReadOnlyList<TreeNode> sources)
    {
        var below = false;
        foreach (var child in node.Children)
            below |= MarkEntry(top, child, sources);

        var isTarget = node != top
            && (sources.All(source => DropRules.IsInsideTarget(source, node)) || sources.All(source => DropRules.IsNeighbor(source, node)));
        var reason = node != top ? ReasonOf(node, sources) : null;

        node.ShowDragLook(new DragLook(below, reason));
        marked.Add(node);
        if (below || (isTarget && reason is null))
            return true;

        // The reason is the reason of a drop onto the entry. A place before or after it can still take the drop.
        return node != top && sources.All(source => IsLegalNeighbor(source, node));
    }

    private bool IsLegalNeighbor(TreeNode source, TreeNode node) =>
        CanDrop(source, node, DropPosition.Before) || CanDrop(source, node, DropPosition.After);

    private string? ReasonOf(TreeNode node, IReadOnlyList<TreeNode> sources)
    {
        foreach (var source in sources)
            if (DropRules.BlockReason(source, node) is { } reason)
                return reason;
        return null;
    }
}
