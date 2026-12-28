// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree;

// The rules of Group: the selected rows go into a new group at the place of the active row.
// The rows must be items of one stack, and each item must be able to leave the stack.
public static class GroupItemsRules
{
    public static string NothingSelectedText => UiText.Of("Cannot group: no row is selected.");
    public static string NotInAStackText => UiText.Of("Cannot group: an entity, a camera, a light or a modifier does not go into a group.");
    public static string TwoStacksText => UiText.Of("Cannot group: the rows are in two stacks.");

    public static string CannotLeaveText(string name) =>
        UiText.Format("Cannot group: \"{0}\" shares items with other scenes of its stack, so it cannot leave the stack.", name);

    // The text for the Log that says why the rows cannot go into a group. Null when they can.
    public static string? RefusalOf(IReadOnlyList<TreeNode> nodes, TreeNode? active)
    {
        if (nodes.Count == 0 || active is null)
            return NothingSelectedText;

        if (nodes.Any(node => !IsInAStack(node)))
            return NotInAStackText;

        if (!nodes.Contains(active) || nodes.Any(node => !ReferenceEquals(node.Owner, active.Owner)))
            return TwoStacksText;

        var stackItems = active.Owner!.ManagerData.Items;
        foreach (var node in nodes)
            if (!StackRules.CanLeaveStack(node.Item!, stackItems))
                return CannotLeaveText((node.Item as IPrefab)?.Name.Value ?? node.Header);

        return null;
    }

    private static bool IsInAStack(TreeNode node) => node.Item is not null && node.List is { } list && TreeDropRules.IsStack(list);
}
