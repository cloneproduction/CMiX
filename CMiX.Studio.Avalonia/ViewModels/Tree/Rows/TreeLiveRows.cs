// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Move;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Rows
{
    // The rows of one live snapshot by key, by node and the first node of each model, made once for a drag.
    public sealed class TreeLiveRows
    {
        private readonly IReadOnlyDictionary<object, TreeNode> nodesByModel;
        private readonly IReadOnlyDictionary<TreeNode, TreeRow> rowsByNode;

        private TreeLiveRows(IReadOnlyDictionary<ListTreeRowKey, TreeRow> byKey,
            IReadOnlyDictionary<object, TreeNode> nodesByModel, IReadOnlyDictionary<TreeNode, TreeRow> rowsByNode)
        {
            ByKey = byKey;
            this.nodesByModel = nodesByModel;
            this.rowsByNode = rowsByNode;
        }

        public IReadOnlyDictionary<ListTreeRowKey, TreeRow> ByKey { get; }

        public static TreeLiveRows Of(TreeSnapshot snapshot)
        {
            var byKey = new Dictionary<ListTreeRowKey, TreeRow>();
            var nodesByModel = new Dictionary<object, TreeNode>(ReferenceEqualityComparer.Instance);
            var rowsByNode = new Dictionary<TreeNode, TreeRow>();
            foreach (var row in snapshot.AllRows())
            {
                byKey.Add(row.Key, row);
                if (row.Node is { } node)
                {
                    nodesByModel.TryAdd(row.Key.Model, node);
                    rowsByNode.Add(node, row);
                }
            }

            return new TreeLiveRows(byKey, nodesByModel, rowsByNode);
        }

        public TreeNode? NodeOf(object model) => nodesByModel.GetValueOrDefault(model);

        public TreeRow? RowOf(TreeNode node) => rowsByNode.GetValueOrDefault(node);
    }
}
