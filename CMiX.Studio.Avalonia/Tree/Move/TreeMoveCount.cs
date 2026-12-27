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
        if (tree.CountedPressed is not { } pressed || tree.ParentOf(pressed) is not { } list)
            return null;

        // An item that stays gets a new entry in the holder.
        if (plan.Pressed.Stays)
            return PlaceInHolder();

        if (!IsLeaving(list, pressed))
            return null;

        return plan.IsPressedInItsOwnList ? PlaceInItsOwnList(list) : PlaceInHolder();
    }

    // Every entry that shows the list keeps its own entry. The entry of the pressed entry shows closed.
    private TreePlace? PlaceInItsOwnList(TreeCountedEntry list) =>
        IndexAt(list, SlotIndexIn(list)) is { } index ? PlaceAt(Pressed.Key, index + CountBeforePressedIn(list), Pressed.Depth) : null;

    // A list that already has the item gives the pressed entry no entry.
    private TreePlace? PlaceInHolder()
    {
        if (tree.EntryOf(plan.Holder) is not { } holder || !changes.Holders.Contains(holder) || tree.EntryOfItemIn(holder, plan.Pressed.Item, plan.To) is not null)
            return null;

        if (IndexAt(holder, InsertOf(holder)!.Index) is not { } index)
            return null;

        if (plan.MakesAScene)
            return PlaceOfNewScene(holder, index);

        return PlaceAt(new TreeEntryKey(Pressed.Key.Model, plan.To, holder.Entry.KeyOfChildren), index + CountBeforePressedIn(holder), holder.Entry.Depth + 1);
    }

    // The marker of the new scene is the place of the drop: the members show under it, one level deeper.
    // So the place is not the place of a drop into the scene below it.
    private TreePlace PlaceOfNewScene(TreeCountedEntry holder, int index)
    {
        var sizes = tree.Sizes;
        var depth = holder.Entry.Depth + 1;
        var key = new TreeEntryKey(plan.Members[0].Item, plan.To, holder.Entry.KeyOfChildren);
        var areaHeight = (1 + plan.Members.Count) * sizes.Pitch - sizes.Gap;
        return new TreePlace(key, index * sizes.Pitch, sizes.EntryHeight, areaHeight, depth, depth * sizes.Indent, true);
    }

    // The marker of a new scene is one entry above the members.
    private int NewSceneCount => plan.MakesAScene ? 1 : 0;

    private TreeEntry Pressed => plan.Pressed.Entry;

    // The entries that the members before the pressed member show in the holder.
    private int CountBeforePressedIn(TreeCountedEntry holder) => plan.Members.Take(plan.PressedIndex).Sum(member => InsertCountOf(holder, member));

    // Every other holder gets a closed entry.
    private int InsertCountOf(TreeCountedEntry holder, TreeMoveMember member) =>
        tree.EntryOfItemIn(holder, member.Item, plan.To) is { } own && TreeMovePlan.KeepsItsOwnEntryOpen(member, own.Entry) ? own.Count : 1;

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

    private bool IsKeptIn(TreeCountedEntry parent, TreeCountedEntry child) => !IsLeaving(parent, child);

    private bool IsLeaving(TreeCountedEntry parent, TreeCountedEntry child) =>
        child.Entry.List is { } list && parent.Entry.Shows(list) && plan.IsLeaving(list, child.Model);

    // The kept index of the slot in a holder: the kept entries of the lists before the list of the slot, then the index in that list.
    private int SlotIndexIn(TreeCountedEntry holder)
    {
        if (slotIndexes.TryGetValue(holder, out var slotIndex))
            return slotIndex;

        var order = holder.Entry.OrderOf(plan.To);
        var start = 0;
        var shownItems = new List<object>();
        foreach (var child in holder.Children)
        {
            if (!IsKeptIn(holder, child) || holder.Entry.OrderOf(child.Entry.List) is not (>= 0 and var childOrder))
                continue;

            if (childOrder < order)
                start++;
            else if (childOrder == order)
                shownItems.Add(child.Model);
        }

        slotIndexes.Add(holder, slotIndex = start + plan.ShownIndexAmong(shownItems));
        return slotIndex;
    }

    private bool IsOpen(TreeCountedEntry entry) => entry.Entry.IsExpanded || changes.IsOpened(entry);

    // The entries that the move inserts in an entry of the list of the slot.
    private Insert? InsertOf(TreeCountedEntry entry) =>
        changes.Holders.Contains(entry) ? new Insert(SlotIndexIn(entry), NewSceneCount + plan.Members.Sum(member => InsertCountOf(entry, member))) : null;

    private sealed record Insert(int Index, int Count);
}
