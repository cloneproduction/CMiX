// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using CMiX.Core.Compositing;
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

        if (node.SceneOf is { } scene)
            return ModelOfSceneRow(scene);

        return (object?)node.Lists.FirstOrDefault()?.Manager ?? node;
    }

    // The model of the Scene row of a scene is its first list.
    // The model is the same object before and after the row is made, so a move can show the row that the drop makes.
    public static object ModelOfSceneRow(Layer scene) => TreeNode.ListsOfSceneRow(scene)[0];

    public bool Equals(TreeEntryKey? other) =>
        other is not null && ReferenceEquals(Model, other.Model) && Equals(Parent, other.Parent);

    public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Model), Parent);
}
