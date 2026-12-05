// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public static class TreeEntryOrder
    {
        public static TreeNode LastVisible(TreeNode node) =>
            node.IsExpanded && node.Children.Count > 0 ? LastVisible(node.Children[^1]) : node;

        // Its space below is the place of a drop before the node. Null for the first entry of the tree.
        public static TreeNode? EntryAbove(TreeNode node)
        {
            if (node.Parent == null)
                return null;

            var siblings = node.Parent.Children;
            var index = siblings.IndexOf(node);
            if (index > 0)
                return LastVisible(siblings[index - 1]);

            return node.Parent;
        }

        public static TreeNode? CompositionOf(TreeNode node) =>
            TreeWalk.ParentsOf(node).Prepend(node).FirstOrDefault(entry => entry.Item is Composition);
    }
}
