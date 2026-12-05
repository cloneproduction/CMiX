// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // An entry of the live snapshot with the counts of its visible entries, as TreeLayout gives them.
    public sealed class TreeCountedEntry
    {
        private readonly int[] countsBefore;

        private TreeCountedEntry(TreeEntry entry, int index, IReadOnlyList<TreeCountedEntry> children, int[] countsBefore)
        {
            Entry = entry;
            Index = index;
            Children = children;
            this.countsBefore = countsBefore;
        }

        public TreeEntry Entry { get; }

        public object Model => Entry.Key.Model;

        // The index of the entry in the children of its parent.
        public int Index { get; }

        public IReadOnlyList<TreeCountedEntry> Children { get; }

        // The entry and the entries that show under it, when the entry shows.
        public int Count => 1 + (Entry.IsExpanded ? countsBefore[^1] : 0);

        // The entries that the children before the index show.
        public int CountBefore(int index) => countsBefore[index];

        public static TreeCountedEntry Of(TreeEntry entry, int index)
        {
            var children = entry.Children.Select(Of).ToArray();
            return new TreeCountedEntry(entry, index, children, CountsBeforeOf(children));
        }

        private static int[] CountsBeforeOf(IReadOnlyList<TreeCountedEntry> children)
        {
            var counts = new int[children.Count + 1];
            for (var index = 0; index < children.Count; index++)
                counts[index + 1] = counts[index] + children[index].Count;

            return counts;
        }
    }
}
