// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // The arrow keys of the tree. They move the cursor of ProjectTree, but only over the entries that the tree shows.
    public sealed class TreeCursor
    {
        private readonly ProjectTree tree;
        private readonly Func<IReadOnlyList<TreeEntry>> shownEntries;

        // With no view, the shown entries come from a snapshot of the tree.
        public TreeCursor(ProjectTree tree)
            : this(tree, () => TreeSnapshot.Of(tree.Roots).VisibleEntries())
        {
        }

        // The view gives its shown entries, so a key builds no snapshot.
        public TreeCursor(ProjectTree tree, Func<IReadOnlyList<TreeEntry>> shownEntries)
        {
            this.tree = tree;
            this.shownEntries = shownEntries;
        }

        public void Move(int entries)
        {
            var nodes = ShownNodes();
            if (nodes.Count == 0)
                return;

            var index = tree.CursorNode == null ? -1 : TreeWalk.IndexOf(nodes, tree.CursorNode);
            var next = index < 0 ? (entries >= 0 ? 0 : nodes.Count - 1) : Math.Clamp(index + entries, 0, nodes.Count - 1);
            tree.CursorNode = nodes[next];
        }

        public void MoveToFirst()
        {
            var nodes = ShownNodes();
            if (nodes.Count > 0)
                tree.CursorNode = nodes[0];
        }

        public void MoveToLast()
        {
            var nodes = ShownNodes();
            if (nodes.Count > 0)
                tree.CursorNode = nodes[^1];
        }

        public void MoveOut()
        {
            if (tree.CursorNode is not { } node)
                return;

            if (node.IsExpanded && ShownChildrenOf(node).Count > 0)
                node.IsExpanded = false;
            else if (node.Parent is { Parent: not null } parent)
                tree.CursorNode = parent;
        }

        public void MoveIn()
        {
            if (tree.CursorNode is not { } node || ShownChildrenOf(node) is not { Count: > 0 } children)
                return;

            if (!node.IsExpanded)
                node.IsExpanded = true;
            else
                tree.CursorNode = children[0];
        }

        // An entry with no shown entry under it is a leaf of the tree, so Right opens the Add panel there.
        public bool IsCursorOnLeaf() => tree.CursorNode is { } node && ShownChildrenOf(node).Count == 0;

        private IReadOnlyList<TreeNode> ShownNodes() => shownEntries().Select(entry => entry.Node).OfType<TreeNode>().ToArray();

        // A cursor entry under a closed card is not shown, so its entry comes from a snapshot.
        private IReadOnlyList<TreeNode> ShownChildrenOf(TreeNode node)
        {
            var entry = shownEntries().FirstOrDefault(shown => ReferenceEquals(shown.Node, node)) ?? TreeSnapshot.Of(tree.Roots).EntryOf(node);
            return entry?.Children.Select(child => child.Node).OfType<TreeNode>().ToArray() ?? Array.Empty<TreeNode>();
        }
    }
}
