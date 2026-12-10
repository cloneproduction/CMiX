// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Prefabs.Managers
{
    public partial class PrefabManager : ReceivableControl, IControl, IDisposable
    {
        public PrefabManager(CollectionManager collection,
                             ControlFactory controlFactory,
                             ListMessageApplier messageHandler,
                             ItemListFactory listFor,
                             ControlRegistry registry,
                             GenericValue<bool> hidden,
                             UndoManager undoManager,
                             ManagerReorderFactory reorderFactory,
                             FactoryPresets factoryPresets)
        {
            ControlRepository = collection.ControlRepository;
            UndoManager = undoManager;
            Registry = registry;
            registry.Register(this);

            ID = collection.ManagerData.ID;
            _lastManagerId = collection.ManagerData.ID;
            Registry.Rekey(this, Guid.Empty, _lastManagerId);

            Collection = collection;
            _controlFactory = controlFactory;
            _factoryPresets = factoryPresets;
            Hidden = hidden;
            collection.Hidden = hidden;
            UpdateHiddenId();
            collection.ManagerData.IdChanged += OnManagerIdChanged;
            _messageHandler = messageHandler;
            _listFor = listFor;
            _list = listFor(collection);
            Collection.ManagerData.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ManagerData.SelectedItem))
                    OnPropertyChanged(nameof(SelectedItem));
            };
            Collection.ManagerData.Items.CollectionChanged += OnItemsChanged;

            AddItemCommand = new RelayCommand<Type>(AddItem);
            AddExistingItemCommand = new RelayCommand<IControl>(AddExistingItem);
            RemoveItemCommand = new RelayCommand<IControl>(RemoveItem);
            DuplicateItemCommand = new RelayCommand<IControl>(item => DuplicateItem(item));
            ClearSelectionCommand = new RelayCommand(ClearSelection);
            ResetItemCommand = new RelayCommand<IControl>(ResetItem);
            ManagerReorder = reorderFactory?.Invoke(ManagerData, MoveItem);
            RemoveEverywhereCommand = new RelayCommand<IControl>(RemoveEverywhere);
        }

        private readonly ControlFactory _controlFactory;
        private readonly FactoryPresets _factoryPresets;
        private readonly ListMessageApplier _messageHandler;
        private readonly ItemListFactory _listFor;
        private readonly IItemList _list;

        public ControlRepository ControlRepository { get; }
        public UndoManager UndoManager { get; }
        protected ControlRegistry Registry { get; }
        public Guid ID { get; set; }

        public CollectionManager Collection { get; set; }
        public IManagerReorder ManagerReorder { get; }

        [ObservableProperty]
        private bool isExpanded = true;

        public ManagerData ManagerData => Collection.ManagerData;

        // True when the whole list is hidden: nothing of it is drawn, and the items keep their own visibility (see VisibleItemsProcessor).
        public GenericValue<bool> Hidden { get; }

        // The ID of the hide value comes from the ID of the list, so every peer and every fresh project has the same one.
        private void UpdateHiddenId() => Hidden.ID = DerivedId.Of(ManagerData.ID, nameof(PrefabManagerModel.Hidden));

        private Guid _lastManagerId;

        // The manager answers to the id of its list, so the registry key follows that id.
        private void OnManagerIdChanged()
        {
            Registry.Rekey(this, _lastManagerId, ManagerData.ID);
            _lastManagerId = ManagerData.ID;
            UpdateHiddenId();
        }

        // The id of the composition that owns this manager. The manager gives this id to every item.
        public Guid CompositionID
        {
            get => Collection.CompositionID;
            set
            {
                Collection.CompositionID = value;
                foreach (var item in Collection.ManagerData.Items)
                    if (item is IHasCompositionID owned)
                        owned.CompositionID = value;
            }
        }

        // A list with no composition takes no composition from an item.
        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems == null || CompositionID == Guid.Empty) return;
            foreach (var item in e.NewItems)
                if (item is IHasCompositionID owned)
                    owned.CompositionID = CompositionID;
        }

        public ICommand AddItemCommand { get; }
        public ICommand AddExistingItemCommand { get; }
        public ICommand RemoveItemCommand { get; }
        public ICommand DuplicateItemCommand { get; }
        public ICommand ClearSelectionCommand { get; }
        public ICommand ResetItemCommand { get; }
        public ICommand RemoveEverywhereCommand { get; }

        public IControl SelectedItem
        {
            get => ManagerData.SelectedItem;
            set
            {
                if (ReferenceEquals(value, ManagerData.SelectedItem)) return;
                if (value == null) { ManagerData.ClearSelection(); return; }
                EnsureItemInCollection(value);
                if (Collection.ManagerData.Items.Contains(value))
                    SelectAt(Collection.ManagerData.Items.IndexOf(value));
            }
        }

        // The owner of the manager can refuse an existing control, for example a texture that would loop back to it.
        public Func<IControl, bool> CanAddExistingItem { get; set; }

        private void EnsureItemInCollection(IControl control)
        {
            if (Collection.ManagerData.Items.Contains(control)) return;
            if (CanAddExistingItem?.Invoke(control) == false) return;

            Run(new AddItemUndoCommand(_list, control, ManagerData.Items.Count));
        }

        public void ClearItems() => _list.ClearItems();

        public void AddItem(Type type)
        {
            var item = _controlFactory.Create(type);
            if (item == null) return;
            Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));
        }

        public void AddItemFromModel(IControlModel model) => _list.AddItemFromModel(model);

        // Adds a deep copy right after the source, with new ids and the next free name, as one undo step.
        // The copy shares the textures of the source (see CopyOf).
        // A source that is not in this list gives a copy at the end of the list.
        public IControl DuplicateItem(IControl source)
        {
            if (source == null || UndoManager.IsApplying) return null;

            var index = ManagerData.Items.IndexOf(source);
            var insertAt = index < 0 ? ManagerData.Items.Count : index + 1;

            var factory = _controlFactory;
            var copy = factory.Create(CopyOf(source));
            if (copy is IPrefab prefab)
            {
                // The rename is part of the copy: it sends no message and leaves no undo step of its own.
                var name = prefab.PrefabService.Name;
                var newName = factory.UniqueName(name.Value);
                using (name.SuppressSending())
                    name.Value = newName;
            }

            Run(new AddItemUndoCommand(_list, copy, insertAt));
            return copy;
        }

        // A composition is a new scene, so it gets its own textures.
        private IControlModel CopyOf(IControl source)
        {
            if (source is Composition)
                return ControlCloner.CloneWithNewGuids(source.ToModel());

            var textures = ControlRepository.Textures.Where(texture => texture != source).Select(texture => texture.ID);
            return ControlCloner.CloneSharing(source.ToModel(), textures);
        }

        // The add and the action are one undo step.
        public void AddItem(Type type, Action<IControl> afterAdd)
        {
            using (UndoManager.Capture())
            {
                var item = _controlFactory.Create(type);
                if (item == null) return;
                Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));
                afterAdd(item);
            }
        }

        public void AddExistingItem(IControl control)
        {
            EnsureItemInCollection(control);
            var index = Collection.ManagerData.Items.IndexOf(control);
            if (index >= 0)
                SelectAt(index);
        }

        public void RemoveItem(IControl control) => RemoveFrom(Collection, control);

        private void RemoveFrom(CollectionManager collectionManager, IControl control)
        {
            if (!collectionManager.ManagerData.Items.Contains(control)) return;
            Run(new RemoveItemUndoCommand(_listFor(collectionManager), control));
        }

        // A filter applies its first factory preset in place. Another control swaps in a fresh instance at the same position as one undoable remove and add.
        public void ResetItem(IControl control)
        {
            var index = IndexToReplace(control);
            if (index < 0) return;

            if (control is TextureFilterBase filter)
            {
                var firstPreset = _factoryPresets.For(filter.ToModel().GetType()).FirstOrDefault();
                if (firstPreset != null)
                {
                    ApplyPreset(filter, firstPreset);
                    return;
                }
            }

            SwapAt(index, control, _controlFactory.Create(control.GetType()));
        }

        // Changes the live filter to the preset as one undo step. The filter keeps its instance, its IDs, its name and its textures.
        public void ApplyPreset(TextureFilterBase filter, Preset preset)
        {
            if (preset == null) return;
            if (IndexToReplace(filter) < 0) return;

            var model = ApplyPresetRules.ModelFor(filter, preset);
            using (UndoManager.Capture())
            {
                Run(new SetPresetNameUndoCommand(filter, ((ITextureFilterModel)model).PresetName));
                filter.ApplyFrom(model);
            }
        }

        // Gives -1 when the control is not in this list or when an undo or a redo runs.
        private int IndexToReplace(IControl control)
        {
            if (control == null) return -1;
            if (UndoManager.IsApplying) return -1;

            return Collection.ManagerData.Items.IndexOf(control);
        }

        private void SwapAt(int index, IControl control, IControl replacement)
        {
            if (replacement == null) return;

            Run(new ReplaceItemUndoCommand(_list, control, replacement, index));
        }

        // Ends the manager's lifetime; called from the Dispose of the owning control.
        public void Dispose()
        {
            Collection.ManagerData.Items.CollectionChanged -= OnItemsChanged;
            Collection.ManagerData.IdChanged -= OnManagerIdChanged;
            ClearItems();
        }

        public void RemoveEverywhere(IControl control)
        {
            control ??= SelectedItem;
            using (UndoManager.Capture())
            {
                foreach (var collectionManager in Collection.ControlRepository.GetCollectionManagers(control))
                    RemoveFrom(collectionManager, control);
            }
        }

        // Moves an item to a new index as one undoable step that peers also see. Does nothing for a bad index.
        public void MoveItemTo(IControl item, int newIndex) =>
            MoveItem(ManagerData.Items.IndexOf(item), newIndex);

        public void MoveItem(int oldIndex, int newIndex)
        {
            var count = ManagerData.Items.Count;
            if (oldIndex < 0 || oldIndex == newIndex || newIndex < 0 || newIndex >= count) return;

            Run(new MoveItemUndoCommand(_list, oldIndex, newIndex));
        }

        // Moves an item from the source list into this list as one undo step. The result gives the items that block it.
        public MoveResult MoveItemToManager(IControl item, PrefabManager source, int index)
        {
            if (item == null || source == null || ReferenceEquals(source, this) || UndoManager.IsApplying
                || !source.ManagerData.Items.Contains(item)
                || CanAddExistingItem?.Invoke(item) == false)
                return MoveResult.None;

            if (item is IMoveRestricted restricted)
            {
                var blocking = restricted.GetItemsBlockingMove(source.ManagerData.Items);
                if (blocking.Count > 0)
                    return MoveResult.BlockedBy(blocking);
            }

            using (UndoManager.Capture())
            {
                // The item enters this list before it leaves the source, so it is never orphaned.
                Run(new AddItemUndoCommand(_list, item, Math.Clamp(index, 0, ManagerData.Items.Count)));
                source.RemoveItem(item);
            }

            return MoveResult.Done;
        }

        private void Run(IUndoCommand command)
        {
            command.Execute();
            UndoManager.Push(command);
        }

        public void ClearSelection()
        {
            if (ManagerData.Items.IndexOf(ManagerData.SelectedItem) < 0) { _list.ClearSelection(); return; }
            Run(new ClearSelectionUndoCommand(_list));
        }

        public void SelectAt(int index)
        {
            var previousItem = ManagerData.SelectedItem;
            var target = index >= 0 && index < ManagerData.Items.Count ? ManagerData.Items[index] : null;
            if (ReferenceEquals(previousItem, target)) return;
            if (previousItem == null) { _list.SelectAt(index); return; }
            Run(new SelectItemUndoCommand(_list, index));
        }

        public void LoadItem(IControlModel controlModel) => Collection.LoadItem(controlModel);

        public void LoadFrom(PrefabManagerModel model)
        {
            FromModel(model);
            foreach (var item in model.ManagerData.Items)
                LoadItem(item);
            ManagerData.SelectAt(model.ManagerData.SelectedIndex);
        }

        // Removes every item and adds the items of the model, as undo steps that go on the wire.
        public void ApplyFrom(PrefabManagerModel model)
        {
            foreach (var item in ManagerData.Items.ToList())
                RemoveItem(item);
            foreach (var itemModel in model.ManagerData.Items)
            {
                var item = _controlFactory.Create(itemModel);
                if (item == null) continue;
                Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));
            }
        }

        public override void Receive(IMessage message)
        {
            if (message is not IListMessage)
                return;
            using (SuppressSending())
                _messageHandler.Handle(Collection, message);
        }

        public IControlModel ToModel() => new PrefabManagerModel
        {
            ID = ManagerData.ID,
            Hidden = (GenericValueModel<bool>)Hidden.ToModel(),
            ManagerData = new ManagerDataModel
            {
                ID = ManagerData.ID,
                SelectedIndex = ManagerData.SelectedIndex,
                Items = new Collection<IControlModel>(
                    ManagerData.Items
                        .Where(c => Collection.ControlRepository.HasCollectionManagers(c))
                        .Select(c => c.ToModel())
                        .ToList()
                )
            }
        };

        public void FromModel(IControlModel model)
        {
            var m = (PrefabManagerModel)model;
            ManagerData.ID = m.ManagerData.ID;
            if (m.Hidden != null)
                Hidden.FromModel(m.Hidden);
            UpdateHiddenId();
        }
    }
}
