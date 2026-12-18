// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.Specialized;

namespace CMiX.Core.Prefabs
{
    // Calls onAdded and onRemoved for each item of type T that enters or leaves the list, and onChanged after each change.
    public sealed class CollectionTracker<T> : IDisposable
    {
        private readonly INotifyCollectionChanged _list;
        private readonly Action<T> _onAdded;
        private readonly Action<T> _onRemoved;
        private readonly Action _onChanged;
        private readonly HashSet<T> _tracked = new();

        // The list is an observable collection: it gives its items and its changes.
        public CollectionTracker(INotifyCollectionChanged list, Action<T> onAdded, Action<T> onRemoved, Action onChanged)
        {
            _list = list;
            _onAdded = onAdded;
            _onRemoved = onRemoved;
            _onChanged = onChanged;
        }

        public CollectionTracker(INotifyCollectionChanged list, Action<T> onAdded, Action<T> onRemoved)
            : this(list, onAdded, onRemoved, null)
        {
        }

        // Adds the items that are in the list now, then follows its changes.
        public void Start()
        {
            AddAll((IEnumerable)_list);
            _list.CollectionChanged += OnCollectionChanged;
        }

        public void Dispose()
        {
            _list.CollectionChanged -= OnCollectionChanged;
            _tracked.Clear();
        }

        private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                foreach (var item in _tracked.ToList())
                    Remove(item);
                AddAll((IEnumerable)_list);
            }
            else if (e.Action != NotifyCollectionChangedAction.Move)
            {
                if (e.OldItems is not null)
                    foreach (var item in e.OldItems.OfType<T>())
                        Remove(item);

                if (e.NewItems is not null)
                    AddAll(e.NewItems);
            }

            _onChanged?.Invoke();
        }

        private void AddAll(IEnumerable items)
        {
            foreach (var item in items.OfType<T>())
            {
                if (_tracked.Add(item))
                    _onAdded(item);
            }
        }

        private void Remove(T item)
        {
            if (_tracked.Remove(item))
                _onRemoved(item);
        }
    }
}
