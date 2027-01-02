// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;

namespace CMiX.Core.Prefabs.Visibility;

// Keeps the ids of the visible controls. It reads the repository and does not change it.
// A control is hidden when its Hidden is true, or when a list that holds it has a soloed item and the control is not soloed.
// VisibleIds and the set of the controls that solo mutes are new after each change, so another thread can read them without a lock.
public class VisibilityProcessor
{
    private readonly ControlRepository repository;
    private readonly CollectionTracker<IPrefab> tracker;
    private readonly Dictionary<Guid, IPrefab> prefabs = [];
    private readonly HashSet<ManagerData> listenedLists = [];
    private IReadOnlySet<Guid> mutedBySolo = new HashSet<Guid>();
    private int holds;
    private bool isStale;

    public VisibilityProcessor(ControlRepository repository)
    {
        this.repository = repository;
        tracker = new CollectionTracker<IPrefab>(repository.Controls, Add, Remove, Refresh);
        tracker.Start();
        repository.ListsChanged += Refresh;
        Refresh();
    }

    public IReadOnlyList<Guid> VisibleIds { get; private set; } = [];

    // The count of the refreshes. It changes before Changed is raised, so a reader that keeps it knows that its copy is old.
    public int Version { get; private set; }

    // Raised after VisibleIds changed.
    public event Action Changed;

    // True only for a prefab that is hidden or muted by solo. An unknown id is not hidden.
    public bool IsHidden(Guid controlId) =>
        prefabs.TryGetValue(controlId, out var prefab) && (prefab.Hidden.Value || mutedBySolo.Contains(controlId));

    // True when a sibling is soloed and the control is not. The Hidden of the control does not change.
    public bool IsMutedBySolo(Guid controlId) => mutedBySolo.Contains(controlId);

    // Holds the refresh until the last hold ends, then refreshes one time. VisibleIds and the solo mute keep their old state in a hold.
    public IDisposable Hold()
    {
        holds++;
        return new HoldScope(this);
    }

    private void Release()
    {
        holds--;
        if (holds > 0 || !isStale)
            return;

        isStale = false;
        Refresh();
    }

    private void Add(IPrefab prefab)
    {
        if (prefab.Hidden is null || prefab.Solo is null || !prefabs.TryAdd(prefab.ID, prefab))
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
        if (holds > 0)
        {
            isStale = true;
            return;
        }

        UpdateMutedBySolo();
        VisibleIds = prefabs.Keys.Where(id => !IsHidden(id)).ToArray();
        Version++;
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

    private sealed class HoldScope : IDisposable
    {
        private readonly VisibilityProcessor processor;
        private bool isDisposed;

        public HoldScope(VisibilityProcessor processor) => this.processor = processor;

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            processor.Release();
        }
    }
}
