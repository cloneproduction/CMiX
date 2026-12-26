// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// The key is the identity. The node is null for an entry that the live tree does not have.
public sealed record TreeEntry(TreeEntryKey Key, TreeNode? Node, int Depth, bool IsCard, bool IsGroup, bool IsExpanded, IReadOnlyList<TreeEntry> Children)
{
    // A group entry shows a list, and option E leaves out a list with no entry.
    public bool IsShown => !IsGroup || Children.Count > 0;

    // The list that holds the item of the entry. Null for an entry with no item.
    public PrefabManager? List { get; init; }

    // The lists that the entry shows as its children, in their order.
    public IReadOnlyList<PrefabManager> Lists { get; init; } = [];

    public bool Shows(PrefabManager list) => Lists.Any(shown => ReferenceEquals(shown, list));

    // The place of the list among the lists of the entry. -1 for a list that the entry does not show.
    public int OrderOf(PrefabManager? list)
    {
        for (var index = 0; index < Lists.Count; index++)
            if (ReferenceEquals(Lists[index], list))
                return index;

        return -1;
    }

    // The children of the lists before the list.
    public int StartOf(PrefabManager list, IEnumerable<TreeEntry> children)
    {
        var order = OrderOf(list);
        return children.Count(child => OrderOf(child.List) is >= 0 and var childOrder && childOrder < order);
    }

    public int CountOf(PrefabManager list, IEnumerable<TreeEntry> children) =>
        children.Count(child => ReferenceEquals(child.List, list));
}
