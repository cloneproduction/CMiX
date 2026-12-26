// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;

namespace CMiX.Studio.Avalonia.Tree.Move;

// The entries of one move, counted on the live entries. Only the entries that the move changes are counted again.
internal sealed class TreeMoveCount
{
    private readonly TreeCountedTree tree;
    private readonly TreeMovePlan plan;
    private readonly TreeMoveChanges changes;
    private readonly Dictionary<TreeCountedEntry, int> counts = [];
    private readonly Dictionary<TreeCountedEntry, int> keptCounts = [];
    private readonly Dictionary<TreeCountedEntry, int> slotIndexes = [];

    private TreeMoveCount(TreeCountedTree tree, TreeMovePlan plan, TreeMoveChanges changes)
    {
        this.tree = tree;
        this.plan = plan;
        this.changes = changes;
    }

    public static TreeMoveCount Of(TreeCountedTree tree, TreeMovePlan plan) => new(tree, plan, TreeMoveChanges.Of(tree, plan));

    // Null when the move gives the pressed entry no visible entry.
    public TreePlace? Place()
    {
        if (tree.CountedPressed is not { } pressed || tree.ParentOf(pressed) is not { } list || !IsLeaving(list, pressed))
            return null;

        return plan.IsPressedInItsOwnList ? PlaceInItsOwnList(list) : PlaceInHolder() ?? PlaceInHiddenList();
    }

    // Every entry that shows the list keeps its own entry. The entry of the pressed entry shows closed.
    private TreePlace? PlaceInItsOwnList(TreeCountedEntry list) =>
        IndexAt(list, SlotIndexIn(list)) is { } index ? PlaceAt(Pressed.Key, index + CountBeforePressedIn(list), Pressed.Depth) : null;

    // A list that already has the item gives the pressed entry no entry.
    private TreePlace? PlaceInHolder()
    {
        if (tree.EntryOf(plan.Holder) is not { } holder || !changes.Holders.Contains(holder) || tree.EntryOfItemIn(holder, plan.Pressed.Item) is not null)
            return null;

        return IndexAt(holder, InsertOf(holder)!.Index) is { } index
            ? PlaceAt(new TreeEntryKey(Pressed.Key.Model, holder.Entry.Key), index + CountBeforePressedIn(holder), holder.Entry.Depth + 1)
            : null;
    }

    private TreeEntry Pressed => plan.Pressed.Entry;

    // The entries that the members before the pressed member show in the holder.
    private int CountBeforePressedIn(TreeCountedEntry holder) => plan.Members.Take(plan.PressedIndex).Sum(member => InsertCountOf(holder, member));

    // Every other holder gets a closed entry.
    private int InsertCountOf(TreeCountedEntry holder, TreeMoveMember member) =>
        tree.EntryOfItemIn(holder, member.Item) is { } own && TreeMovePlan.KeepsItsOwnEntryOpen(member, own.Entry) ? own.Count : 1;

    // Option E hides an empty list. The drop shows its group entry with the source as its only entry.
    private TreePlace? PlaceInHiddenList()
    {
        var owner = changes.HiddenListOwners.FirstOrDefault(candidate => changes.GroupKeyOf(candidate).Equals(plan.Holder));
        if (owner is null || !IsGroupOpen(owner) || IndexAt(owner, GroupIndexIn(owner)) is not { } groupIndex)
            return null;

        return PlaceAt(new TreeEntryKey(Pressed.Key.Model, changes.GroupKeyOf(owner)), groupIndex + 1 + plan.PressedIndex, owner.Entry.Depth + 2);
    }

    private TreePlace PlaceAt(TreeEntryKey key, int index, int depth)
    {
        var sizes = tree.Sizes;
        return new TreePlace(key, index * sizes.Pitch, sizes.EntryHeight, sizes.Pitch - sizes.Gap, depth, depth * sizes.Indent, Pressed.Children.Count > 0);
    }

    // The visible index of a kept entry of the live tree, -1 for the root. Null when a closed entry hides it.
    private int? IndexOf(TreeCountedEntry entry)
    {
        if (tree.ParentOf(entry) is not { } parent)
            return -1;

        var keptIndex = KeptIndexOf(parent, entry.Index);
        return IndexAt(parent, keptIndex) is { } index ? index + InsertedBefore(parent, keptIndex) : null;
    }

    // The visible index of an entry at the kept index in the children of the parent, before any inserted entry.
    private int? IndexAt(TreeCountedEntry parent, int keptIndex) =>
        IsOpen(parent) && IndexOf(parent) is { } parentIndex ? parentIndex + 1 + CountBefore(parent, LiveIndexOf(parent, keptIndex)) : null;

    private int InsertedBefore(TreeCountedEntry parent, int keptIndex) =>
        InsertOf(parent) is { } insert && insert.Index <= keptIndex ? insert.Count : 0;

    // The entries that the kept children before the live index show.
    private int CountBefore(TreeCountedEntry parent, int liveIndex)
    {
        var count = parent.CountBefore(liveIndex);
        foreach (var child in changes.ChangedChildrenOf(parent))
            if (child.Index < liveIndex)
                count += ShownCountOf(parent, child) - child.Count;

        return count;
    }

    private int ShownCountOf(TreeCountedEntry parent, TreeCountedEntry child) => IsKeptIn(parent, child) ? CountOf(child) : 0;

    private int CountOf(TreeCountedEntry entry)
    {
        if (!changes.IsChanged(entry))
            return entry.Count;

        if (!counts.TryGetValue(entry, out var count))
            counts.Add(entry, count = IsOpen(entry) ? 1 + CountBefore(entry, entry.Children.Count) + (InsertOf(entry)?.Count ?? 0) : 1);

        return count;
    }

    private int KeptIndexOf(TreeCountedEntry parent, int liveIndex)
    {
        var keptIndex = liveIndex;
        foreach (var child in changes.ChangedChildrenOf(parent))
            if (child.Index < liveIndex && !IsKeptIn(parent, child))
                keptIndex--;

        return keptIndex;
    }

    private int LiveIndexOf(TreeCountedEntry parent, int keptIndex)
    {
        var liveIndex = keptIndex;
        foreach (var child in changes.ChangedChildrenOf(parent))
            if (child.Index < liveIndex && !IsKeptIn(parent, child))
                liveIndex++;

        return liveIndex;
    }

    private int KeptCountOf(TreeCountedEntry entry)
    {
        if (!keptCounts.TryGetValue(entry, out var count))
            keptCounts.Add(entry, count = KeptIndexOf(entry, entry.Children.Count));

        return count;
    }

    // The rule of TreeEntry.IsShown, on the counts.
    private bool IsKeptIn(TreeCountedEntry parent, TreeCountedEntry child)
    {
        if (IsLeaving(parent, child))
            return false;

        return !changes.IsChanged(child) || !child.Entry.IsGroup || KeptCountOf(child) + (InsertOf(child) is not null ? 1 : 0) > 0;
    }

    private bool IsLeaving(TreeCountedEntry parent, TreeCountedEntry child) =>
        child.Entry.List is { } list && parent.Entry.Shows(list) && plan.IsLeaving(list, child.Model);

    // The kept index of the slot in a holder: the kept entries of the lists before the list of the slot, then the index in that list.
    private int SlotIndexIn(TreeCountedEntry holder)
    {
        if (slotIndexes.TryGetValue(holder, out var slotIndex))
            return slotIndex;

        var order = holder.Entry.OrderOf(plan.To);
        var start = 0;
        var count = 0;
        foreach (var child in holder.Children)
        {
            if (!IsKeptIn(holder, child) || holder.Entry.OrderOf(child.Entry.List) is not (>= 0 and var childOrder))
                continue;

            if (childOrder < order)
                start++;
            else if (childOrder == order)
                count++;
        }

        slotIndexes.Add(holder, slotIndex = start + Math.Clamp(plan.Index, 0, count));
        return slotIndex;
    }

    private bool IsOpen(TreeCountedEntry entry) => entry.Entry.IsExpanded || changes.IsOpened(entry);

    // The entries that the move inserts in an entry: the moved entries in an entry of the list, or the group entry of a hidden list.
    private Insert? InsertOf(TreeCountedEntry entry)
    {
        if (changes.Holders.Contains(entry))
            return new Insert(SlotIndexIn(entry), plan.Members.Sum(member => InsertCountOf(entry, member)));

        return changes.HiddenListOwners.Contains(entry) ? new Insert(GroupIndexIn(entry), IsGroupOpen(entry) ? 1 + plan.Members.Count : 1) : null;
    }

    private int GroupIndexIn(TreeCountedEntry owner) =>
        TreeEntryLists.GroupIndexIn(tree.ListsOf(owner), plan.To, owner.Children.Where(child => IsKeptIn(owner, child)).Select(child => child.Model));

    private bool IsGroupOpen(TreeCountedEntry owner) =>
        (plan.GroupNodeOf(owner.Entry)?.IsExpanded ?? false) || changes.IsOpened(changes.GroupKeyOf(owner));

    private sealed record Insert(int Index, int Count);
}
