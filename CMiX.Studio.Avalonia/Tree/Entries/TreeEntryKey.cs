// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// The model is the item of the entry, and the list is the list that holds the item: one item can be in two lists of one owner.
// The marker of a row that the drop makes has the dragged item as its model.
public sealed record TreeEntryKey(object Model, PrefabManager? List, TreeEntryKey? Parent)
{
    public static TreeEntryKey Of(TreeNode node, TreeEntryKey? parent) => new(ModelOf(node), node.Owner, parent);

    public static object ModelOf(TreeNode node)
    {
        if (node.Item is { } item)
            return item;

        return (object?)node.Lists.FirstOrDefault()?.Manager ?? node;
    }

    public bool Equals(TreeEntryKey? other) =>
        other is not null && ReferenceEquals(Model, other.Model) && ReferenceEquals(List, other.List) && Equals(Parent, other.Parent);

    public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Model), RuntimeHelpers.GetHashCode(List), Parent);
}
