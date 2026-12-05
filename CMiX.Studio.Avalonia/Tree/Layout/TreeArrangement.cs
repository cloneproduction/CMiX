// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Layout
{
    // The shown entries of a tree and their places, in tree order.
    public sealed record TreeArrangement(IReadOnlyList<TreeEntry> Entries, TreeLayout Layout)
    {
        public static TreeArrangement Empty { get; } = Of(Array.Empty<TreeNode>(), TreeSizes.Default, TreeSearchFilter.None);

        public static TreeArrangement Of(IEnumerable<TreeNode> roots, TreeSizes sizes, TreeSearchFilter filter)
        {
            var snapshot = TreeSnapshot.Of(roots, filter);
            return new TreeArrangement(snapshot.VisibleEntries(), TreeLayout.Of(snapshot, sizes));
        }
    }
}
