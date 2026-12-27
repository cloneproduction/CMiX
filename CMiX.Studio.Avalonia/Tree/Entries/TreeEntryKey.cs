// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// The model is the item of the entry. The marker of a row that the drop makes has the dragged item as its model.
public sealed record TreeEntryKey(object Model, TreeEntryKey? Parent)
{
    public static TreeEntryKey Of(TreeNode node, TreeEntryKey? parent) => new(ModelOf(node), parent);

    public static object ModelOf(TreeNode node)
    {
        if (node.Item is { } item)
            return item;

        return (object?)node.Lists.FirstOrDefault()?.Manager ?? node;
    }

    public bool Equals(TreeEntryKey? other) =>
        other is not null && ReferenceEquals(Model, other.Model) && Equals(Parent, other.Parent);

    public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Model), Parent);
}
