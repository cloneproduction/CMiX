// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.Immutable;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // The selected node and the drop target, and what they mean for each entry and each card area.
    public sealed record TreeMarks(TreeNode? Selected, TreeNode? DropTarget)
    {
        // The other selected entries, which look the same as the selected node.
        public IReadOnlySet<TreeNode> AlsoSelected { get; init; } = ImmutableHashSet<TreeNode>.Empty;

        public bool IsSelected(TreeNode? node) => node is not null && (ReferenceEquals(node, Selected) || AlsoSelected.Contains(node));

        public bool IsDropTarget(TreeNode? node) => node is not null && ReferenceEquals(node, DropTarget);

        // An entry that a solo mutes and an entry under a hidden entry look hidden too.
        public bool IsHidden(TreeNode? node) => node is not null && (node.IsHidden || node.IsMutedBySolo || node.IsUnderHiddenParent);
    }
}
