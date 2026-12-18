// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    public sealed class TreeSnapshot
    {
        public TreeSnapshot(IReadOnlyList<TreeEntry> roots)
        {
            Roots = roots;
        }

        public IReadOnlyList<TreeEntry> Roots { get; }

        public static TreeSnapshot Of(IEnumerable<TreeNode> roots) => Of(roots, TreeSearchFilter.None);

        public static TreeSnapshot Of(IEnumerable<TreeNode> roots, TreeSearchFilter filter) => new(EntriesOf(roots, 0, null, filter));

        public IReadOnlyList<TreeEntry> VisibleEntries()
        {
            var entries = new List<TreeEntry>();
            CollectVisibleEntries(Roots, entries);
            return entries;
        }

        public IReadOnlyList<TreeNode> VisibleNodes() => VisibleEntries().Select(entry => entry.Node).OfType<TreeNode>().ToArray();

        // Also the entries under a closed card, in tree order.
        public IReadOnlyList<TreeEntry> AllEntries()
        {
            var entries = new List<TreeEntry>();
            CollectAllEntries(Roots, entries);
            return entries;
        }

        // Null when the node has no entry in the snapshot.
        public TreeEntry? EntryOf(TreeNode node) => AllEntries().FirstOrDefault(entry => ReferenceEquals(entry.Node, node));

        private static void CollectAllEntries(IEnumerable<TreeEntry> nodes, List<TreeEntry> entries)
        {
            foreach (var entry in nodes)
            {
                entries.Add(entry);
                CollectAllEntries(entry.Children, entries);
            }
        }

        private static void CollectVisibleEntries(IEnumerable<TreeEntry> nodes, List<TreeEntry> entries)
        {
            foreach (var entry in nodes)
            {
                entries.Add(entry);
                if (entry.IsExpanded)
                    CollectVisibleEntries(entry.Children, entries);
            }
        }

        private static IReadOnlyList<TreeEntry> EntriesOf(IEnumerable<TreeNode> nodes, int depth, TreeEntryKey? parent, TreeSearchFilter filter) =>
            nodes.Where(filter.Shows).Select(node => EntryOf(node, depth, TreeEntryKey.Of(node, parent), filter)).Where(entry => entry.IsShown).ToArray();

        private static TreeEntry EntryOf(TreeNode node, int depth, TreeEntryKey key, TreeSearchFilter filter) =>
            new(key, node, depth, IsCard(node), node.Group is not null, filter.ShowsOpen(node), EntriesOf(node.Children, depth + 1, key, filter));

        private static bool IsCard(TreeNode node) => node.ChildManager is not null || node.Children.Count > 0;
    }
}
