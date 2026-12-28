// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree;

// The commands of the tree. The keys of the main window have the condition of every tree key (CanRunTreeKey), but the add key
// (CanAddAtTarget); the toolbar does not.
public sealed partial class ProjectTree
{
    [RelayCommand(CanExecute = nameof(CanAddItem))]
    private void AddItem(TreeAdd? add) => add?.Execute?.Invoke();

    private bool CanAddItem(TreeAdd? add) => add is null || add.Execute is not null;

    // The copy is selected.
    [RelayCommand(CanExecute = nameof(HasTargetPlace))]
    private void DuplicateItem()
    {
        if (PlaceOfTarget() is not { } place)
            return;

        ListEdit.DuplicateItem(place);
        Inspect(selectedNode);
    }

    [RelayCommand(CanExecute = nameof(CanMoveItemUp))]
    private void MoveItemUp()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.MoveItemUp(place);
    }

    private bool CanMoveItemUp() => PlaceOfTarget() is { } place && ListEdit.CanMoveItemUp(place);

    [RelayCommand(CanExecute = nameof(CanMoveItemDown))]
    private void MoveItemDown()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.MoveItemDown(place);
    }

    private bool CanMoveItemDown() => PlaceOfTarget() is { } place && ListEdit.CanMoveItemDown(place);

    [RelayCommand(CanExecute = nameof(HasTargetPlace))]
    private void RemoveItem()
    {
        if (PlaceOfTarget() is { } place)
            ListEdit.RemoveItem(place);
    }

    private bool HasTargetPlace() => PlaceOfTarget() is not null;

    // The selected rows go into a new group at the place of the active row (SelectedNode). The new group is selected and inspected.
    [RelayCommand(CanExecute = nameof(CanGroupItems))]
    private void GroupItems()
    {
        if (!CanGroupItems())
            return;

        var stack = selectedNode!.Owner!;
        var items = selectedNodes.Select(node => node.Item!).ToList();
        if (stackRules.GroupItems(stack, items, selectedNode.Item) is not { } group)
            return;

        if (TreeWalk.FindNode(Roots, node => ReferenceEquals(node.Item, group)) is not { } groupNode)
            return;

        Select(groupNode, SelectionOrigin.Program);
        Inspect(groupNode);
    }

    private bool CanGroupItems() => !IsDragging && GroupItemsRules.RefusalOf(selectedNodes, selectedNode) is null;

    // The key writes to the Log why the rows cannot go into a group.
    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void GroupItemsByKey()
    {
        if (GroupItemsRules.RefusalOf(selectedNodes, selectedNode) is { } refusal)
        {
            log.Warning(refusal);
            return;
        }

        GroupItems();
    }

    [RelayCommand]
    private void ClearSolo()
    {
        using (transactions.Begin())
            soloRules.ClearAll();
    }

    [RelayCommand(CanExecute = nameof(CanRenameSelected))]
    private void RenameSelected()
    {
        if (TargetNode is { Item: not null } node)
            Views.ActiveView()?.StartRename(node);
    }

    private bool CanRenameSelected() => TargetNode?.Item is not null;

    [RelayCommand(CanExecute = nameof(CanRenameSelectedByKey))]
    private void RenameSelectedByKey() => RenameSelected();

    private bool CanRenameSelectedByKey() => CanRunTreeKey() && CanRenameSelected();

    [RelayCommand(CanExecute = nameof(CanRemoveItemByKey))]
    private void RemoveItemByKey() => RemoveItem();

    private bool CanRemoveItemByKey() => CanRunTreeKey() && HasTargetPlace();

    [RelayCommand(CanExecute = nameof(CanDuplicateItemByKey))]
    private void DuplicateItemByKey() => DuplicateItem();

    private bool CanDuplicateItemByKey() => CanRunTreeKey() && HasTargetPlace();

    [RelayCommand(CanExecute = nameof(CanMoveItemUpByKey))]
    private void MoveItemUpByKey() => MoveItemUp();

    private bool CanMoveItemUpByKey() => CanRunTreeKey() && CanMoveItemUp();

    [RelayCommand(CanExecute = nameof(CanMoveItemDownByKey))]
    private void MoveItemDownByKey() => MoveItemDown();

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

    [RelayCommand(CanExecute = nameof(CanAddAtTarget))]
    private void AddAtTarget() => Views.AddAtTarget();

    private bool CanAddAtTarget() => !IsDragging && Views.AllowsAddKey();

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void OpenMenuAtTarget() => Views.ActiveView()?.OpenMenuAtTarget();

    // The view runs CloseOtherEntries itself, so it can keep the target entry still on the screen.
    [RelayCommand(CanExecute = nameof(CanCollapseOthers))]
    private void CollapseOthers() => Views.ActiveView()?.CollapseOthers();

    private bool CanCollapseOthers() => CanRunTreeKey() && TargetNode is not null;

    [RelayCommand(CanExecute = nameof(CanGrabTarget))]
    private void GrabTarget()
    {
        if (TargetNode is { } node && CanDrag(node))
            Views.ActiveView()?.StartGrab(node);
    }

    private bool CanGrabTarget() => CanRunTreeKey() && TargetNode is { } node && CanDrag(node);

    [RelayCommand(CanExecute = nameof(CanRevealSelected))]
    public void RevealSelected()
    {
        if (IsDragging || selectedNode is not { } node)
            return;

        openState.OpenParents(node);
        CursorNode = node;
        Views.ActiveView()?.RevealEntry(node);
    }

    private bool CanRevealSelected() => CanRunTreeKey() && selectedNode is not null;

    [RelayCommand(CanExecute = nameof(CanInspectCursor))]
    private void InspectCursor() => Inspect(CursorNode);

    private bool CanInspectCursor() => CursorNode is not null && CanRunTreeKey();

    // Enter during a drag or a grab places the entry, so it selects nothing then.
    [RelayCommand(CanExecute = nameof(CanOpenSelected))]
    private void OpenSelected() => Select(CursorNode, SelectionOrigin.Keyboard);

    private bool CanOpenSelected() => CursorNode is not null && !IsDragging;

    [RelayCommand(CanExecute = nameof(CanToggleExpandTarget))]
    private void ToggleExpandTarget()
    {
        if (IsDragging)
            Views.ToggleDragEntry();
        else if (TargetNode is { Children.Count: > 0 } node)
            node.IsExpanded = !node.IsExpanded;
    }

    private bool CanToggleExpandTarget() => IsDragging ? !Views.IsTextBoxFocused() : CanRunTreeKey() && TargetNode is { Children.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanExpandBranch))]
    public void ExpandBranch()
    {
        if (IsDragging || TargetNode is not { Children.Count: > 0 } target)
            return;

        openState.ExpandBranch(target);
    }

    private bool CanExpandBranch() => CanRunTreeKey() && TargetNode is { Children.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void CloseLevel()
    {
        if (IsDragging)
            return;

        openState.CloseLevel(ShownEntries(), TargetNode);
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void OpenLevel()
    {
        if (IsDragging)
            return;

        openState.OpenLevel(ShownEntries());
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void CollapseAll()
    {
        if (IsDragging)
            return;

        openState.CollapseAll(Roots, TargetNode);
    }

    // These keys write TreeNode.HiddenValue as the eye does, so they make the same undo step and wire message.
    [RelayCommand(CanExecute = nameof(CanToggleHideTarget))]
    public void ToggleHideTarget()
    {
        if (IsDragging || TargetNode is not { } node)
            return;

        edit.ToggleHide(node);
    }

    private bool CanToggleHideTarget() => CanRunTreeKey() && TargetNode?.HiddenValue is not null;

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void ShowAll()
    {
        if (IsDragging)
            return;

        edit.ShowAll(Roots);
    }

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void FocusSearch()
    {
        if (!IsDragging)
            SearchFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand(CanExecute = nameof(CanClearSearch))]
    private void ClearSearch()
    {
        ClearSearchText();
        FocusTree();
    }

    private bool CanClearSearch() => IsSearchActive && !IsDragging;

    // A key binding checks the command when the key is pressed, so this needs no change event.
    // A text box does not take Ctrl+R or the key down of Shift+D, so a focused text box blocks the keys.
    private bool CanRunTreeKey() => !IsDragging && Views.AllowsTreeKey();

    private void RefreshCommands()
    {
        AddItemCommand.NotifyCanExecuteChanged();
        DuplicateItemCommand.NotifyCanExecuteChanged();
        MoveItemUpCommand.NotifyCanExecuteChanged();
        MoveItemDownCommand.NotifyCanExecuteChanged();
        RemoveItemCommand.NotifyCanExecuteChanged();
        RenameSelectedCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void FocusTree() => Views.ActiveView()?.FocusTree();

    public event EventHandler? SearchFocusRequested;
}
