// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // The live entries that one move changes, as TreeMove changes them. Every other entry keeps its live count.
    internal sealed class TreeMoveChanges
    {
        private readonly TreeMovePlan plan;
        private readonly Opened opened;
        private readonly Changed changed;

        private TreeMoveChanges(TreeMovePlan plan, IReadOnlySet<TreeCountedEntry> holders, IReadOnlySet<TreeCountedEntry> hiddenListOwners,
            Opened opened, Changed changed)
        {
            this.plan = plan;
            Holders = holders;
            HiddenListOwners = hiddenListOwners;
            this.opened = opened;
            this.changed = changed;
        }

        // The kept entries that show the list of the slot. Each gets an entry of the source.
        public IReadOnlySet<TreeCountedEntry> Holders { get; }

        // The kept entries that own the list of the slot when option E hides it. Each gets its group entry.
        public IReadOnlySet<TreeCountedEntry> HiddenListOwners { get; }

        public bool IsChanged(TreeCountedEntry entry) => changed.Entries.Contains(entry);

        // The drop opens every entry on the path to an entry that gets the source.
        public bool IsOpened(TreeCountedEntry entry) => opened.Entries.Contains(entry);

        // A key with no live entry is the group entry of a hidden list.
        public bool IsOpened(TreeEntryKey key) => opened.Keys.Contains(key);

        // In tree order: the changed children and the entries of the source that leave.
        public IReadOnlyList<TreeCountedEntry> ChangedChildrenOf(TreeCountedEntry entry) =>
            changed.Children.TryGetValue(entry, out var children) ? children : Array.Empty<TreeCountedEntry>();

        public TreeEntryKey GroupKeyOf(TreeCountedEntry owner) => GroupKeyOf(owner, plan);

        public static TreeMoveChanges Of(TreeCountedTree tree, TreeMovePlan plan)
        {
            var holders = new HashSet<TreeCountedEntry>(tree.EntriesOf(plan.To));
            var hiddenListOwners = new HashSet<TreeCountedEntry>(tree.OwnersOf(plan.To).Where(owner => IsHiddenListOwner(owner, plan, holders)));
            var openedEntries = new HashSet<TreeCountedEntry>();
            var openedKeys = new HashSet<TreeEntryKey>();
            if (plan.IsInItsOwnList)
                OpenKey(tree, plan.Holder, openedEntries, openedKeys);
            else
                OpenHolders(tree, plan, holders, hiddenListOwners, openedEntries, openedKeys);

            var changed = new HashSet<TreeCountedEntry> { tree.Root };
            var changedChildren = new Dictionary<TreeCountedEntry, List<TreeCountedEntry>>();
            foreach (var entry in openedEntries.Concat(holders).Concat(hiddenListOwners))
                AddChanged(tree, entry, changed, changedChildren);

            CollectLeavingEntries(tree, changed, changedChildren);
            foreach (var children in changedChildren.Values)
                children.Sort((first, second) => first.Index.CompareTo(second.Index));

            return new TreeMoveChanges(plan, holders, hiddenListOwners, new Opened(openedEntries, openedKeys), new Changed(changed, changedChildren));
        }

        private static bool IsHiddenListOwner(TreeCountedEntry owner, TreeMovePlan plan, IReadOnlySet<TreeCountedEntry> holders) =>
            !holders.Contains(owner) && plan.HidesListIn(owner.Children.Select(child => child.Model));

        private static TreeEntryKey GroupKeyOf(TreeCountedEntry owner, TreeMovePlan plan) => new(plan.To, owner.Entry.Key);

        // A move to another list opens every entry that shows that list. A move in its own list opens only the holder of the slot.
        private static void OpenHolders(TreeCountedTree tree, TreeMovePlan plan, IEnumerable<TreeCountedEntry> holders, IEnumerable<TreeCountedEntry> hiddenListOwners,
            HashSet<TreeCountedEntry> openedEntries, HashSet<TreeEntryKey> openedKeys)
        {
            foreach (var holder in holders)
                AddWithParents(tree, holder, openedEntries);

            foreach (var owner in hiddenListOwners)
            {
                openedKeys.Add(GroupKeyOf(owner, plan));
                AddWithParents(tree, owner, openedEntries);
            }
        }

        private static void OpenKey(TreeCountedTree tree, TreeEntryKey? key, HashSet<TreeCountedEntry> openedEntries, HashSet<TreeEntryKey> openedKeys)
        {
            for (; key is not null; key = key.Parent)
            {
                if (tree.EntryOf(key) is { } entry)
                {
                    AddWithParents(tree, entry, openedEntries);
                    return;
                }

                openedKeys.Add(key);
            }
        }

        private static void AddWithParents(TreeCountedTree tree, TreeCountedEntry entry, HashSet<TreeCountedEntry> entries)
        {
            TreeCountedEntry? next = entry;
            while (next is not null && entries.Add(next))
                next = tree.ParentOf(next);
        }

        // An entry changes when an entry under it changes, so the root always changes. An opened entry changes.
        private static void AddChanged(TreeCountedTree tree, TreeCountedEntry entry, HashSet<TreeCountedEntry> changed,
            Dictionary<TreeCountedEntry, List<TreeCountedEntry>> changedChildren)
        {
            TreeCountedEntry? next = entry;
            while (next is not null && changed.Add(next))
            {
                var parent = tree.ParentOf(next);
                if (parent is not null)
                    AddTo(changedChildren, parent, next);

                next = parent;
            }
        }

        // An entry of the source that leaves its list counts as a changed child of that list.
        private static void CollectLeavingEntries(TreeCountedTree tree, HashSet<TreeCountedEntry> changed, Dictionary<TreeCountedEntry, List<TreeCountedEntry>> changedChildren)
        {
            foreach (var entry in tree.LeavingEntries)
            {
                if (changed.Contains(entry) || tree.ParentOf(entry) is not { } list)
                    continue;

                AddTo(changedChildren, list, entry);
                AddChanged(tree, list, changed, changedChildren);
            }
        }

        private static void AddTo(Dictionary<TreeCountedEntry, List<TreeCountedEntry>> children, TreeCountedEntry parent, TreeCountedEntry entry)
        {
            if (!children.TryGetValue(parent, out var list))
                children.Add(parent, list = new List<TreeCountedEntry>());

            list.Add(entry);
        }

        // The entries that the drop opens, and the keys of the group entries of hidden lists that it opens.
        private sealed record Opened(IReadOnlySet<TreeCountedEntry> Entries, IReadOnlySet<TreeEntryKey> Keys);

        // The entries that the move changes, and for each the changed children.
        private sealed record Changed(IReadOnlySet<TreeCountedEntry> Entries, IReadOnlyDictionary<TreeCountedEntry, List<TreeCountedEntry>> Children);
    }
}
