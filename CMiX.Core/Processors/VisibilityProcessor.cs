// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Components;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Processors
{
    // Keeps the ids of the visible controls. It reads the repository and does not change it.
    // A control is hidden when its Visibility hides it, or when a list that holds it has a soloed item and the control is not soloed.
    // VisibleIds and the set of the controls that solo mutes are new after each change, so another thread can read them without a lock.
    public class VisibilityProcessor
    {
        private readonly ControlRepository repository;
        private readonly Dictionary<Guid, VisibilityComponent> components = new();
        private readonly HashSet<ManagerData> listenedLists = new();
        private IReadOnlySet<Guid> mutedBySolo = new HashSet<Guid>();

        public VisibilityProcessor(ControlRepository repository)
        {
            this.repository = repository;

            foreach (var prefab in repository.Controls.OfType<IPrefab>())
                Add(prefab);
            Refresh();

            repository.Controls.CollectionChanged += OnControlsChanged;
        }

        public IReadOnlyList<Guid> VisibleIds { get; private set; } = Array.Empty<Guid>();

        // Raised after VisibleIds changed.
        public event Action Changed;

        public bool IsVisible(Guid controlId) =>
            components.TryGetValue(controlId, out var component) && component.IsVisible && !mutedBySolo.Contains(controlId);

        // True only for a prefab that is hidden or muted by solo. An unknown id is not hidden.
        public bool IsHidden(Guid controlId) =>
            components.TryGetValue(controlId, out var component) && (!component.IsVisible || mutedBySolo.Contains(controlId));

        // True when a sibling is soloed and the control is not. The Visibility of the control does not change.
        public bool IsMutedBySolo(Guid controlId) => mutedBySolo.Contains(controlId);

        private void OnControlsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                foreach (var component in components.Values)
                {
                    component.Visible.PropertyChanged -= OnVisibleChanged;
                    component.Solo.PropertyChanged -= OnVisibleChanged;
                }
                components.Clear();

                foreach (var prefab in repository.Controls.OfType<IPrefab>())
                    Add(prefab);
            }

            if (e.OldItems != null)
                foreach (var prefab in e.OldItems.OfType<IPrefab>())
                    Remove(prefab);

            if (e.NewItems != null)
                foreach (var prefab in e.NewItems.OfType<IPrefab>())
                    Add(prefab);

            Refresh();
        }

        private void Add(IPrefab prefab)
        {
            var visible = prefab.PrefabService?.Visibility;
            var solo = prefab.PrefabService?.Solo;
            if (visible == null || solo == null || components.ContainsKey(prefab.ID))
                return;

            components[prefab.ID] = new VisibilityComponent(prefab.ID, visible, solo);
            visible.PropertyChanged += OnVisibleChanged;
            solo.PropertyChanged += OnVisibleChanged;
        }

        private void Remove(IPrefab prefab)
        {
            if (!components.Remove(prefab.ID, out var component))
                return;

            component.Visible.PropertyChanged -= OnVisibleChanged;
            component.Solo.PropertyChanged -= OnVisibleChanged;
        }

        private void OnVisibleChanged(object sender, PropertyChangedEventArgs e) => Refresh();

        private void OnListChanged(object sender, NotifyCollectionChangedEventArgs e) => Refresh();

        private void Refresh()
        {
            var soloedItems = components.Values
                .Where(component => component.IsSoloed)
                .Select(component => repository.GetControl(component.ControlId))
                .Where(control => control != null)
                .ToList();
            ListenTo(ListsOf(soloedItems));
            mutedBySolo = SiblingsOf(soloedItems);
            VisibleIds = components.Values.Where(component => component.IsVisible && !mutedBySolo.Contains(component.ControlId)).Select(component => component.ControlId).ToArray();
            Changed?.Invoke();
        }

        // The lists that a soloed item is added to, before the item is in their items.
        private HashSet<ManagerData> ListsOf(IEnumerable<IControl> soloedItems) =>
            soloedItems.SelectMany(repository.GetCollectionManagers).Select(collection => collection.ManagerData).ToHashSet();

        private HashSet<Guid> SiblingsOf(IEnumerable<IControl> soloedItems)
        {
            var muted = new HashSet<Guid>();
            foreach (var soloedItem in soloedItems)
            {
                foreach (var collection in repository.GetCollectionManagers(soloedItem))
                {
                    var items = collection.ManagerData.Items;
                    if (!items.Contains(soloedItem))
                        continue;

                    foreach (var item in items)
                        muted.Add(item.ID);
                }
            }

            muted.RemoveWhere(id => components.TryGetValue(id, out var component) && component.IsSoloed);
            return muted;
        }

        // Listens to the items of the lists that hold a solo, so an item added, removed or moved there refreshes the result.
        private void ListenTo(HashSet<ManagerData> lists)
        {
            foreach (var list in listenedLists.Where(list => !lists.Contains(list)).ToList())
            {
                list.Items.CollectionChanged -= OnListChanged;
                listenedLists.Remove(list);
            }

            foreach (var list in lists)
            {
                if (listenedLists.Add(list))
                    list.Items.CollectionChanged += OnListChanged;
            }
        }
    }
}
