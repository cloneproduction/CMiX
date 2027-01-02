// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CMiX.Foundation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Prefabs.Managers;

public class ManagerData : ObservableObject
{
    public ManagerData()
    {
        Items.CollectionChanged += OnItemsChanged;
    }

    // The count of the changes of Items. It changes before any other listener of Items runs, so a reader that keeps it knows that its copy of the items is old.
    public int ItemsVersion { get; private set; }

    private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        ItemsVersion++;
        OnPropertyChanged(nameof(SelectedIndex));
    }

    private Guid _id = Guid.NewGuid();

    public Guid ID
    {
        get => _id;
        set
        {
            if (_id == value)
                return;
            _id = value;
            IdChanged?.Invoke();
        }
    }

    // Raised when the ID changes, so what is derived from it (the hide value of the list) follows.
    public event Action IdChanged;
    public ObservableCollection<IControl> Items { get; } = [];

    private IControl _selectedItem;
    public IControl SelectedItem
    {
        get => _selectedItem;
        private set
        {
            if (!SetProperty(ref _selectedItem, value))
                return;
            OnPropertyChanged(nameof(SelectedIndex));
        }
    }

    public int SelectedIndex => SelectedItem is null ? -1 : Items.IndexOf(SelectedItem);

    public IControl FindById(Guid id) => Items.FirstOrDefault(item => item.ID == id);

    public IControl ItemAt(int index)
    {
        if (index < 0 || index >= Items.Count)
            return null;
        return Items[index];
    }

    // Insert, Remove and Move finish the change also when a listener throws.
    // The new item is selected.
    public void Insert(int index, IControl control)
    {
        try
        {
            Items.Insert(index, control);
        }
        finally
        {
            Select(control);
        }
    }

    // Returns the index the control had, or -1 when it is not in the list.
    // When the selected item is removed, the item before it is selected. For the first item, it is the next one.
    public int Remove(IControl control)
    {
        var index = Items.IndexOf(control);
        if (index < 0)
            return -1;

        try
        {
            if (ReferenceEquals(control, SelectedItem))
                SelectedItem = Items.Count == 1 ? null : Items[index == 0 ? 1 : index - 1];
        }
        finally
        {
            Items.RemoveAt(index);
        }

        return index;
    }

    // The selection stays on the moved item, also when a listener clears it during the move.
    public bool Move(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= Items.Count)
            return false;
        if (newIndex < 0 || newIndex >= Items.Count)
            return false;

        var selected = SelectedItem;
        try
        {
            Items.Move(oldIndex, newIndex);
        }
        finally
        {
            Select(selected);
        }

        return true;
    }

    // A control that is not in the list leaves nothing selected.
    public void Select(IControl control) => SelectedItem = control is not null && Items.Contains(control) ? control : null;

    public void SelectAt(int index) => Select(ItemAt(index));

    public void ClearSelection() => SelectedItem = null;
}
