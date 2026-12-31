// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The commands that hide and show entries.
public sealed partial class TreeHideCommands
{
    private readonly TreeSelection selection;
    private readonly TreeEdit edit;
    private readonly TreeDragState drag;
    private readonly TreeKeyRules keyRules;
    private readonly Func<TreeNode> root;

    // The root is made after the parts, so it is read later.
    public TreeHideCommands(TreeSelection selection, TreeEdit edit, TreeDragState drag, TreeKeyRules keyRules, Func<TreeNode> root)
    {
        this.selection = selection;
        this.edit = edit;
        this.drag = drag;
        this.keyRules = keyRules;
        this.root = root;
    }

    // These keys write TreeNodeVisibility.HiddenValue as the eye does, so they make the same undo step and wire message.
    [RelayCommand(CanExecute = nameof(CanToggleHideTarget))]
    public void ToggleHideTarget()
    {
        if (drag.IsDragging || selection.TargetNode is not { } node)
            return;

        edit.ToggleHide(node);
    }

    private bool CanToggleHideTarget() => CanRunTreeKey() && selection.TargetNode?.Visibility.HiddenValue is not null;

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void ShowAll()
    {
        if (drag.IsDragging)
            return;

        edit.ShowAll(root().Children);
    }

    private bool CanRunTreeKey() => keyRules.CanRunTreeKey();
}
