// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add;

// One add of the tree: the new item and the selection of its row are one undo step.
public sealed class TreeAddEdit
{
    private readonly TransactionManager transactions;
    private readonly TreeAddCatalogue catalogue;
    private readonly TreeSelection selection;
    private readonly TreeInspector inspector;
    private readonly TreeSearch search;
    private readonly Func<TreeNode> root;

    // The root is made after the parts, so it is read later.
    public TreeAddEdit(TransactionManager transactions, TreeAddCatalogue catalogue, TreeSelection selection, TreeInspector inspector,
        TreeSearch search, Func<TreeNode> root)
    {
        this.transactions = transactions;
        this.catalogue = catalogue;
        this.selection = selection;
        this.inspector = inspector;
        this.search = search;
        this.root = root;
    }

    // No node gives the adds of the root stack.
    public IReadOnlyList<TreeAddGroup> GetAddGroups(TreeNode? node) => catalogue.GroupsFor(node ?? root());

    // No node gives the places from the root stack.
    public TreeAddPlaces PlacesOf(TreeAdd add, TreeNode? node) => TreeAddCatalogue.PlacesOf(add, node ?? root());

    // Runs the add at one of its places, as one undo step. Selects and inspects the new row under the owner row that the add used. A group can have two rows.
    // Gives the new row. When it is hidden, the selection, the cursor and the inspector stay and the result is null.
    // A search that does not show the new row ends.
    public TreeNode? AddItemAndSelect(TreeAdd add, TreeAddPlace place, Func<TreeNode, bool> isHidden)
    {
        if (ActionAt(add, place) is not { } execute)
            return null;

        var selected = selection.SelectedNode;
        var cursor = selection.CursorNode;
        var rowsBefore = place.Owner.Children.ToHashSet();
        using (transactions.Begin())
        {
            execute();
            if (NewRowOf(add, place, rowsBefore) is not { } row)
                return null;

            if (!isHidden(row))
            {
                selection.Select(row, SelectionOrigin.Program);
                // The search can move the cursor to a match during the add.
                selection.CursorNode = row;
                inspector.Inspect(row);
                search.ClearSearchThatHides(row);
                return row;
            }

            selection.Select(selected, SelectionOrigin.Program);
            selection.CursorNode = cursor;
            search.ClearSearchThatHides(row);
            return null;
        }
    }

    // The step that an undo takes back next.
    public IUndoCommand? LastStep => transactions.LastStep;

    // Undoes the add when it is the last step, and selects its target again, or the nearest parent that is still in the tree. Else false.
    // The inspector shows that row when the undo removes the shown row.
    public bool TakeBackAdd(TreeAddStep add)
    {
        if (!ReferenceEquals(LastStep, add.Step))
            return false;

        var shown = inspector.InspectedNode;
        transactions.Undo();
        var target = add.Target is null ? null : TreeWalk.NearestInTree(add.Target);
        if (ReferenceEquals(target, root()))
            target = null;

        // A selection can be an undo step. This one is a part of the undo.
        using (transactions.Suspend())
            selection.Select(target, SelectionOrigin.Program);
        selection.CursorNode = target;
        if (!ReferenceEquals(shown, inspector.InspectedNode))
            inspector.Inspect(target);
        return true;
    }

    private Action? ActionAt(TreeAdd add, TreeAddPlace place)
    {
        if (place == add.Places.Default)
            return add.Execute;

        return add.Type is { } type ? () => catalogue.AddAt(place, type) : null;
    }

    // A content that came in a new scene is the row inside the new row.
    private static TreeNode? NewRowOf(TreeAdd add, TreeAddPlace place, IReadOnlySet<TreeNode> rowsBefore)
    {
        var added = place.Owner.Children.FirstOrDefault(row => !rowsBefore.Contains(row));
        if (!place.IsInNewScene)
            return added;

        return added?.Children.FirstOrDefault(row => row.Item?.GetType() == add.Type);
    }
}
