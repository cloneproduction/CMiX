// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drag
{
    // The rules of the drag look are the rules of the drop itself.
    public sealed class TreeDragState
    {
        private readonly TreeDropRules dropRules;

        private readonly List<TreeNode> marked = new();

        public TreeDragState(TreeDropRules dropRules)
        {
            this.dropRules = dropRules;
        }

        // A group has a fixed place in its layer.
        public bool CanDrag(TreeNode node) => node.Item is not null && node.Owner is not null;

        // The marker shows nothing over a blocked entry.
        public bool CanDrop(TreeNode source, TreeNode target, DropPosition position) =>
            !target.IsDropBlocked && dropRules.CanDrop(source, target, position);

        public void MarkEntries(TreeNode root, TreeNode source) => MarkEntries(root, new[] { source });

        // A block is lit where every one of its nodes can go. The first blocked node gives the reason of an entry.
        public void MarkEntries(TreeNode root, IReadOnlyList<TreeNode> sources)
        {
            marked.Clear();
            MarkEntry(root, root, sources);
        }

        public void ClearEntries()
        {
            foreach (var node in marked)
                node.ClearDragLook();

            marked.Clear();
        }

        // Returns whether the entry or an entry under it takes the drop.
        private bool MarkEntry(TreeNode root, TreeNode node, IReadOnlyList<TreeNode> sources)
        {
            var below = false;
            foreach (var child in node.Children)
                below |= MarkEntry(root, child, sources);

            var isTarget = node != root
                && (sources.All(source => dropRules.IsInsideTarget(source, node)) || sources.All(source => dropRules.IsNeighbor(source, node)));
            var reason = node != root ? ReasonOf(node, sources, isTarget) : null;

            node.ShowDragLook(new DragLook(below, reason));
            marked.Add(node);
            return below || (isTarget && reason is null);
        }

        private string? ReasonOf(TreeNode node, IReadOnlyList<TreeNode> sources, bool isTarget)
        {
            foreach (var source in sources)
                if ((isTarget || dropRules.IsTargetByKind(source, node)) && dropRules.BlockReason(source, node) is { } reason)
                    return reason;
            return null;
        }
    }
}
