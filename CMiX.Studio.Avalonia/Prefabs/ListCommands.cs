// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Prefabs;

// The commands of one list for its views. It lives as long as its list, so its subscriptions need no end.
public sealed partial class ListCommands
{
    private readonly PrefabManager list;

    public ListCommands(PrefabManager list)
    {
        this.list = list;
        list.ManagerData.PropertyChanged += OnManagerDataChanged;
        list.ManagerData.Items.CollectionChanged += OnItemsChanged;
    }

    public ICommand Of(ListAction action) => action switch
    {
        ListAction.AddItem => AddItemCommand,
        ListAction.AddExistingItem => AddExistingItemCommand,
        ListAction.RemoveItem => RemoveItemCommand,
        ListAction.RemoveEverywhere => RemoveEverywhereCommand,
        ListAction.MoveItemUp => MoveItemUpCommand,
        ListAction.MoveItemDown => MoveItemDownCommand,
        ListAction.DuplicateItem => DuplicateItemCommand,
        ListAction.ClearSelection => ClearSelectionCommand,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    [RelayCommand]
    private void AddItem(Type type) => list.Edits.AddItem(type);

    [RelayCommand]
    private void AddExistingItem(IControl control) => list.Edits.AddExistingItem(control);

    [RelayCommand(CanExecute = nameof(CanRemoveItem))]
    private void RemoveItem(IControl? item) => list.Edits.RemoveItem(item);

    private bool CanRemoveItem(IControl? item) => list.CanRemoveItem(item);

    [RelayCommand]
    private void RemoveEverywhere(IControl? item) => list.Edits.RemoveEverywhere(item);

    [RelayCommand(CanExecute = nameof(CanMoveItemUp))]
    private void MoveItemUp(IControl? item) => list.Edits.MoveItemUp(item);

    private bool CanMoveItemUp(IControl? item) => list.CanMoveItemUp(item);

    [RelayCommand(CanExecute = nameof(CanMoveItemDown))]
    private void MoveItemDown(IControl? item) => list.Edits.MoveItemDown(item);

    private bool CanMoveItemDown(IControl? item) => list.CanMoveItemDown(item);

    [RelayCommand(CanExecute = nameof(CanDuplicateItem))]
    private void DuplicateItem(IControl? item) => list.Edits.DuplicateItem(item);

    private bool CanDuplicateItem(IControl? item) => list.CanDuplicateItem(item);

    [RelayCommand]
    private void ClearSelection() => list.ClearSelection();

    private void OnManagerDataChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ManagerData.SelectedItem))
            NotifyItemCommands();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => NotifyItemCommands();

    // The commands of an item ask again if they can act on it.
    private void NotifyItemCommands()
    {
        DuplicateItemCommand.NotifyCanExecuteChanged();
        MoveItemUpCommand.NotifyCanExecuteChanged();
        MoveItemDownCommand.NotifyCanExecuteChanged();
        RemoveItemCommand.NotifyCanExecuteChanged();
    }
}
