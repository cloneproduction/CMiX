// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Foundation;
using CMiX.Foundation.Persistence;
using CMiX.Foundation.Prefabs;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Prefabs.Managers;

// The edits of one list. Each edit is one undo step. The list gives the rules.
public sealed class ListEdits
{
    private readonly PrefabManager _list;
    private readonly IItemList _items;
    private readonly ItemListFactory _listFor;
    private readonly ControlFactory _controlFactory;
    private readonly PrefabNames _prefabNames;
    private readonly ChangeOrigins _origins;

    public ListEdits(PrefabManager list, IItemList items, ItemListFactory listFor, ControlFactory controlFactory,
                     PrefabNames prefabNames, ChangeOrigins origins)
    {
        _list = list;
        _items = items;
        _listFor = listFor;
        _controlFactory = controlFactory;
        _prefabNames = prefabNames;
        _origins = origins;
    }

    public void AddItem(Type type) => AddItem(type, _ => { });

    public void AddItem(Type type, Action<IControl> afterAdd) => AddItemAt(type, _list.ManagerData.Items.Count, afterAdd);

    // The add and the action are one undo step.
    public void AddItemAt(Type type, int index, Action<IControl> afterAdd)
    {
        using (_list.Transactions.Begin())
        {
            var item = _controlFactory.Create(type);
            if (item is null)
                return;
            _list.Transactions.Run(new AddItemUndoCommand(_items, item, index));
            afterAdd(item);
        }
    }

    public void AddExistingItem(IControl control)
    {
        EnsureItemInCollection(control);
        var index = _list.ManagerData.Items.IndexOf(control);
        if (index >= 0)
            _list.SelectAt(index);
    }

    public void RemoveItem(IControl control) => RemoveFrom(_list.Collection, control);

    // Adds a deep copy right after the source, with new ids and the next free name, as one undo step.
    // The copy shares the textures of the source (see CopyOf).
    // A source that is not in this list gives a copy at the end of the list.
    public IControl DuplicateItem(IControl source)
    {
        if (source is null)
            return null;

        var index = _list.ManagerData.Items.IndexOf(source);
        var insertAt = index < 0 ? _list.ManagerData.Items.Count : index + 1;

        var copy = _controlFactory.Create(CopyOf(source));
        if (copy is IPrefab prefab)
        {
            // The rename is part of the copy: it sends no message and leaves no undo step of its own.
            var name = prefab.Name;
            var newName = _prefabNames.UniqueName(name.Value);
            using (_origins.Enter(ChangeOrigin.Load))
                name.Value = newName;
        }

        _list.Transactions.Run(new AddItemUndoCommand(_items, copy, insertAt));
        return copy;
    }

    public void RemoveEverywhere(IControl control)
    {
        control ??= _list.SelectedItem;
        using (_list.Transactions.Begin())
        {
            foreach (var collectionManager in _list.ControlRepository.GetCollectionManagers(control))
                RemoveFrom(collectionManager, control);
        }
    }

    // Moves an item to a new index as one undoable step that peers also see. Does nothing for a bad index.
    public void MoveItemTo(IControl item, int newIndex) =>
        MoveItem(_list.ManagerData.Items.IndexOf(item), newIndex);

    public void MoveItemUp(IControl item) => MoveItemTo(item, _list.ManagerData.Items.IndexOf(item) - 1);

    public void MoveItemDown(IControl item) => MoveItemTo(item, _list.ManagerData.Items.IndexOf(item) + 1);

    public void MoveItemToTop(IControl item) => MoveItemTo(item, 0);

    public void MoveItemToBottom(IControl item) => MoveItemTo(item, _list.ManagerData.Items.Count - 1);

    public void MoveItem(int oldIndex, int newIndex)
    {
        var count = _list.ManagerData.Items.Count;
        if (oldIndex < 0 || oldIndex == newIndex || newIndex < 0 || newIndex >= count)
            return;

        _list.Transactions.Run(new MoveItemUndoCommand(_items, oldIndex, newIndex));
    }

    // Moves an item from the source list into this list as one undo step. The result gives the items that block it.
    // On an error the item stays in the source list only.
    public MoveResult MoveItemToManager(IControl item, PrefabManager source, int index)
    {
        if (item is null || source is null || ReferenceEquals(source, _list)
            || !source.ManagerData.Items.Contains(item)
            || _list.CanAddExistingItem?.Invoke(item) == false)
            return MoveResult.None;

        if (item is IMoveRestricted restricted)
        {
            var blocking = restricted.GetItemsBlockingMove(source.ManagerData.Items);
            if (blocking.Count > 0)
                return MoveResult.BlockedBy(blocking);
        }

        using (var transaction = _list.Transactions.Begin())
        {
            try
            {
                // The item enters this list before it leaves the source, so it is never orphaned.
                _list.Transactions.Run(new AddItemUndoCommand(_items, item, Math.Clamp(index, 0, _list.ManagerData.Items.Count)));
                source.Edits.RemoveItem(item);
            }
            catch
            {
                transaction.Revert();
                throw;
            }
        }

        return MoveResult.Done;
    }

    private void EnsureItemInCollection(IControl control)
    {
        if (_list.ManagerData.Items.Contains(control))
            return;
        if (_list.CanAddExistingItem?.Invoke(control) == false)
            return;

        _list.Transactions.Run(new AddItemUndoCommand(_items, control, _list.ManagerData.Items.Count));
    }

    private void RemoveFrom(CollectionManager collectionManager, IControl control)
    {
        if (!collectionManager.ManagerData.Items.Contains(control))
            return;
        _list.Transactions.Run(new RemoveItemUndoCommand(_listFor(collectionManager), control));
    }

    // The copy of a group shares nothing: each item in it is new.
    // Another copy shares the textures and the composables that the source wears.
    private IControlModel CopyOf(IControl source)
    {
        if (source is Composition)
            return ControlCloner.CloneWithNewGuids(source.ToModel());

        var textures = _list.ControlRepository.Textures.Where(texture => texture != source).Select(texture => texture.ID);
        var composables = _list.ControlRepository.Controls.Where(control => control is IComposable && control != source).Select(control => control.ID);
        return ControlCloner.CloneSharing(source.ToModel(), textures.Concat(composables));
    }
}
