// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Move;

// The live entries that one move changes, as TreeMove changes them. Every other entry keeps its live count.
internal sealed class TreeMoveChanges
{
    private readonly IReadOnlySet<TreeCountedEntry> opened;
    private readonly Changed changed;

    private TreeMoveChanges(IReadOnlySet<TreeCountedEntry> holders, IReadOnlySet<TreeCountedEntry> opened, Changed changed)
    {
        Holders = holders;
        this.opened = opened;
        this.changed = changed;
    }

    // The kept entries that show the list of the slot. Each gets an entry of the source.
    public IReadOnlySet<TreeCountedEntry> Holders { get; }

    public bool IsChanged(TreeCountedEntry entry) => changed.Entries.Contains(entry);

    // The drop opens every entry on the path to an entry that gets the source.
    public bool IsOpened(TreeCountedEntry entry) => opened.Contains(entry);

    // In tree order: the changed children and the entries of the source that leave.
    public IReadOnlyList<TreeCountedEntry> ChangedChildrenOf(TreeCountedEntry entry) =>
        changed.Children.TryGetValue(entry, out var children) ? children : Array.Empty<TreeCountedEntry>();

    public static TreeMoveChanges Of(TreeCountedTree tree, TreeMovePlan plan)
    {
        var holders = new HashSet<TreeCountedEntry>(tree.HoldersOf(plan.To));
        var openedEntries = new HashSet<TreeCountedEntry>();
        if (plan.IsInItsOwnList)
            OpenKey(tree, plan.Holder, openedEntries);
        else
            OpenHolders(tree, holders, openedEntries);

        var changed = new HashSet<TreeCountedEntry> { tree.Root };
        var changedChildren = new Dictionary<TreeCountedEntry, List<TreeCountedEntry>>();
        foreach (var entry in openedEntries.Concat(holders))
            AddChanged(tree, entry, changed, changedChildren);

        CollectLeavingEntries(tree, changed, changedChildren);
        foreach (var children in changedChildren.Values)
            children.Sort((first, second) => first.Index.CompareTo(second.Index));

        return new TreeMoveChanges(holders, openedEntries, new Changed(changed, changedChildren));
    }

    // A move to another list opens every entry that shows that list. A move in its own list opens only the holder of the slot.
    private static void OpenHolders(TreeCountedTree tree, IEnumerable<TreeCountedEntry> holders, HashSet<TreeCountedEntry> openedEntries)
    {
        foreach (var holder in holders)
            AddWithParents(tree, holder, openedEntries);
    }

    private static void OpenKey(TreeCountedTree tree, TreeEntryKey? key, HashSet<TreeCountedEntry> openedEntries)
    {
        for (; key is not null; key = key.Parent)
        {
            if (tree.EntryOf(key) is { } entry)
            {
                AddWithParents(tree, entry, openedEntries);
                return;
            }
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
            children.Add(parent, list = []);

        list.Add(entry);
    }

    // The entries that the move changes, and for each the changed children.
    private sealed record Changed(IReadOnlySet<TreeCountedEntry> Entries, IReadOnlyDictionary<TreeCountedEntry, List<TreeCountedEntry>> Children);
}
