// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Runtime.CompilerServices;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // The model is the item of an item entry or the list of a group entry. A copy can later get a marker model.
    public sealed record TreeEntryKey(object Model, TreeEntryKey? Parent)
    {
        public static TreeEntryKey Of(TreeNode node, TreeEntryKey? parent) => new(ModelOf(node), parent);

        public static object ModelOf(TreeNode node) => (object?)node.Item ?? (object?)node.ChildManager ?? node;

        public bool Equals(TreeEntryKey? other) =>
            other is not null && ReferenceEquals(Model, other.Model) && Equals(Parent, other.Parent);

        public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Model), Parent);
    }
}
