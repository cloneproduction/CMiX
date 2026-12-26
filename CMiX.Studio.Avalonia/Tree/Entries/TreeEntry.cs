// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// The key is the identity. The node is null for an entry that the live tree does not have.
public sealed record TreeEntry(TreeEntryKey Key, TreeNode? Node, int Depth, bool IsCard, bool IsExpanded, IReadOnlyList<TreeEntry> Children)
{
    // The list that holds the item of the entry. Null for an entry with no item.
    public PrefabManager? List { get; init; }

    // The lists that the entry shows as its children, in their order.
    public IReadOnlyList<PrefabManager> Lists { get; init; } = [];

    // The type of the item that the drop makes for this entry: a new scene or a copy. The entry is a marker, and its model is the dragged item.
    // Null for an entry of an item that exists.
    public Type? NewItemType { get; init; }

    // The marker of the scene that a drop makes. Its model is the first member, so it is not a scene.
    public bool IsNewScene => NewItemType == typeof(Layer) && Key.Model is not Layer;

    // The root entry of a snapshot: its children are the top entries, and their keys have no parent.
    public bool IsRoot => Depth < 0;

    // The parent key of the entries under this entry.
    public TreeEntryKey? KeyOfChildren => IsRoot ? null : Key;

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
