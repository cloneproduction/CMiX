// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drag
{
    // The nodes that one drag moves, in tree order, with the pressed node among them.
    public sealed record TreeDragNodes(IReadOnlyList<TreeNode> Nodes, TreeNode Pressed)
    {
        public bool IsBlock => Nodes.Count > 1;

        public static TreeDragNodes Of(TreeNode pressed) => new(new[] { pressed }, pressed);

        // A press in a selection takes the top selected entries, or only the pressed entry when they are not one kind of item.
        public static TreeDragNodes Of(TreeSnapshot snapshot, TreeNode pressed, IReadOnlyCollection<TreeNode> selected)
        {
            if (selected.Count < 2 || !selected.Contains(pressed))
                return Of(pressed);

            var outer = selected.Where(node => !selected.Any(other => !ReferenceEquals(other, node) && node.IsOrIsUnder(other))).ToHashSet();
            var nodes = snapshot.AllEntries().Select(entry => entry.Node).OfType<TreeNode>().Where(outer.Contains).ToArray();
            return nodes.Length == outer.Count && outer.Contains(pressed) && IsOneKind(nodes) ? new TreeDragNodes(nodes, pressed) : Of(pressed);
        }

        // The entries of the nodes in the snapshot. Null when a node has no entry.
        public TreeBlock? BlockIn(TreeLiveEntries live)
        {
            var blockEntries = Nodes.Select(live.EntryOf).OfType<TreeEntry>().ToArray();
            return blockEntries.Length == Nodes.Count && live.EntryOf(Pressed) is { } pressed ? new TreeBlock(blockEntries, pressed) : null;
        }

        // The kind of an item is the kind of its group, as in TreeDropRules.
        private static bool IsOneKind(IReadOnlyList<TreeNode> nodes) =>
            nodes.All(node => node.Item is not null && node.Owner is not null && node.Parent?.Group is not null)
            && nodes.Select(node => node.Parent!.Group!.GetType()).Distinct().Count() == 1
            && nodes.Select(node => node.Item!).Distinct(ReferenceEqualityComparer.Instance).Count() == nodes.Count;
    }
}
