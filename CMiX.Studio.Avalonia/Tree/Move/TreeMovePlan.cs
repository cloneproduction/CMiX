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
    public bool IsInItsOwnList => Members.All(member => ReferenceEquals(member.From, To));

    public TreeMoveMember Pressed => Members[PressedIndex];

    public bool IsPressedInItsOwnList => ReferenceEquals(Pressed.From, To);

    public bool IsLeaving(object list, object item) =>
        Members.Any(member => ReferenceEquals(member.Item, item) && ReferenceEquals(member.From, list));

    // A holder that shows the list of the item already keeps the entry that it has. The entry of the member itself shows closed.
    public static bool KeepsItsOwnEntryOpen(TreeMoveMember member, TreeEntry own) => !own.Key.Equals(member.Entry.Key);

    public static TreeMovePlan Of(TreeEntry source, TreeSlot slot) => Of(TreeBlock.Of(source), slot);

    public static TreeMovePlan Of(TreeBlock block, TreeSlot slot)
    {
        var members = block.Entries.Select(MemberOf).ToArray();
        return new TreeMovePlan(members, IndexOfPressed(block), slot.ListPlace.List, IndexOf(members, slot.ListPlace), HolderOf(slot));
    }

    private static TreeMoveMember MemberOf(TreeEntry entry)
    {
        var node = entry.Node ?? throw new ArgumentException("An entry of the block is not an entry of the live tree.", nameof(entry));
        return new TreeMoveMember(node.Item!, node.Owner!, entry);
    }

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
        if (slot.Target.SourceRow is { } row && row.Lists.Any(list => ReferenceEquals(list.Manager, slot.ListPlace.List)))
            return TreeEntryKey.Of(row, slot.ShownTarget);

        return slot.ShownTarget;
    }
}
