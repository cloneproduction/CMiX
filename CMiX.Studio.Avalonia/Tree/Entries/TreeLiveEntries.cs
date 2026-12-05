// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // The entries of one live snapshot by key, by node and the first node of each model, made once for a drag.
    public sealed class TreeLiveEntries
    {
        private readonly IReadOnlyDictionary<object, TreeNode> nodesByModel;
        private readonly IReadOnlyDictionary<TreeNode, TreeEntry> entriesByNode;

        private TreeLiveEntries(IReadOnlyDictionary<TreeEntryKey, TreeEntry> byKey,
            IReadOnlyDictionary<object, TreeNode> nodesByModel, IReadOnlyDictionary<TreeNode, TreeEntry> entriesByNode)
        {
            ByKey = byKey;
            this.nodesByModel = nodesByModel;
            this.entriesByNode = entriesByNode;
        }

        public IReadOnlyDictionary<TreeEntryKey, TreeEntry> ByKey { get; }

        public static TreeLiveEntries Of(TreeSnapshot snapshot)
        {
            var byKey = new Dictionary<TreeEntryKey, TreeEntry>();
            var nodesByModel = new Dictionary<object, TreeNode>(ReferenceEqualityComparer.Instance);
            var entriesByNode = new Dictionary<TreeNode, TreeEntry>();
            foreach (var entry in snapshot.AllEntries())
            {
                byKey.Add(entry.Key, entry);
                if (entry.Node is { } node)
                {
                    nodesByModel.TryAdd(entry.Key.Model, node);
                    entriesByNode.Add(node, entry);
                }
            }

            return new TreeLiveEntries(byKey, nodesByModel, entriesByNode);
        }

        public TreeNode? NodeOf(object model) => nodesByModel.GetValueOrDefault(model);

        public TreeEntry? EntryOf(TreeNode node) => entriesByNode.GetValueOrDefault(node);
    }
}
