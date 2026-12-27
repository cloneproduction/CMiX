// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// The open state of a card and of every card under it, by model and list: a move to another list builds new nodes for the same models.
// The list is the list that holds the model: a card under the moved card keeps its list.
public sealed record TreeCardOpenState(object Model, PrefabManager? List, bool IsExpanded, IReadOnlyList<TreeCardOpenState> Children)
{
    public static TreeCardOpenState Of(TreeNode node) => new(TreeEntryKey.ModelOf(node), node.Owner, node.IsExpanded, node.Children.Select(Of).ToArray());

    public void RestoreOn(TreeNode node)
    {
        node.IsExpanded = IsExpanded;
        foreach (var child in node.Children)
            if (Children.FirstOrDefault(state => ReferenceEquals(state.Model, TreeEntryKey.ModelOf(child)) && ReferenceEquals(state.List, child.Owner)) is { } state)
                state.RestoreOn(child);
    }
}
