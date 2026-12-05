// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // The snapshot as if the source or block were dropped on the slot. The live tree does not change.
    public static class TreeMove
    {
        public static TreeSnapshot Of(TreeSnapshot snapshot, TreeEntry source, TreeSlot slot) => Of(snapshot, TreeBlock.Of(source), slot);

        public static TreeSnapshot Of(TreeSnapshot snapshot, TreeBlock block, TreeSlot slot)
        {
            var plan = TreeMovePlan.Of(block, slot);
            var holders = new List<TreeEntryKey>();
            var moved = EntriesOf(snapshot.Roots, plan, holders);
            return new TreeSnapshot(Opened(moved, OpenedBy(HoldersToOpen(plan, holders))));
        }

        // A move in its own list opens only the holder of the slot. A move to another list opens every holder of that list.
        private static IReadOnlyList<TreeEntryKey> HoldersToOpen(TreeMovePlan plan, IReadOnlyList<TreeEntryKey> holders) =>
            plan.IsInItsOwnList ? new[] { plan.Holder } : holders;

        private static IReadOnlyList<TreeEntry> EntriesOf(IReadOnlyList<TreeEntry> entries, TreeMovePlan plan, List<TreeEntryKey> holders) =>
            SameOr(entries, entries.Select(entry => EntryOf(entry, plan, holders)).Where(entry => entry.IsShown).ToArray());

        private static TreeEntry EntryOf(TreeEntry entry, TreeMovePlan plan, List<TreeEntryKey> holders)
        {
            var children = EntriesOf(ChildrenWithoutSource(entry, plan), plan, holders);
            if (ReferenceEquals(entry.Key.Model, plan.To))
                return entry with { Children = WithMovedEntry(entry, children, plan, holders) };

            if (HasHiddenList(entry, children, plan))
                return entry with { Children = WithGroupEntry(entry, children, plan, holders) };

            return ReferenceEquals(children, entry.Children) ? entry : entry with { Children = children };
        }

        private static IReadOnlyList<TreeEntry> ChildrenWithoutSource(TreeEntry entry, TreeMovePlan plan) =>
            entry.Children.Any(child => IsSourceIn(entry, child, plan)) ? entry.Children.Where(child => !IsSourceIn(entry, child, plan)).ToArray() : entry.Children;

        private static bool IsSourceIn(TreeEntry entry, TreeEntry child, TreeMovePlan plan) => plan.IsLeaving(entry.Key.Model, child.Key.Model);

        // The entries before the move when every entry is the same object.
        private static IReadOnlyList<TreeEntry> SameOr(IReadOnlyList<TreeEntry> before, IReadOnlyList<TreeEntry> after) =>
            after.SequenceEqual(before, ReferenceEqualityComparer.Instance) ? before : after;

        private static IReadOnlyList<TreeEntry> WithMovedEntry(TreeEntry holder, IReadOnlyList<TreeEntry> children, TreeMovePlan plan, List<TreeEntryKey> holders)
        {
            holders.Add(holder.Key);
            var entries = children.ToList();
            entries.InsertRange(Math.Clamp(plan.Index, 0, entries.Count), plan.Members.Select(member => MovedEntryIn(holder, member, plan)));
            return entries;
        }

        private static TreeEntry MovedEntryIn(TreeEntry holder, TreeMoveMember member, TreeMovePlan plan)
        {
            if (holder.Children.FirstOrDefault(child => ReferenceEquals(child.Key.Model, member.Item)) is { } own)
                return TreeMovePlan.KeepsItsOwnEntryOpen(member, own) ? own : Closed(own);

            return NewEntryUnder(holder.Key, holder.Depth + 1, member, plan);
        }

        // The list has no entry yet because option E hides an empty list.
        private static IReadOnlyList<TreeEntry> WithGroupEntry(TreeEntry parent, IReadOnlyList<TreeEntry> children, TreeMovePlan plan, List<TreeEntryKey> holders)
        {
            var key = new TreeEntryKey(plan.To, parent.Key);
            holders.Add(key);
            var group = plan.GroupNodeOf(parent);
            var groupEntry = new TreeEntry(key, group, parent.Depth + 1, IsCard: true, IsGroup: true, group?.IsExpanded ?? false,
                plan.Members.Select(member => NewEntryUnder(key, parent.Depth + 2, member, plan)).ToArray());
            var entries = children.ToList();
            entries.Insert(TreeEntryLists.GroupIndexIn(TreeEntryLists.Of(parent), plan.To, children.Select(child => child.Key.Model)), groupEntry);
            return entries;
        }

        private static bool HasHiddenList(TreeEntry entry, IReadOnlyList<TreeEntry> children, TreeMovePlan plan) =>
            plan.HidesListIn(children.Select(child => child.Key.Model)) && TreeEntryLists.IndexOf(TreeEntryLists.Of(entry), plan.To) >= 0;

        // The entry in the holder of the slot keeps the source node. A second holder of the same list has no node.
        private static TreeEntry NewEntryUnder(TreeEntryKey parent, int depth, TreeMoveMember member, TreeMovePlan plan) =>
            parent.Equals(plan.Holder)
                ? Closed(Moved(member.Entry, parent, depth))
                : Closed(Mirrored(member.Entry, parent, depth));

        private static TreeEntry Closed(TreeEntry entry) => entry with { IsExpanded = false };

        private static TreeEntry Moved(TreeEntry entry, TreeEntryKey parent, int depth)
        {
            var key = new TreeEntryKey(entry.Key.Model, parent);
            return entry with { Key = key, Depth = depth, Children = entry.Children.Select(child => Moved(child, key, depth + 1)).ToArray() };
        }

        private static TreeEntry Mirrored(TreeEntry entry, TreeEntryKey parent, int depth)
        {
            var key = new TreeEntryKey(entry.Key.Model, parent);
            return entry with { Key = key, Node = null, Depth = depth, Children = entry.Children.Select(child => Mirrored(child, key, depth + 1)).ToArray() };
        }

        // A drop opens every entry on the path to a list that gets the entry.
        private static IReadOnlySet<TreeEntryKey> OpenedBy(IEnumerable<TreeEntryKey> holders)
        {
            var opened = new HashSet<TreeEntryKey>();
            foreach (var holder in holders)
                for (var key = holder; key != null; key = key.Parent)
                    opened.Add(key);

            return opened;
        }

        private static IReadOnlyList<TreeEntry> Opened(IReadOnlyList<TreeEntry> entries, IReadOnlySet<TreeEntryKey> opened) =>
            SameOr(entries, entries.Select(entry => Opened(entry, opened)).ToArray());

        private static TreeEntry Opened(TreeEntry entry, IReadOnlySet<TreeEntryKey> opened)
        {
            var children = Opened(entry.Children, opened);
            var isExpanded = entry.IsExpanded || opened.Contains(entry.Key);
            return isExpanded == entry.IsExpanded && ReferenceEquals(children, entry.Children) ? entry : entry with { IsExpanded = isExpanded, Children = children };
        }
    }
}
