// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drag;

// The entries of one live snapshot by key, by node and the first node of each model, made once for a drag.
public sealed class TreeLiveEntries
{
    private readonly IReadOnlyDictionary<object, TreeNode> nodesByModel;
    private readonly IReadOnlyDictionary<TreeNode, TreeEntry> entriesByNode;

    private TreeLiveEntries(TreeEntryKey rootKey, IReadOnlyDictionary<TreeEntryKey, TreeEntry> byKey,
        IReadOnlyDictionary<object, TreeNode> nodesByModel, IReadOnlyDictionary<TreeNode, TreeEntry> entriesByNode)
    {
        RootKey = rootKey;
        ByKey = byKey;
        this.nodesByModel = nodesByModel;
        this.entriesByNode = entriesByNode;
    }

    public IReadOnlyDictionary<TreeEntryKey, TreeEntry> ByKey { get; }

    // The key of the root entry: the holder of the top entries.
    public TreeEntryKey RootKey { get; }

    public static TreeLiveEntries Of(TreeSnapshot snapshot)
    {
        var byKey = new Dictionary<TreeEntryKey, TreeEntry>();
        var nodesByModel = new Dictionary<object, TreeNode>(ReferenceEqualityComparer.Instance);
        var entriesByNode = new Dictionary<TreeNode, TreeEntry>();

        // The root entry is the holder of a drop at the top. It has no node of the tree view.
        byKey.Add(snapshot.Root.Key, snapshot.Root);
        foreach (var entry in snapshot.AllEntries())
        {
            byKey.Add(entry.Key, entry);
            if (entry.Node is { } node)
            {
                nodesByModel.TryAdd(entry.Key.Model, node);
                entriesByNode.Add(node, entry);
            }
        }

        return new TreeLiveEntries(snapshot.Root.Key, byKey, nodesByModel, entriesByNode);
    }

    public TreeNode? NodeOf(object model) => nodesByModel.GetValueOrDefault(model);

    public TreeEntry? EntryOf(TreeNode node) => entriesByNode.GetValueOrDefault(node);
}
