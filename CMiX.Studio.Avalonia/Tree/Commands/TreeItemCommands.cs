// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The commands that change the item of the target entry, or the items of the selected entries. The ByKey commands have the condition of
// every tree key; the menu of a row does not. It lives as long as the selection, so its subscription needs no end.
public sealed partial class TreeItemCommands
{
    private readonly TreeSelection selection;
    private readonly TreeInspector inspector;
    private readonly TreeDragState drag;
    private readonly TreeViewSet views;
    private readonly TreeKeyRules keyRules;
    private readonly StackRules stackRules;
    private readonly Log log;
    private readonly Func<TreeNode> root;

    // The root is made after the parts, so it is read later.
    public TreeItemCommands(TreeSelection selection, TreeInspector inspector, TreeDragState drag, TreeViewSet views, TreeKeyRules keyRules,
        StackRules stackRules, Log log, Func<TreeNode> root)
    {
        this.selection = selection;
        this.inspector = inspector;
        this.drag = drag;
        this.views = views;
        this.keyRules = keyRules;
        this.stackRules = stackRules;
        this.log = log;
        this.root = root;
        selection.AfterPropertyChanged += OnSelectionChanged;
    }

    // The tree also calls it when a list changes, before the search refreshes.
    public void RefreshCommands()
    {
        DuplicateItemCommand.NotifyCanExecuteChanged();
        RenameSelectedCommand.NotifyCanExecuteChanged();
    }

    // The copy is selected.
    [RelayCommand(CanExecute = nameof(HasTargetPlace))]
    private void DuplicateItem()
    {
        if (PlaceOfTarget() is not { } place)
            return;

        ListEdit.DuplicateItem(place);
        inspector.Inspect(selection.SelectedNode);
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

        var stack = selection.SelectedNode!.Owner!;
        var items = selection.SelectedNodes.Select(node => node.Item!).ToList();
        if (stackRules.GroupItems(stack, items, selection.SelectedNode.Item) is not { } group)
            return;

        if (TreeWalk.FindNode(root().Children, node => ReferenceEquals(node.Item, group)) is not { } groupNode)
            return;

        selection.Select(groupNode, SelectionOrigin.Program);
        inspector.Inspect(groupNode);
    }

    private bool CanGroupItems() => !drag.IsDragging && GroupItemsRules.RefusalOf(selection.SelectedNodes, selection.SelectedNode) is null;

    // The key writes to the Log why the rows cannot go into a group.
    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    private void GroupItemsByKey()
    {
        if (GroupItemsRules.RefusalOf(selection.SelectedNodes, selection.SelectedNode) is { } refusal)
        {
            log.Warning(refusal);
            return;
        }

        GroupItems();
    }

    [RelayCommand(CanExecute = nameof(CanRenameSelected))]
    private void RenameSelected()
    {
        if (selection.TargetNode is { Item: not null } node)
            views.ActiveView()?.StartRename(node);
    }

    private bool CanRenameSelected() => selection.TargetNode?.Item is not null;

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

    private bool CanRunTreeKey() => keyRules.CanRunTreeKey();

    private TargetPlace? PlaceOfTarget() => TargetPlace.Of(selection.TargetNode?.Owner, selection.TargetNode?.Item);

    private void OnSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TreeSelection.TargetNode))
            RefreshCommands();
    }
}
