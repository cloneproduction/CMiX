// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.ComponentModel;
using CMiX.Core.Factories;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Persistence;
using CMiX.Foundation.Prefabs;
using CMiX.Foundation.Undo;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Prefabs.Managers;

public partial class PrefabManager : ReceivableControl, IControl, ILoadableList, IDisposable
{
    public PrefabManager(CollectionManager collection,
                         ItemListFactory listFor,
                         ListEditsFactory editsFor,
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
        _origins = origins;
        collection.ManagerData.IdChanged += OnManagerIdChanged;
        _list = listFor(collection);
        Edits = editsFor(this, _list);
        collection.ManagerData.PropertyChanged += OnManagerDataChanged;
    }

    private readonly ChangeOrigins _origins;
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

    // The edits of the list that are undo steps.
    public ListEdits Edits { get; }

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
        if (e.PropertyName == nameof(ManagerData.SelectedItem))
            OnPropertyChanged(nameof(SelectedItem));
    }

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
            Edits.AddExistingItem(value);
        }
    }

    // The owner of the manager can refuse an existing control, for example a texture that would loop back to it.
    public Func<IControl, bool> CanAddExistingItem { get; set; }

    public void ClearItems() => _list.ClearItems();

    public void AddItem(Type type) => Edits.AddItem(type);

    public void AddItemFromModel(IControlModel model) => _list.AddItemFromModel(model);

    public IControl DuplicateItem(IControl source) => Edits.DuplicateItem(source);

    public void AddItem(Type type, Action<IControl> afterAdd) => Edits.AddItem(type, afterAdd);

    public void AddItemAt(Type type, int index, Action<IControl> afterAdd) => Edits.AddItemAt(type, index, afterAdd);

    public void AddExistingItem(IControl control) => Edits.AddExistingItem(control);

    public void RemoveItem(IControl control) => Edits.RemoveItem(control);

    public bool CanRemoveItem(IControl control) => Collection.ManagerData.Items.Contains(control);

    // Ends the list together with the item that owns it.
    public void Dispose()
    {
        Collection.ManagerData.IdChanged -= OnManagerIdChanged;
        Collection.ManagerData.PropertyChanged -= OnManagerDataChanged;
        using (_origins.Enter(ChangeOrigin.Load))
            ClearItems();
    }

    public void RemoveEverywhere(IControl control) => Edits.RemoveEverywhere(control);

    public void MoveItemTo(IControl item, int newIndex) => Edits.MoveItemTo(item, newIndex);

    public void MoveItemUp(IControl item) => Edits.MoveItemUp(item);

    public void MoveItemDown(IControl item) => Edits.MoveItemDown(item);

    public bool CanMoveItemUp(IControl item) => ManagerData.Items.IndexOf(item) > 0;

    public bool CanMoveItemDown(IControl item)
    {
        var index = ManagerData.Items.IndexOf(item);
        return index >= 0 && index < ManagerData.Items.Count - 1;
    }

    public void MoveItem(int oldIndex, int newIndex) => Edits.MoveItem(oldIndex, newIndex);

    public MoveResult MoveItemToManager(IControl item, PrefabManager source, int index) => Edits.MoveItemToManager(item, source, index);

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
