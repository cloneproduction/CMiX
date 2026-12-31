// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Studio.Avalonia.Tree.Drag;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The commands that act on the target, the selected or the cursor entry in the active view. It lives as long as the selection, so its
// subscription needs no end.
public sealed partial class TreeViewCommands
{
    private readonly TreeSelection selection;
    private readonly TreeInspector inspector;
    private readonly TreeOpenState openState;
    private readonly TreeDragState drag;
    private readonly TreeViewSet views;
    private readonly TreeKeyRules keyRules;

    public TreeViewCommands(TreeSelection selection, TreeInspector inspector, TreeOpenState openState, TreeDragState drag, TreeViewSet views,
        TreeKeyRules keyRules)
    {
        this.selection = selection;
        this.inspector = inspector;
        this.openState = openState;
        this.drag = drag;
        this.views = views;
        this.keyRules = keyRules;
        selection.AfterPropertyChanged += OnSelectionChanged;
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void AddAtTarget() => views.ActiveView()?.AddAtTarget();

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void OpenMenuAtTarget() => views.ActiveView()?.OpenMenuAtTarget();

    private bool CanRunTreeKey() => keyRules.CanRunTreeKey();

    [RelayCommand(CanExecute = nameof(CanGrabTarget))]
    private void GrabTarget()
    {
        if (selection.TargetNode is { } node && drag.CanDrag(node))
            views.ActiveView()?.StartGrab(node);
    }

    private bool CanGrabTarget() => CanRunTreeKey() && selection.TargetNode is { } node && drag.CanDrag(node);

    [RelayCommand(CanExecute = nameof(CanRevealSelected))]
    public void RevealSelected()
    {
        if (drag.IsDragging || selection.SelectedNode is not { } node)
            return;

        openState.OpenParents(node);
        selection.CursorNode = node;
        views.ActiveView()?.RevealEntry(node);
    }

    private bool CanRevealSelected() => CanRunTreeKey() && selection.SelectedNode is not null;

    [RelayCommand(CanExecute = nameof(CanInspectCursor))]
    private void InspectCursor() => inspector.Inspect(selection.CursorNode);

    private bool CanInspectCursor() => selection.CursorNode is not null && CanRunTreeKey();

    // Enter during a drag or a grab places the entry, so it selects nothing then.
    [RelayCommand(CanExecute = nameof(CanOpenSelected))]
    private void OpenSelected() => selection.Select(selection.CursorNode, SelectionOrigin.Keyboard);

    private bool CanOpenSelected() => selection.CursorNode is not null && !drag.IsDragging;

    private void OnSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TreeSelection.CursorNode))
            OpenSelectedCommand.NotifyCanExecuteChanged();
    }
}
