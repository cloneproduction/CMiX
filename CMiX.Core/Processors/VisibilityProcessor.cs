// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Processors
{
    // Keeps the ids of the visible controls. It reads the repository and does not change it.
    // A control is hidden when its Hidden is true, or when a list that holds it has a soloed item and the control is not soloed.
    // VisibleIds and the set of the controls that solo mutes are new after each change, so another thread can read them without a lock.
    public class VisibilityProcessor
    {
        private readonly ControlRepository repository;
        private readonly CollectionTracker<IPrefab> tracker;
        private readonly Dictionary<Guid, IPrefab> prefabs = new();
        private readonly HashSet<ManagerData> listenedLists = new();
        private IReadOnlySet<Guid> mutedBySolo = new HashSet<Guid>();

        public VisibilityProcessor(ControlRepository repository)
        {
            this.repository = repository;
            tracker = new CollectionTracker<IPrefab>(repository.Controls, Add, Remove, Refresh);
            tracker.Start();
            repository.ListsChanged += Refresh;
            Refresh();
        }

        public IReadOnlyList<Guid> VisibleIds { get; private set; } = Array.Empty<Guid>();

        // Raised after VisibleIds changed.
        public event Action Changed;

        // True only for a prefab that is hidden or muted by solo. An unknown id is not hidden.
        public bool IsHidden(Guid controlId) =>
            prefabs.TryGetValue(controlId, out var prefab) && (prefab.Hidden.Value || mutedBySolo.Contains(controlId));

        // True when a sibling is soloed and the control is not. The Hidden of the control does not change.
        public bool IsMutedBySolo(Guid controlId) => mutedBySolo.Contains(controlId);

        private void Add(IPrefab prefab)
        {
            if (prefab.Hidden == null || prefab.Solo == null || !prefabs.TryAdd(prefab.ID, prefab))
                return;

            prefab.Hidden.PropertyChanged += OnVisibleChanged;
            prefab.Solo.PropertyChanged += OnVisibleChanged;
        }

        private void Remove(IPrefab removed)
        {
            if (!prefabs.Remove(removed.ID, out var prefab))
                return;

            prefab.Hidden.PropertyChanged -= OnVisibleChanged;
            prefab.Solo.PropertyChanged -= OnVisibleChanged;
        }

        private void OnVisibleChanged(object sender, PropertyChangedEventArgs e) => Refresh();

        private void OnListChanged(object sender, NotifyCollectionChangedEventArgs e) => Refresh();

        private void Refresh()
        {
            UpdateMutedBySolo();
            VisibleIds = prefabs.Keys.Where(id => !IsHidden(id)).ToArray();
            Changed?.Invoke();
        }

        private void UpdateMutedBySolo()
        {
            var soloed = prefabs.Values.Where(prefab => prefab.Solo.Value).ToHashSet<IControl>();
            var lists = soloed.SelectMany(repository.GetCollectionManagers).Select(collection => collection.ManagerData).ToHashSet();
            ListenTo(lists);

            // The repository can give a list that does not hold the soloed item, so the items decide.
            mutedBySolo = lists
                .Where(list => list.Items.Any(soloed.Contains))
                .SelectMany(list => list.Items)
                .Where(item => !soloed.Contains(item))
                .Select(item => item.ID)
                .ToHashSet();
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
