// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Move;

// The snapshot as if the source or block were dropped on the slot. The live tree does not change.
public static class TreeMove
{
    public static TreeSnapshot Of(TreeSnapshot snapshot, TreeEntry source, TreeSlot slot) => Of(snapshot, TreeBlock.Of(source), slot);

    public static TreeSnapshot Of(TreeSnapshot snapshot, TreeBlock block, TreeSlot slot)
    {
        var plan = TreeMovePlan.Of(block, slot);
        var holders = new List<TreeEntryKey>();
        var moved = Opened(EntryOf(snapshot.Root, plan, holders), OpenedBy(HoldersToOpen(plan, holders)));
        return new TreeSnapshot(plan.ChangesASceneRow ? WithSceneRows(moved) : moved);
    }

    // The entry that shows the place of the drop in the moved snapshot: the pressed entry of the block, or the marker of the new scene.
    // Null when the move gives it no entry.
    public static TreeEntry? PlaceEntryOf(TreeSnapshot moved, TreeMovePlan plan)
    {
        if (!plan.MakesAScene && !plan.Pressed.Stays)
            return plan.Pressed.Entry.Node is { } node ? moved.EntryOf(node) : null;

        // The marker has no node. The item that stays keeps its node on its own entry, so the new entry has none.
        var model = plan.MakesAScene ? plan.Members[0].Item : plan.Pressed.Item;
        var parent = moved.Root.Key.Equals(plan.Holder) ? null : plan.Holder;
        var key = new TreeEntryKey(model, parent);
        return moved.AllEntries().FirstOrDefault(entry => entry.Key.Equals(key));
    }

    // A move in its own list opens only the holder of the slot. A move to another list opens every holder of that list.
    private static IReadOnlyList<TreeEntryKey> HoldersToOpen(TreeMovePlan plan, IReadOnlyList<TreeEntryKey> holders) =>
        plan.IsInItsOwnList ? [plan.Holder] : holders;

    private static IReadOnlyList<TreeEntry> EntriesOf(IReadOnlyList<TreeEntry> entries, TreeMovePlan plan, List<TreeEntryKey> holders) =>
        SameOr(entries, entries.Select(entry => EntryOf(entry, plan, holders)).ToArray());

    private static TreeEntry EntryOf(TreeEntry entry, TreeMovePlan plan, List<TreeEntryKey> holders)
    {
        var children = EntriesOf(ChildrenWithoutSource(entry, plan), plan, holders);
        if (entry.Shows(plan.To))
            return entry with { Children = WithMovedEntry(entry, children, plan, holders) };

        return ReferenceEquals(children, entry.Children) ? entry : entry with { Children = children };
    }

    private static IReadOnlyList<TreeEntry> ChildrenWithoutSource(TreeEntry entry, TreeMovePlan plan) =>
        entry.Children.Any(child => IsSourceIn(entry, child, plan)) ? entry.Children.Where(child => !IsSourceIn(entry, child, plan)).ToArray() : entry.Children;

    private static bool IsSourceIn(TreeEntry entry, TreeEntry child, TreeMovePlan plan) =>
        child.List is { } list && entry.Shows(list) && plan.IsLeaving(list, child.Key.Model);

    // The entries before the move when every entry is the same object.
    private static IReadOnlyList<TreeEntry> SameOr(IReadOnlyList<TreeEntry> before, IReadOnlyList<TreeEntry> after) =>
        after.SequenceEqual(before, ReferenceEqualityComparer.Instance) ? before : after;

    private static IReadOnlyList<TreeEntry> WithMovedEntry(TreeEntry holder, IReadOnlyList<TreeEntry> children, TreeMovePlan plan, List<TreeEntryKey> holders)
    {
        holders.Add(holder.Key);
        var entries = children.ToList();
        var shownItems = children.Where(child => ReferenceEquals(child.List, plan.To)).Select(child => child.Key.Model);
        var index = holder.StartOf(plan.To, children) + plan.ShownIndexAmong(shownItems);
        if (plan.MakesAScene)
            entries.Insert(index, NewSceneUnder(holder, plan));
        else
            entries.InsertRange(index, plan.Members.Select(member => MovedEntryIn(holder, member, plan)));

        return entries;
    }

    // The marker of the scene that the drop makes, open, with the members in it. The scene takes the name of the first member.
    private static TreeEntry NewSceneUnder(TreeEntry holder, TreeMovePlan plan)
    {
        var key = new TreeEntryKey(plan.Members[0].Item, holder.KeyOfChildren);
        var depth = holder.Depth + 1;
        var keepsTheNodes = holder.Key.Equals(plan.Holder);
        var children = plan.Members
            .Select(member => keepsTheNodes ? Moved(member.Entry, key, depth + 1) : Mirrored(member.Entry, key, depth + 1))
            .Select(entry => Closed(entry) with { List = null })
            .ToArray();

        return new TreeEntry(key, null, depth, IsCard: true, IsExpanded: true, children) { List = plan.To, NewItemType = typeof(Layer) };
    }

    private static TreeEntry MovedEntryIn(TreeEntry holder, TreeMoveMember member, TreeMovePlan plan)
    {
        if (member.Stays)
            return StayingEntryUnder(holder, member, plan);

        if (holder.Children.FirstOrDefault(child => ReferenceEquals(child.Key.Model, member.Item)) is { } own)
            return TreeMovePlan.KeepsItsOwnEntryOpen(member, own) ? own : Closed(own);

        return NewEntryUnder(holder, member, plan);
    }

    // The entry in the holder of the slot keeps the source node. A second holder of the same list has no node.
    private static TreeEntry NewEntryUnder(TreeEntry holder, TreeMoveMember member, TreeMovePlan plan) =>
        holder.Key.Equals(plan.Holder)
            ? Closed(Moved(member.Entry, holder.KeyOfChildren, holder.Depth + 1)) with { List = plan.To }
            : Closed(Mirrored(member.Entry, holder.KeyOfChildren, holder.Depth + 1)) with { List = plan.To };

    // The item stays where it is, so the new entry has no node. The entry of a copy is a marker.
    private static TreeEntry StayingEntryUnder(TreeEntry holder, TreeMoveMember member, TreeMovePlan plan)
    {
        var entry = Closed(Mirrored(member.Entry, holder.KeyOfChildren, holder.Depth + 1)) with { List = plan.To };
        if (member.Action == DropAction.Copy)
            return entry with { NewItemType = member.Item.GetType() };

        return entry;
    }

    private static TreeEntry Closed(TreeEntry entry) => entry with { IsExpanded = false };

    private static TreeEntry Moved(TreeEntry entry, TreeEntryKey? parent, int depth)
    {
        var key = new TreeEntryKey(entry.Key.Model, parent);
        return entry with { Key = key, Depth = depth, Children = entry.Children.Select(child => Moved(child, key, depth + 1)).ToArray() };
    }

    private static TreeEntry Mirrored(TreeEntry entry, TreeEntryKey? parent, int depth)
    {
        var key = new TreeEntryKey(entry.Key.Model, parent);
        return entry with { Key = key, Node = null, Depth = depth, Children = entry.Children.Select(child => Mirrored(child, key, depth + 1)).ToArray() };
    }

    // A drop opens every entry on the path to a list that gets the entry.
    private static IReadOnlySet<TreeEntryKey> OpenedBy(IEnumerable<TreeEntryKey> holders)
    {
        var opened = new HashSet<TreeEntryKey>();
        foreach (var holder in holders)
            for (var key = holder; key is not null; key = key.Parent)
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

    // A scene shows its Scene row only while it has own filters. The rows of the entities, the cameras and the lights
    // go under the Scene row, or back under the scene. They keep their open state.
    private static TreeEntry WithSceneRows(TreeEntry entry)
    {
        var children = SameOr(entry.Children, entry.Children.Select(WithSceneRows).ToArray());
        var kept = ReferenceEquals(children, entry.Children) ? entry : entry with { Children = children };
        if (kept.Key.Model is not Layer scene || TreeNode.SceneFiltersOf(scene) is not { } filters || !kept.Shows(filters))
            return kept;

        var row = children.FirstOrDefault(child => child.List is null);
        var hasFilters = children.Any(child => ReferenceEquals(child.List, filters));
        if (hasFilters && row is null)
            return WithSceneRow(kept, scene);

        if (!hasFilters && row is not null)
            return WithoutSceneRow(kept, row, filters);

        return kept;
    }

    private static TreeEntry WithSceneRow(TreeEntry entry, Layer scene)
    {
        var lists = TreeNode.ListsOfSceneRow(scene).Where(entry.Shows).ToArray();
        var key = new TreeEntryKey(TreeEntryKey.ModelOfSceneRow(scene), entry.Key);
        var under = entry.Children.Where(child => lists.Contains(child.List)).Select(child => Moved(child, key, entry.Depth + 2)).ToArray();
        var row = new TreeEntry(key, null, entry.Depth + 1, IsCard: lists.Length > 0, IsExpanded: true, under) { Lists = lists };

        return entry with
        {
            Lists = entry.Lists.Where(list => !lists.Contains(list)).ToArray(),
            Children = entry.Children.Where(child => !lists.Contains(child.List)).Append(row).ToArray(),
        };
    }

    // The lists of the row go back after the list of the filters, as in the scene with no filter.
    private static TreeEntry WithoutSceneRow(TreeEntry entry, TreeEntry row, PrefabManager filters)
    {
        var lists = entry.Lists.ToList();
        lists.InsertRange(entry.OrderOf(filters) + 1, row.Lists);
        var back = row.Children.Select(child => Moved(child, entry.Key, entry.Depth + 1));
        var children = entry.Children
            .Where(child => !ReferenceEquals(child, row))
            .Concat(back)
            .OrderBy(child => lists.IndexOf(child.List!))
            .ToArray();

        return entry with { Lists = lists, Children = children };
    }
}
