// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree;

// The commands of the tree. The keys of the main window have the condition of every tree key (CanRunTreeKey); the menu of a row does not.
public sealed partial class ProjectTree
{
    // The copy is selected.
    [RelayCommand(CanExecute = nameof(HasTargetPlace))]
    private void DuplicateItem()
    {
        if (PlaceOfTarget() is not { } place)
            return;

        ListEdit.DuplicateItem(place);
        Inspector.Inspect(Selection.SelectedNode);
    }

    private bool CanMoveItemUp() => PlaceOfTarget() is { } place && ListEdit.CanMoveItemUp(place);

    private bool CanMoveItemDown() => PlaceOfTarget() is { } place && ListEdit.CanMoveItemDown(place);

    private bool HasTargetPlace() => PlaceOfTarget() is not null;

    // The selected rows go into a new group at the place of the active row (SelectedNode). The new group is selected and inspected.
    [RelayCommand(CanExecute = nameof(CanGroupItems))]
    private void GroupItems()
    {
        if (!CanGroupItems())
            return;

        var stack = Selection.SelectedNode!.Owner!;
        var items = Selection.SelectedNodes.Select(node => node.Item!).ToList();
        if (stackRules.GroupItems(stack, items, Selection.SelectedNode.Item) is not { } group)
            return;

        if (TreeWalk.FindNode(Roots, node => ReferenceEquals(node.Item, group)) is not { } groupNode)
            return;

        Selection.Select(groupNode, SelectionOrigin.Program);
        Inspector.Inspect(groupNode);
    }

    private bool CanGroupItems() => !Drag.IsDragging && GroupItemsRules.RefusalOf(Selection.SelectedNodes, Selection.SelectedNode) is null;

    // The key writes to the Log why the rows cannot go into a group.
    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void GroupItemsByKey()
    {
        if (GroupItemsRules.RefusalOf(Selection.SelectedNodes, Selection.SelectedNode) is { } refusal)
        {
            log.Warning(refusal);
            return;
        }

        GroupItems();
    }

    [RelayCommand(CanExecute = nameof(CanRenameSelected))]
    private void RenameSelected()
    {
        if (Selection.TargetNode is { Item: not null } node)
            Views.ActiveView()?.StartRename(node);
    }

    private bool CanRenameSelected() => Selection.TargetNode?.Item is not null;

    [RelayCommand(CanExecute = nameof(CanRenameSelectedByKey))]
    private void RenameSelectedByKey() => RenameSelected();

    private bool CanRenameSelectedByKey() => CanRunTreeKey() && CanRenameSelected();

    [RelayCommand(CanExecute = nameof(CanRemoveItemByKey))]
    private void RemoveItemByKey()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.RemoveItem(place);
    }

    private bool CanRemoveItemByKey() => CanRunTreeKey() && HasTargetPlace();

    [RelayCommand(CanExecute = nameof(CanDuplicateItemByKey))]
    private void DuplicateItemByKey() => DuplicateItem();

    private bool CanDuplicateItemByKey() => CanRunTreeKey() && HasTargetPlace();

    [RelayCommand(CanExecute = nameof(CanMoveItemUpByKey))]
    private void MoveItemUpByKey()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.MoveItemUp(place);
    }

    private bool CanMoveItemUpByKey() => CanRunTreeKey() && CanMoveItemUp();

    [RelayCommand(CanExecute = nameof(CanMoveItemDownByKey))]
    private void MoveItemDownByKey()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.MoveItemDown(place);
    }

    private bool CanMoveItemDownByKey() => CanRunTreeKey() && CanMoveItemDown();

    [RelayCommand(CanExecute = nameof(CanMoveItemToTopByKey))]
    private void MoveItemToTopByKey()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.MoveItemToTop(place);
    }

    private bool CanMoveItemToTopByKey() => CanRunTreeKey() && CanMoveItemUp();

    [RelayCommand(CanExecute = nameof(CanMoveItemToBottomByKey))]
    private void MoveItemToBottomByKey()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.MoveItemToBottom(place);
    }

    private bool CanMoveItemToBottomByKey() => CanRunTreeKey() && CanMoveItemDown();

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void AddAtTarget() => Views.ActiveView()?.AddAtTarget();

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void OpenMenuAtTarget() => Views.ActiveView()?.OpenMenuAtTarget();

    // The view runs CloseOtherEntries itself, so it can keep the target entry still on the screen.
    [RelayCommand(CanExecute = nameof(CanCollapseOthers))]
    private void CollapseOthers() => Views.ActiveView()?.CollapseOthers();

    private bool CanCollapseOthers() => CanRunTreeKey() && Selection.TargetNode is not null;

    [RelayCommand(CanExecute = nameof(CanGrabTarget))]
    private void GrabTarget()
    {
        if (Selection.TargetNode is { } node && Drag.CanDrag(node))
            Views.ActiveView()?.StartGrab(node);
    }

    private bool CanGrabTarget() => CanRunTreeKey() && Selection.TargetNode is { } node && Drag.CanDrag(node);

    [RelayCommand(CanExecute = nameof(CanRevealSelected))]
    public void RevealSelected()
    {
        if (Drag.IsDragging || Selection.SelectedNode is not { } node)
            return;

        openState.OpenParents(node);
        Selection.CursorNode = node;
        Views.ActiveView()?.RevealEntry(node);
    }

    private bool CanRevealSelected() => CanRunTreeKey() && Selection.SelectedNode is not null;

    [RelayCommand(CanExecute = nameof(CanInspectCursor))]
    private void InspectCursor() => Inspector.Inspect(Selection.CursorNode);

    private bool CanInspectCursor() => Selection.CursorNode is not null && CanRunTreeKey();

    // Enter during a drag or a grab places the entry, so it selects nothing then.
    [RelayCommand(CanExecute = nameof(CanOpenSelected))]
    private void OpenSelected() => Selection.Select(Selection.CursorNode, SelectionOrigin.Keyboard);

    private bool CanOpenSelected() => Selection.CursorNode is not null && !Drag.IsDragging;

    [RelayCommand(CanExecute = nameof(CanToggleExpandTarget))]
    private void ToggleExpandTarget()
    {
        if (Drag.IsDragging)
            Views.ToggleDragEntry();
        else if (Selection.TargetNode is { Children.Count: > 0 } node)
            node.IsExpanded = !node.IsExpanded;
    }

    private bool CanToggleExpandTarget() => Drag.IsDragging ? !Views.IsTextBoxFocused() : CanRunTreeKey() && Selection.TargetNode is { Children.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanExpandBranch))]
    public void ExpandBranch()
    {
        if (Drag.IsDragging || Selection.TargetNode is not { Children.Count: > 0 } target)
            return;

        openState.ExpandBranch(target);
    }

    private bool CanExpandBranch() => CanRunTreeKey() && Selection.TargetNode is { Children.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void CloseLevel()
    {
        if (Drag.IsDragging)
            return;

        openState.CloseLevel(ShownEntries(), Selection.TargetNode);
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void OpenLevel()
    {
        if (Drag.IsDragging)
            return;

        openState.OpenLevel(ShownEntries());
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void CollapseAll()
    {
        if (Drag.IsDragging)
            return;

        openState.CollapseAll(Roots, Selection.TargetNode);
    }

    // These keys write TreeNode.HiddenValue as the eye does, so they make the same undo step and wire message.
    [RelayCommand(CanExecute = nameof(CanToggleHideTarget))]
    public void ToggleHideTarget()
    {
        if (Drag.IsDragging || Selection.TargetNode is not { } node)
            return;

        edit.ToggleHide(node);
    }

    private bool CanToggleHideTarget() => CanRunTreeKey() && Selection.TargetNode?.HiddenValue is not null;

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void ShowAll()
    {
        if (Drag.IsDragging)
            return;

        edit.ShowAll(Roots);
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void FocusSearch()
    {
        if (!Drag.IsDragging)
            SearchFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    public void LeaveSearch()
    {
        if (Drag.IsDragging)
            Views.CancelDrag();
        else if (Search.SearchText.Length > 0)
            Search.SearchText = string.Empty;
        else
            FocusTree();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void MoveCursorToNextMatch()
    {
        if (!Drag.IsDragging)
            SearchCursor.MoveCursorToNextMatch();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void MoveCursorToPreviousMatch()
    {
        if (!Drag.IsDragging)
            SearchCursor.MoveCursorToPreviousMatch();
    }

    private bool CanRunSearchKey() => !Drag.IsDragging;

    [RelayCommand(CanExecute = nameof(CanClearSearch))]
    private void ClearSearch()
    {
        Search.ClearSearchText();
        FocusTree();
    }

    private bool CanClearSearch() => Search.IsSearchActive && !Drag.IsDragging;

    // A key binding checks the command when the key is pressed, so this needs no change event.
    // A text box does not take Ctrl+R or the key down of Shift+D, so a focused text box blocks the keys.
    private bool CanRunTreeKey() => !Drag.IsDragging && Views.AllowsTreeKey();

    private void RefreshCommands()
    {
        DuplicateItemCommand.NotifyCanExecuteChanged();
        RenameSelectedCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void FocusTree() => Views.ActiveView()?.FocusTree();

    public event EventHandler? SearchFocusRequested;
}
