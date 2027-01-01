// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The commands that hide and show entries.
public sealed partial class TreeHideCommands
{
    private readonly TreeSelection selection;
    private readonly TransactionManager transactions;
    private readonly TreeDragState drag;
    private readonly TreeKeyRules keyRules;
    private readonly Func<TreeNode> root;

    // The root is made after the parts, so it is read later.
    public TreeHideCommands(TreeSelection selection, TransactionManager transactions, TreeDragState drag, TreeKeyRules keyRules, Func<TreeNode> root)
    {
        this.selection = selection;
        this.transactions = transactions;
        this.drag = drag;
        this.keyRules = keyRules;
        this.root = root;
    }

    // These keys write TreeNodeVisibility.HiddenValue as the eye does, so they make the same undo step and wire message.
    [RelayCommand(CanExecute = nameof(CanToggleHideTarget))]
    public void ToggleHideTarget()
    {
        if (drag.IsDragging || selection.TargetNode?.Visibility.HiddenValue is not { } value)
            return;

        value.Value = !value.Value;
    }

    private bool CanToggleHideTarget() => CanRunTreeKey() && selection.TargetNode?.Visibility.HiddenValue is not null;

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void ShowAll()
    {
        if (drag.IsDragging)
            return;

        var hidden = TreeWalk.AllEntries(root().Children).Select(node => node.Visibility.HiddenValue).Where(value => value is { Value: true }).Distinct().ToList();
        if (hidden.Count == 0)
            return;

        using (transactions.Begin())
        {
            foreach (var value in hidden)
                value!.Value = false;
        }
    }

    private bool CanRunTreeKey() => keyRules.CanRunTreeKey();
}
