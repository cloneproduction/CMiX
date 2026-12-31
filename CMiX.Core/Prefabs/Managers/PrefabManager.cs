// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Persistence;
using CMiX.Foundation.Prefabs;
using CMiX.Foundation.Undo;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Prefabs.Managers;

public partial class PrefabManager : ReceivableControl, IControl, ILoadableList, IDisposable
{
    public PrefabManager(CollectionManager collection,
                         ControlFactory controlFactory,
                         PrefabNames prefabNames,
                         ItemListFactory listFor,
                         ControlRegistry registry,
                         ChangeOrigins origins,
                         TransactionManager transactions)
    {
        ControlRepository = collection.ControlRepository;
        Transactions = transactions;
        Registry = registry;
        registry.Register(this);

        _lastManagerId = collection.ManagerData.ID;
        Registry.Rekey(this, Guid.Empty, _lastManagerId);

        Collection = collection;
        _controlFactory = controlFactory;
        _prefabNames = prefabNames;
        _origins = origins;
        collection.ManagerData.IdChanged += OnManagerIdChanged;
        _listFor = listFor;
        _list = listFor(collection);
        collection.ManagerData.PropertyChanged += OnManagerDataChanged;
        collection.ManagerData.Items.CollectionChanged += OnItemsChanged;

        _duplicateItemCommand = new RelayCommand<IControl>(item => DuplicateItem(item), CanDuplicateItem);
    }

    private readonly ControlFactory _controlFactory;
    private readonly PrefabNames _prefabNames;
    private readonly ChangeOrigins _origins;
    private readonly ItemListFactory _listFor;
    private readonly IItemList _list;

    public ControlRepository ControlRepository { get; }
    public TransactionManager Transactions { get; }
    protected ControlRegistry Registry { get; }
    // The manager has the ID of its list.
    public Guid ID
    {
        get => ManagerData.ID;
        set => ManagerData.ID = value;
    }

    public CollectionManager Collection { get; }

    [ObservableProperty]
    private bool isExpanded = true;

    public ManagerData ManagerData => Collection.ManagerData;

    public GenericValue<bool> Hidden => Collection.Hidden;

    private Guid _lastManagerId;

    // The manager answers to the id of its list, so the registry key follows that id.
    private void OnManagerIdChanged()
    {
        Registry.Rekey(this, _lastManagerId, ManagerData.ID);
        _lastManagerId = ManagerData.ID;
    }

    private void OnManagerDataChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ManagerData.SelectedItem))
            return;
        OnPropertyChanged(nameof(SelectedItem));
        NotifyItemCommands();
    }

    private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e) => NotifyItemCommands();

    // The commands of an item ask again if they can act on it.
    private void NotifyItemCommands()
    {
        _duplicateItemCommand.NotifyCanExecuteChanged();
        MoveItemUpCommand.NotifyCanExecuteChanged();
        MoveItemDownCommand.NotifyCanExecuteChanged();
        RemoveItemCommand.NotifyCanExecuteChanged();
    }

    private readonly RelayCommand<IControl> _duplicateItemCommand;

    public ICommand DuplicateItemCommand => _duplicateItemCommand;

    public bool CanDuplicateItem(IControl item) => item is not null;

    public IControl SelectedItem
    {
        get => ManagerData.SelectedItem;
        set
        {
            if (ReferenceEquals(value, ManagerData.SelectedItem))
                return;
            if (value is null)
            {
                ManagerData.ClearSelection();
                return;
            }
            EnsureItemInCollection(value);
            if (Collection.ManagerData.Items.Contains(value))
                SelectAt(Collection.ManagerData.Items.IndexOf(value));
        }
    }

    // The owner of the manager can refuse an existing control, for example a texture that would loop back to it.
    public Func<IControl, bool> CanAddExistingItem { get; set; }

    private void EnsureItemInCollection(IControl control)
    {
        if (Collection.ManagerData.Items.Contains(control))
            return;
        if (CanAddExistingItem?.Invoke(control) == false)
            return;

        Transactions.Run(new AddItemUndoCommand(_list, control, ManagerData.Items.Count));
    }

    public void ClearItems() => _list.ClearItems();

    [RelayCommand]
    public void AddItem(Type type) => AddItem(type, _ => { });

    public void AddItemFromModel(IControlModel model) => _list.AddItemFromModel(model);

    // Adds a deep copy right after the source, with new ids and the next free name, as one undo step.
    // The copy shares the textures of the source (see CopyOf).
    // A source that is not in this list gives a copy at the end of the list.
    public IControl DuplicateItem(IControl source)
    {
        if (source is null)
            return null;

        var index = ManagerData.Items.IndexOf(source);
        var insertAt = index < 0 ? ManagerData.Items.Count : index + 1;

        var copy = _controlFactory.Create(CopyOf(source));
        if (copy is IPrefab prefab)
        {
            // The rename is part of the copy: it sends no message and leaves no undo step of its own.
            var name = prefab.Name;
            var newName = _prefabNames.UniqueName(name.Value);
            using (_origins.Enter(ChangeOrigin.Load))
                name.Value = newName;
        }

        Transactions.Run(new AddItemUndoCommand(_list, copy, insertAt));
        return copy;
    }

    // The copy of a group shares nothing: each item in it is new.
    // Another copy shares the textures and the composables that the source wears.
    private IControlModel CopyOf(IControl source)
    {
        if (source is Composition)
            return ControlCloner.CloneWithNewGuids(source.ToModel());

        var textures = ControlRepository.Textures.Where(texture => texture != source).Select(texture => texture.ID);
        var composables = ControlRepository.Controls.Where(control => control is IComposable && control != source).Select(control => control.ID);
        return ControlCloner.CloneSharing(source.ToModel(), textures.Concat(composables));
    }

    public void AddItem(Type type, Action<IControl> afterAdd) => AddItemAt(type, ManagerData.Items.Count, afterAdd);

    // The add and the action are one undo step.
    public void AddItemAt(Type type, int index, Action<IControl> afterAdd)
    {
        using (Transactions.Begin())
        {
            var item = _controlFactory.Create(type);
            if (item is null)
                return;
            Transactions.Run(new AddItemUndoCommand(_list, item, index));
            afterAdd(item);
        }
    }

    [RelayCommand]
    public void AddExistingItem(IControl control)
    {
        EnsureItemInCollection(control);
        var index = Collection.ManagerData.Items.IndexOf(control);
        if (index >= 0)
            SelectAt(index);
    }

    [RelayCommand(CanExecute = nameof(CanRemoveItem))]
    public void RemoveItem(IControl control) => RemoveFrom(Collection, control);

    public bool CanRemoveItem(IControl control) => Collection.ManagerData.Items.Contains(control);

    private void RemoveFrom(CollectionManager collectionManager, IControl control)
    {
        if (!collectionManager.ManagerData.Items.Contains(control))
            return;
        Transactions.Run(new RemoveItemUndoCommand(_listFor(collectionManager), control));
    }

    // Ends the list together with the item that owns it.
    public void Dispose()
    {
        Collection.ManagerData.IdChanged -= OnManagerIdChanged;
        Collection.ManagerData.PropertyChanged -= OnManagerDataChanged;
        Collection.ManagerData.Items.CollectionChanged -= OnItemsChanged;
        using (_origins.Enter(ChangeOrigin.Load))
            ClearItems();
    }

    [RelayCommand]
    public void RemoveEverywhere(IControl control)
    {
        control ??= SelectedItem;
        using (Transactions.Begin())
        {
            foreach (var collectionManager in ControlRepository.GetCollectionManagers(control))
                RemoveFrom(collectionManager, control);
        }
    }

    // Moves an item to a new index as one undoable step that peers also see. Does nothing for a bad index.
    public void MoveItemTo(IControl item, int newIndex) =>
        MoveItem(ManagerData.Items.IndexOf(item), newIndex);

    [RelayCommand(CanExecute = nameof(CanMoveItemUp))]
    public void MoveItemUp(IControl item) => MoveItemTo(item, ManagerData.Items.IndexOf(item) - 1);

    [RelayCommand(CanExecute = nameof(CanMoveItemDown))]
    public void MoveItemDown(IControl item) => MoveItemTo(item, ManagerData.Items.IndexOf(item) + 1);

    public bool CanMoveItemUp(IControl item) => ManagerData.Items.IndexOf(item) > 0;

    public bool CanMoveItemDown(IControl item)
    {
        var index = ManagerData.Items.IndexOf(item);
        return index >= 0 && index < ManagerData.Items.Count - 1;
    }

    public void MoveItem(int oldIndex, int newIndex)
    {
        var count = ManagerData.Items.Count;
        if (oldIndex < 0 || oldIndex == newIndex || newIndex < 0 || newIndex >= count)
            return;

        Transactions.Run(new MoveItemUndoCommand(_list, oldIndex, newIndex));
    }

    // Moves an item from the source list into this list as one undo step. The result gives the items that block it.
    // On an error the item stays in the source list only.
    public MoveResult MoveItemToManager(IControl item, PrefabManager source, int index)
    {
        if (item is null || source is null || ReferenceEquals(source, this)
            || !source.ManagerData.Items.Contains(item)
            || CanAddExistingItem?.Invoke(item) == false)
            return MoveResult.None;

        if (item is IMoveRestricted restricted)
        {
            var blocking = restricted.GetItemsBlockingMove(source.ManagerData.Items);
            if (blocking.Count > 0)
                return MoveResult.BlockedBy(blocking);
        }

        using (var transaction = Transactions.Begin())
        {
            try
            {
                // The item enters this list before it leaves the source, so it is never orphaned.
                Transactions.Run(new AddItemUndoCommand(_list, item, Math.Clamp(index, 0, ManagerData.Items.Count)));
                source.RemoveItem(item);
            }
            catch
            {
                transaction.Revert();
                throw;
            }
        }

        return MoveResult.Done;
    }

    [RelayCommand]
    public void ClearSelection()
    {
        if (ManagerData.SelectedIndex < 0) { _list.ClearSelection(); return; }
        Transactions.Run(new ClearSelectionUndoCommand(_list));
    }

    public void SelectAt(int index)
    {
        var previousItem = ManagerData.SelectedItem;
        var target = ManagerData.ItemAt(index);
        if (ReferenceEquals(previousItem, target))
            return;
        if (previousItem is null) { _list.SelectAt(index); return; }
        Transactions.Run(new SelectItemUndoCommand(_list, index));
    }

    public void LoadItem(IControlModel controlModel) => Collection.LoadItem(controlModel);

    public void LoadFrom(PrefabManagerModel model)
    {
        FromModel(model);
        foreach (var item in model.ManagerData.Items)
            LoadItem(item);
        ManagerData.SelectAt(model.ManagerData.SelectedIndex);
    }

    void ILoadableList.LoadFrom(IControlModel saved) => LoadFrom((PrefabManagerModel)saved);

    public override void Receive(IMessage message) => ListMessageApplier.Handle(Collection, message);

    public IControlModel ToModel() => new PrefabManagerModel
    {
        Hidden = (GenericValueModel<bool>)Hidden.ToModel(),
        ManagerData = new ManagerDataModel
        {
            SelectedIndex = ManagerData.SelectedIndex,
            Items = new Collection<IControlModel>(
                ManagerData.Items
                    .Where(c => ControlRepository.HasCollectionManagers(c))
                    .Select(c => c.ToModel())
                    .ToList()
            )
        }
    };

    public void FromModel(IControlModel model)
    {
        var m = (PrefabManagerModel)model;
        if (m.Hidden is not null)
            Hidden.FromModel(m.Hidden);
    }
}
