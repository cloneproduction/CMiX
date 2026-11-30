// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Move;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Layout
{
    // The shown rows of a tree and their places, in tree order.
    public sealed record ListTreeArrangement(IReadOnlyList<ListTreeRow> Rows, ListTreeLayout Layout)
    {
        public static ListTreeArrangement Empty { get; } = Of(Array.Empty<TreeNode>(), ListTreeSizes.Default, ListTreeSearchFilter.None);

        public static ListTreeArrangement Of(IEnumerable<TreeNode> roots, ListTreeSizes sizes, ListTreeSearchFilter filter)
        {
            var snapshot = ListTreeSnapshot.Of(roots, filter);
            return new ListTreeArrangement(snapshot.VisibleRows(), ListTreeLayout.Of(snapshot, sizes));
        }
    }
}
