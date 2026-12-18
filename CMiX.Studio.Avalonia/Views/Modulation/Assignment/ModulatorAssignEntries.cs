// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // The entries of the menu of ButtonModulatorAssign: each output of each modulator of the manager, then Unassign.
    // Items is one collection for the whole life of the menu: a new ItemsSource would not refresh the open menu.
    public sealed class ModulatorAssignEntries : ObservableObject
    {
        private PrefabManager? _manager;
        private IModulatorBindable? _bindable;
        private INotifyCollectionChanged? _watchedItems;

        public ObservableCollection<ModulatorOutputChoice> Items { get; } = new();

        // The modulators come from this manager. A change of its items builds the entries again.
        public void Watch(PrefabManager? manager)
        {
            Unwatch();
            _manager = manager;
            _watchedItems = manager?.ManagerData?.Items;
            if (_watchedItems is not null)
                _watchedItems.CollectionChanged += OnItemsChanged;
            Rebuild();
        }

        public void Unwatch()
        {
            if (_watchedItems is not null)
                _watchedItems.CollectionChanged -= OnItemsChanged;
            _watchedItems = null;
        }

        // The value that an entry assigns a modulator to. An entry shows whether it is the assigned one.
        public void ShowFor(IModulatorBindable? bindable)
        {
            _bindable = bindable;
            Rebuild();
        }

        // The view calls this when the menu opens, so the assigned entry is current.
        public void Rebuild()
        {
            Items.Clear();

            var items = _manager?.ManagerData?.Items;
            if (items is null)
                return;

            foreach (var choice in ModulatorOutputChoice.ForBindable(items, _bindable))
                Items.Add(choice);
        }

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();
    }
}
