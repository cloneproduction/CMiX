// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Move;

public sealed class TreeSnapshot
{
    // A snapshot with no root node: its root entry shows no list.
    public TreeSnapshot(IReadOnlyList<TreeEntry> roots)
    {
        Root = new TreeEntry(new TreeEntryKey(this, null, null), null, -1, IsCard: false, IsExpanded: true, roots);
    }

    public TreeSnapshot(TreeEntry root)
    {
        Root = root;
    }

    // The entry of the root node: it shows the top list, so a drop at the top has a holder. The tree draws no row for it.
    public TreeEntry Root { get; }

    public IReadOnlyList<TreeEntry> Roots => Root.Children;

    public static TreeSnapshot Of(IEnumerable<TreeNode> roots) => Of(roots, TreeSearchFilter.None);

    public static TreeSnapshot Of(IEnumerable<TreeNode> roots, TreeSearchFilter filter)
    {
        var shown = roots.ToArray();
        if (shown.FirstOrDefault()?.Parent is not { } rootNode)
            return new TreeSnapshot(EntriesOf(shown, 0, null, filter));

        // The top entries keep no parent key: the root entry is only the holder of a drop at the top.
        return new TreeSnapshot(new TreeEntry(TreeEntryKey.Of(rootNode, null), rootNode, -1, IsCard: false, IsExpanded: true, EntriesOf(shown, 0, null, filter))
        {
            Lists = rootNode.Lists.Select(list => list.Manager).ToArray(),
        });
    }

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
        nodes.Where(filter.Shows).Select(node => EntryOf(node, depth, TreeEntryKey.Of(node, parent), filter)).ToArray();

    private static TreeEntry EntryOf(TreeNode node, int depth, TreeEntryKey key, TreeSearchFilter filter) =>
        new(key, node, depth, IsCard(node), filter.ShowsOpen(node), EntriesOf(node.Children, depth + 1, key, filter))
        {
            List = node.Owner,
            Lists = node.Lists.Select(list => list.Manager).ToArray(),
        };

    private static bool IsCard(TreeNode node) => node.Lists.Count > 0 || node.Children.Count > 0;
}
