// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Prefabs;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Prefabs.Managers;

public class CollectionSync : IItemList
{
    private readonly ControlMessenger _messenger;

    public CollectionSync(CollectionManager collection, ControlMessenger messenger)
    {
        Collection = collection;
        _messenger = messenger;
    }

    public CollectionManager Collection { get; }

    public int Count => Collection.ManagerData.Items.Count;

    public IControl SelectedItem => Collection.ManagerData.SelectedItem;

    public int SelectedIndex => Collection.ManagerData.SelectedIndex;

    public int IndexOf(IControl item) => Collection.ManagerData.Items.IndexOf(item);

    public void InsertItem(IControl item, int index)
    {
        try
        {
            Collection.InsertItem(item, index);
        }
        finally
        {
            SendAdd(item, IndexOf(item));
        }
    }

    public void RemoveItem(IControl item)
    {
        try
        {
            Collection.RemoveItem(item);
        }
        finally
        {
            SendRemove(item, Collection.ManagerData.SelectedIndex);
        }
    }

    public void Move(int oldIndex, int newIndex)
    {
        try
        {
            Collection.ManagerData.Move(oldIndex, newIndex);
        }
        finally
        {
            SendMove(oldIndex, newIndex);
        }
    }

    public void SelectAt(int index)
    {
        try
        {
            Collection.ManagerData.SelectAt(index);
        }
        finally
        {
            SendSelect(Collection.ManagerData.SelectedItem, index);
        }
    }

    public void ClearSelection()
    {
        try
        {
            Collection.ManagerData.ClearSelection();
        }
        finally
        {
            SendClearSelection();
        }
    }

    public void AddItemFromModel(IControlModel model)
    {
        Collection.AddItemFromModel(model);
        var item = Collection.ManagerData.SelectedItem;
        SendAdd(item, Collection.ManagerData.Items.IndexOf(item));
    }

    public void ClearItems()
    {
        var items = Collection.ManagerData.Items.ToList();
        Collection.ClearItems();
        foreach (var item in items)
            SendRemove(item, -1);
    }

    public void HoldItem(IControl item) => (item as Item)?.Hold();

    public void ReleaseItem(IControl item)
    {
        if (item is not Item held)
            return;
        held.EndHold();
        if (!held.IsHeld)
            Collection.ReleaseIfOrphaned(held);
    }

    private void SendAdd(IControl item, int index) =>
        _messenger.SendMessage(new MessageAddItem(Collection.ManagerData.ID, item?.ToModel(), index));

    private void SendRemove(IControl item, int selectedIndex) =>
        _messenger.SendMessage(new MessageRemoveItem(Collection.ManagerData.ID, item.ID, selectedIndex));

    private void SendMove(int oldIndex, int newIndex) =>
        _messenger.SendMessage(new MessageMoveItem(Collection.ManagerData.ID, oldIndex, newIndex));

    private void SendSelect(IControl item, int index) =>
        _messenger.SendMessage(new MessageSelectItem(Collection.ManagerData.ID, item?.ID ?? Guid.Empty, index));

    private void SendClearSelection() =>
        _messenger.SendMessage(new MessageClearSelection(Collection.ManagerData.ID));
}
