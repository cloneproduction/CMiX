// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Move;

// The move of a block to a slot. The holder is the entry that shows the list of the slot. The index is in the list after the block leaves it.
public sealed record TreeMovePlan(IReadOnlyList<TreeMoveMember> Members, int PressedIndex, PrefabManager To, int Index, TreeEntryKey Holder)
{
    // True when the drop makes a new scene at the place, and the members go into it.
    public bool MakesAScene { get; init; }

    // True when the move takes the last own filter out of a scene, or brings the first one in.
    public bool ChangesASceneRow { get; init; }

    public bool IsInItsOwnList => Members.All(member => ReferenceEquals(member.From, To));

    public TreeMoveMember Pressed => Members[PressedIndex];

    public bool IsPressedInItsOwnList => ReferenceEquals(Pressed.From, To);

    public bool IsLeaving(object list, object item) =>
        Members.Any(member => !member.Stays && ReferenceEquals(member.Item, item) && ReferenceEquals(member.From, list));

    // The place of the drop among the shown items of the list To, after the block leaves it. An item that the view hides takes no place.
    public int ShownIndexAmong(IEnumerable<object> shownItems)
    {
        var kept = To.ManagerData.Items.Where(item => !IsLeaving(To, item)).ToList();
        return shownItems.Count(item => kept.FindIndex(keptItem => ReferenceEquals(keptItem, item)) is >= 0 and var index && index < Index);
    }

    // A holder that shows the list of the item already keeps the entry that it has. The entry of the member itself shows closed.
    public static bool KeepsItsOwnEntryOpen(TreeMoveMember member, TreeEntry own) => !own.Key.Equals(member.Entry.Key);

    public static TreeMovePlan Of(TreeEntry source, TreeSlot slot) => Of(TreeBlock.Of(source), slot);

    public static TreeMovePlan Of(TreeBlock block, TreeSlot slot)
    {
        var members = block.Entries.Select(entry => MemberOf(entry, slot)).ToArray();
        return new TreeMovePlan(members, IndexOfPressed(block), slot.ListPlace.List, IndexOf(members, slot.ListPlace), HolderOf(slot))
        {
            MakesAScene = slot.ListPlace.Action == DropAction.MoveInNewScene,
            ChangesASceneRow = TakesTheLastSceneFilter(members, slot) || BringsTheFirstSceneFilter(members, slot),
        };
    }

    // Each entry of the block has its own action: in a block of modifiers, one moves in its list and the other is copied into it.
    private static TreeMoveMember MemberOf(TreeEntry entry, TreeSlot slot)
    {
        var node = entry.Node ?? throw new ArgumentException("An entry of the block is not an entry of the live tree.", nameof(entry));
        return new TreeMoveMember(node.Item!, node.Owner!, entry) { Action = ActionOf(node, slot) };
    }

    private static DropAction ActionOf(TreeNode node, TreeSlot slot)
    {
        // An item moves in its own list, also when the slot is next to its own row.
        if (ReferenceEquals(node.Owner, slot.ListPlace.List))
            return DropAction.Move;

        return TreeDropRules.PlaceAt(node, slot.Target, slot.Position)?.Action ?? slot.ListPlace.Action;
    }

    private static bool IsSceneFilters(TreeList? list) =>
        list is not null && ReferenceEquals(TreeNode.SceneFiltersOf(list.OwnerItem), list.Manager);

    private static bool TakesTheLastSceneFilter(IReadOnlyList<TreeMoveMember> members, TreeSlot slot) =>
        members
            .Where(member => !member.Stays && !ReferenceEquals(member.From, slot.ListPlace.List) && IsSceneFilters(member.Entry.Node?.List))
            .GroupBy(member => member.From, ReferenceEqualityComparer.Instance)
            .Any(leaving => leaving.Count() == ((PrefabManager)leaving.Key!).ManagerData.Items.Count);

    private static bool BringsTheFirstSceneFilter(IReadOnlyList<TreeMoveMember> members, TreeSlot slot) =>
        slot.ListPlace.List.ManagerData.Items.Count == 0
        && members.Count > 0
        && IsSceneFilters(TreeDropRules.ListAt(members[0].Entry.Node!, slot.Target, slot.Position));

    private static int IndexOfPressed(TreeBlock block)
    {
        for (var index = 0; index < block.Entries.Count; index++)
            if (ReferenceEquals(block.Entries[index], block.Pressed))
                return index;

        throw new ArgumentException("The pressed entry is not an entry of the block.", nameof(block));
    }

    // The index is counted after the items leave their list, as in TreeDropRules.
    private static int IndexOf(IReadOnlyList<TreeMoveMember> members, ListPlace listPlace)
    {
        var items = listPlace.List.ManagerData.Items;
        return listPlace.Index - members.Count(member => ReferenceEquals(member.From, listPlace.List) && items.IndexOf(member.Item) < listPlace.Index);
    }

    // A drop inside an entry goes into one of its own lists. A drop before or after an entry goes into the list of its parent.
    private static TreeEntryKey HolderOf(TreeSlot slot)
    {
        // A top entry has no parent key: its holder is the root entry, whose model is the top list.
        if (slot.Position != DropPosition.Inside)
            return slot.ShownTarget.Parent ?? new TreeEntryKey(slot.ListPlace.List, null);

        // A drop inside a scene with a Scene row goes into a list of that row, so the row is the holder, as in the real drop.
        if (slot.Target.SceneRow is { } row && row.Lists.Any(list => ReferenceEquals(list.Manager, slot.ListPlace.List)))
            return TreeEntryKey.Of(row, slot.ShownTarget);

        return slot.ShownTarget;
    }
}
