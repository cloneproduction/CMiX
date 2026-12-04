// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;

namespace CMiX.Core.Assets
{
    public class SortableObservableCollection<T> : ObservableCollection<T>
    {
        public SortableObservableCollection() : base() { }
        public SortableObservableCollection(List<T> l) : base(l) { }
        public SortableObservableCollection(IEnumerable<T> l) : base(l) { }

        // Sorts the items by the key, in ascending order.
        public void Sort<TKey>(Func<T, TKey> keySelector)
        {
            InternalSort(Items.OrderBy(keySelector));
        }

        // Sorts the items by the key and the comparer, in ascending order.
        public void Sort<TKey>(Func<T, TKey> keySelector, IComparer<TKey> comparer)
        {
            InternalSort(Items.OrderBy(keySelector, comparer));
        }

        // Inserts the item at the place that keeps the sorted order.
        public void AddSorted<TKey>(T item, Func<T, TKey> keySelector)
        {
            var comparer = Comparer<TKey>.Default;
            var key = keySelector(item);

            int low = 0;
            int high = Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                // Items with an equal key keep the order they were added in, which is what a
                // stable OrderBy over the whole collection would have produced.
                if (comparer.Compare(keySelector(Items[middle]), key) <= 0)
                    low = middle + 1;
                else
                    high = middle;
            }

            Insert(low, item);
        }

        private void InternalSort(IEnumerable<T> sortedItems)
        {
            var sortedItemsList = sortedItems.ToList();
            var comparer = EqualityComparer<T>.Default;

            for (int targetIndex = 0; targetIndex < sortedItemsList.Count; targetIndex++)
            {
                var item = sortedItemsList[targetIndex];

                // Items already in place are skipped, so a collection that is still sorted costs
                // one comparison per item and raises no collection changed event at all.
                if (comparer.Equals(Items[targetIndex], item))
                    continue;

                var currentIndex = IndexOf(item);
                if (currentIndex >= 0)
                    Move(currentIndex, targetIndex);
            }
        }
    }
}
