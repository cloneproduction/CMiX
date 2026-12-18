// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // The live entries of one drag, counted once. A slot then gets the place of the pressed entry of the block without a moved tree.
    public sealed class TreeCountedTree
    {
        private readonly Builder built;

        private TreeCountedTree(TreeCountedEntry root, TreeBlock block, TreeCountedEntry? countedPressed, TreeSizes sizes, Builder built)
        {
            Root = root;
            Block = block;
            CountedPressed = countedPressed;
            Sizes = sizes;
            this.built = built;
        }

        // The root is not an entry: its children are the roots of the snapshot.
        public TreeCountedEntry Root { get; }

        public TreeBlock Block { get; }

        // The counted entry of the pressed entry of the block.
        public TreeCountedEntry? CountedPressed { get; }

        public TreeSizes Sizes { get; }

        // Null when the move gives the source no visible entry, as TreeMove and TreeLayout.
        public TreePlace? PlaceOf(TreeSlot slot) => TreeMoveCount.Of(this, TreeMovePlan.Of(Block, slot)).Place();

        public TreeCountedEntry? ParentOf(TreeCountedEntry entry) => built.Parents.GetValueOrDefault(entry);

        public TreeCountedEntry? EntryOf(TreeEntryKey? key) => key is not null ? built.EntriesByKey.GetValueOrDefault(key) : null;

        // Only the entries that the move keeps: the entry of the source in the list that it leaves goes out, with its entries.
        public IEnumerable<TreeCountedEntry> EntriesOf(object model) => built.EntriesByModel.GetValueOrDefault(model) ?? Enumerable.Empty<TreeCountedEntry>();

        public IEnumerable<TreeCountedEntry> OwnersOf(PrefabManager list) => built.OwnersByList.GetValueOrDefault(list) ?? Enumerable.Empty<TreeCountedEntry>();

        // The first entry of the item of an entry of the block in the entry, also when it leaves.
        public TreeCountedEntry? EntryOfItemIn(TreeCountedEntry entry, object item) =>
            built.EntriesOfItems.GetValueOrDefault(entry)?.FirstOrDefault(child => ReferenceEquals(child.Model, item));

        public IReadOnlyList<PrefabManager> ListsOf(TreeCountedEntry owner) => built.ListsByOwner.GetValueOrDefault(owner) ?? Array.Empty<PrefabManager>();

        // The entries of the block in the lists that they leave, one per entry that shows a list.
        public IReadOnlyList<TreeCountedEntry> LeavingEntries => built.LeavingEntries;

        public static TreeCountedTree Of(TreeSnapshot snapshot, TreeEntry source, TreeSizes sizes) => Of(snapshot, TreeBlock.Of(source), sizes);

        public static TreeCountedTree Of(TreeSnapshot snapshot, TreeBlock block, TreeSizes sizes)
        {
            var root = TreeCountedEntry.Of(RootEntryOf(snapshot), 0);
            var built = new Builder(ListsByItemOf(block));
            built.AddKeptChildren(root);
            return new TreeCountedTree(root, block, built.EntriesByKey.GetValueOrDefault(block.Pressed.Key), sizes, built);
        }

        // An entry with no node leaves no list.
        private static IReadOnlyDictionary<object, object> ListsByItemOf(TreeBlock block)
        {
            var lists = new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
            foreach (var entry in block.Entries)
                if (entry.Node is { Item: { } item, Owner: { } list })
                    lists.TryAdd(item, list);

            return lists;
        }

        private static TreeEntry RootEntryOf(TreeSnapshot snapshot) =>
            new(new TreeEntryKey(snapshot, null), null, -1, IsCard: false, IsGroup: false, IsExpanded: true, snapshot.Roots);

        private sealed class Builder
        {
            private readonly IReadOnlyDictionary<object, object> listsByItem;

            public Builder(IReadOnlyDictionary<object, object> listsByItem)
            {
                this.listsByItem = listsByItem;
            }

            public Dictionary<TreeCountedEntry, TreeCountedEntry> Parents { get; } = new();

            public Dictionary<TreeEntryKey, TreeCountedEntry> EntriesByKey { get; } = new();

            public Dictionary<object, List<TreeCountedEntry>> EntriesByModel { get; } = new(ReferenceEqualityComparer.Instance);

            public Dictionary<object, List<TreeCountedEntry>> OwnersByList { get; } = new(ReferenceEqualityComparer.Instance);

            public Dictionary<TreeCountedEntry, IReadOnlyList<PrefabManager>> ListsByOwner { get; } = new();

            public List<TreeCountedEntry> LeavingEntries { get; } = new();

            public Dictionary<TreeCountedEntry, List<TreeCountedEntry>> EntriesOfItems { get; } = new();

            public void AddKeptChildren(TreeCountedEntry entry)
            {
                foreach (var child in entry.Children)
                {
                    AddChild(entry, child);
                    if (IsSourceIn(entry, child))
                    {
                        LeavingEntries.Add(child);
                        AddLeavingChildren(child);
                        continue;
                    }

                    AddKept(child);
                    AddKeptChildren(child);
                }
            }

            private void AddLeavingChildren(TreeCountedEntry entry)
            {
                foreach (var child in entry.Children)
                {
                    AddChild(entry, child);
                    AddLeavingChildren(child);
                }
            }

            private void AddChild(TreeCountedEntry entry, TreeCountedEntry child)
            {
                Parents.Add(child, entry);
                EntriesByKey.Add(child.Entry.Key, child);
                if (listsByItem.ContainsKey(child.Model))
                    AddTo(EntriesOfItems, entry, child);
            }

            private void AddKept(TreeCountedEntry entry)
            {
                AddTo(EntriesByModel, entry.Model, entry);
                var lists = TreeEntryLists.Of(entry.Entry);
                if (lists.Count == 0)
                    return;

                ListsByOwner.Add(entry, lists);
                foreach (var list in lists)
                    AddTo(OwnersByList, list, entry);
            }

            private bool IsSourceIn(TreeCountedEntry entry, TreeCountedEntry child) =>
                listsByItem.TryGetValue(child.Model, out var list) && ReferenceEquals(entry.Model, list);

            private static void AddTo<TKey>(Dictionary<TKey, List<TreeCountedEntry>> entries, TKey key, TreeCountedEntry entry) where TKey : notnull
            {
                if (!entries.TryGetValue(key, out var list))
                    entries.Add(key, list = new List<TreeCountedEntry>());

                list.Add(entry);
            }
        }
    }
}
