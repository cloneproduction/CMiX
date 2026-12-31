// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The commands that open and close entries. They change only the open state: no undo step and no wire message.
public sealed partial class TreeOpenCommands
{
    private readonly TreeSelection selection;
    private readonly TreeOpenState openState;
    private readonly TreeDragState drag;
    private readonly TreeViewSet views;
    private readonly TreeKeyRules keyRules;
    private readonly Func<TreeNode> root;
    private readonly Func<IReadOnlyList<TreeEntry>> shownEntries;

    // The root is made after the parts, so it is read later.
    public TreeOpenCommands(TreeSelection selection, TreeOpenState openState, TreeDragState drag, TreeViewSet views, TreeKeyRules keyRules,
        Func<TreeNode> root, Func<IReadOnlyList<TreeEntry>> shownEntries)
    {
        this.selection = selection;
        this.openState = openState;
        this.drag = drag;
        this.views = views;
        this.keyRules = keyRules;
        this.root = root;
        this.shownEntries = shownEntries;
    }

    // The view runs CloseOtherEntries itself, so it can keep the target entry still on the screen.
    [RelayCommand(CanExecute = nameof(CanCollapseOthers))]
    private void CollapseOthers() => views.ActiveView()?.CollapseOthers();

    private bool CanCollapseOthers() => CanRunTreeKey() && selection.TargetNode is not null;

    public IReadOnlyList<TreeNode> CloseOtherEntries()
    {
        if (drag.IsDragging || selection.TargetNode is not { } target)
            return [];

        return openState.CollapseOthers(root().Children, target);
    }

    [RelayCommand(CanExecute = nameof(CanToggleExpandTarget))]
    private void ToggleExpandTarget()
    {
        if (drag.IsDragging)
            views.ToggleDragEntry();
        else if (selection.TargetNode is { Children.Count: > 0 } node)
            node.IsExpanded = !node.IsExpanded;
    }

    private bool CanToggleExpandTarget() => drag.IsDragging ? !views.IsTextBoxFocused() : CanRunTreeKey() && selection.TargetNode is { Children.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanExpandBranch))]
    public void ExpandBranch()
    {
        if (drag.IsDragging || selection.TargetNode is not { Children.Count: > 0 } target)
            return;

        openState.ExpandBranch(target);
    }

    private bool CanExpandBranch() => CanRunTreeKey() && selection.TargetNode is { Children.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void CloseLevel()
    {
        if (drag.IsDragging)
            return;

        openState.CloseLevel(shownEntries(), selection.TargetNode);
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void OpenLevel()
    {
        if (drag.IsDragging)
            return;

        openState.OpenLevel(shownEntries());
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void CollapseAll()
    {
        if (drag.IsDragging)
            return;

        openState.CollapseAll(root().Children, selection.TargetNode);
    }

    private bool CanRunTreeKey() => keyRules.CanRunTreeKey();
}
