// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Move
{
    // The live rows that one move changes, as TreeMove changes them. Every other row keeps its live count.
    internal sealed class TreeMoveChanges
    {
        private readonly TreeMovePlan plan;
        private readonly Opened opened;
        private readonly Changed changed;

        private TreeMoveChanges(TreeMovePlan plan, IReadOnlySet<TreeCountedRow> holders, IReadOnlySet<TreeCountedRow> hiddenListOwners,
            Opened opened, Changed changed)
        {
            this.plan = plan;
            Holders = holders;
            HiddenListOwners = hiddenListOwners;
            this.opened = opened;
            this.changed = changed;
        }

        // The kept rows that show the list of the slot. Each gets a row of the source.
        public IReadOnlySet<TreeCountedRow> Holders { get; }

        // The kept rows that own the list of the slot when option E hides it. Each gets its group row.
        public IReadOnlySet<TreeCountedRow> HiddenListOwners { get; }

        public bool IsChanged(TreeCountedRow row) => changed.Rows.Contains(row);

        // The drop opens every row on the path to a row that gets the source.
        public bool IsOpened(TreeCountedRow row) => opened.Rows.Contains(row);

        // A key with no live row is the group row of a hidden list.
        public bool IsOpened(ListTreeRowKey key) => opened.Keys.Contains(key);

        // In tree order: the changed children and the rows of the source that leave.
        public IReadOnlyList<TreeCountedRow> ChangedChildrenOf(TreeCountedRow row) =>
            changed.Children.TryGetValue(row, out var children) ? children : Array.Empty<TreeCountedRow>();

        public ListTreeRowKey GroupKeyOf(TreeCountedRow owner) => GroupKeyOf(owner, plan);

        public static TreeMoveChanges Of(ListTreeCountedTree tree, TreeMovePlan plan)
        {
            var holders = new HashSet<TreeCountedRow>(tree.RowsOf(plan.To));
            var hiddenListOwners = new HashSet<TreeCountedRow>(tree.OwnersOf(plan.To).Where(owner => IsHiddenListOwner(owner, plan, holders)));
            var openedRows = new HashSet<TreeCountedRow>();
            var openedKeys = new HashSet<ListTreeRowKey>();
            if (plan.IsInItsOwnList)
                OpenKey(tree, plan.Holder, openedRows, openedKeys);
            else
                OpenHolders(tree, plan, holders, hiddenListOwners, openedRows, openedKeys);

            var changed = new HashSet<TreeCountedRow> { tree.Root };
            var changedChildren = new Dictionary<TreeCountedRow, List<TreeCountedRow>>();
            foreach (var row in openedRows.Concat(holders).Concat(hiddenListOwners))
                AddChanged(tree, row, changed, changedChildren);

            AddLeavingRows(tree, changed, changedChildren);
            foreach (var children in changedChildren.Values)
                children.Sort((first, second) => first.Index.CompareTo(second.Index));

            return new TreeMoveChanges(plan, holders, hiddenListOwners, new Opened(openedRows, openedKeys), new Changed(changed, changedChildren));
        }

        private static bool IsHiddenListOwner(TreeCountedRow owner, TreeMovePlan plan, IReadOnlySet<TreeCountedRow> holders) =>
            !holders.Contains(owner) && plan.HidesListIn(owner.Children.Select(child => child.Model));

        private static ListTreeRowKey GroupKeyOf(TreeCountedRow owner, TreeMovePlan plan) => new(plan.To, owner.Row.Key);

        // A move to another list opens every row that shows that list. A move in its own list opens only the holder of the slot.
        private static void OpenHolders(ListTreeCountedTree tree, TreeMovePlan plan, IEnumerable<TreeCountedRow> holders, IEnumerable<TreeCountedRow> hiddenListOwners,
            HashSet<TreeCountedRow> openedRows, HashSet<ListTreeRowKey> openedKeys)
        {
            foreach (var holder in holders)
                AddWithParents(tree, holder, openedRows);

            foreach (var owner in hiddenListOwners)
            {
                openedKeys.Add(GroupKeyOf(owner, plan));
                AddWithParents(tree, owner, openedRows);
            }
        }

        private static void OpenKey(ListTreeCountedTree tree, ListTreeRowKey? key, HashSet<TreeCountedRow> openedRows, HashSet<ListTreeRowKey> openedKeys)
        {
            for (; key != null; key = key.Parent)
            {
                if (tree.RowOf(key) is { } row)
                {
                    AddWithParents(tree, row, openedRows);
                    return;
                }

                openedKeys.Add(key);
            }
        }

        private static void AddWithParents(ListTreeCountedTree tree, TreeCountedRow row, HashSet<TreeCountedRow> rows)
        {
            TreeCountedRow? next = row;
            while (next != null && rows.Add(next))
                next = tree.ParentOf(next);
        }

        // A row changes when a row under it changes, so the root always changes. An opened row changes.
        private static void AddChanged(ListTreeCountedTree tree, TreeCountedRow row, HashSet<TreeCountedRow> changed,
            Dictionary<TreeCountedRow, List<TreeCountedRow>> changedChildren)
        {
            TreeCountedRow? next = row;
            while (next != null && changed.Add(next))
            {
                var parent = tree.ParentOf(next);
                if (parent != null)
                    AddTo(changedChildren, parent, next);

                next = parent;
            }
        }

        // A row of the source that leaves its list counts as a changed child of that list.
        private static void AddLeavingRows(ListTreeCountedTree tree, HashSet<TreeCountedRow> changed, Dictionary<TreeCountedRow, List<TreeCountedRow>> changedChildren)
        {
            foreach (var row in tree.LeavingRows)
            {
                if (changed.Contains(row) || tree.ParentOf(row) is not { } list)
                    continue;

                AddTo(changedChildren, list, row);
                AddChanged(tree, list, changed, changedChildren);
            }
        }

        private static void AddTo(Dictionary<TreeCountedRow, List<TreeCountedRow>> children, TreeCountedRow parent, TreeCountedRow row)
        {
            if (!children.TryGetValue(parent, out var list))
                children.Add(parent, list = new List<TreeCountedRow>());

            list.Add(row);
        }

        // The rows that the drop opens, and the keys of the group rows of hidden lists that it opens.
        private sealed record Opened(IReadOnlySet<TreeCountedRow> Rows, IReadOnlySet<ListTreeRowKey> Keys);

        // The rows that the move changes, and for each the changed children.
        private sealed record Changed(IReadOnlySet<TreeCountedRow> Rows, IReadOnlyDictionary<TreeCountedRow, List<TreeCountedRow>> Children);
    }
}
