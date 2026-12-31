// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drop;

// One drop of the tree: the move of the entries and the selection of the moved entries are one undo step.
public sealed class TreeDropEdit
{
    private readonly TransactionManager transactions;
    private readonly TreeDrop drop;
    private readonly TreeSelection selection;
    private readonly TreeInspector inspector;
    private readonly Func<TreeNode> root;

    // The root is made after the parts, so it is read later.
    public TreeDropEdit(TransactionManager transactions, TreeDrop drop, TreeSelection selection, TreeInspector inspector, Func<TreeNode> root)
    {
        this.transactions = transactions;
        this.drop = drop;
        this.selection = selection;
        this.inspector = inspector;
        this.root = root;
    }

    // The move and the selection of the moved item are one undo step. An error takes the whole drop back.
    public void Drop(TreeNode source, TreeNode target, DropPosition position)
    {
        DropMove move;
        using (var transaction = transactions.Begin())
        {
            try
            {
                // Read before the drop: the drop removes the source node, and NodeRemoved moves the inspector.
                var inspected = ReferenceEquals(inspector.InspectedNode, source);
                move = drop.Move(root(), source, target, position);
                if (move.MovedNode is { } moved)
                {
                    selection.Select(moved, SelectionOrigin.Program);
                    if (inspected)
                        inspector.Inspect(moved);
                }
            }
            catch
            {
                TakeBack(transaction);
                throw;
            }
        }

        drop.LogBlock(source, target, position, move.Outcome);
    }

    // The moves of the entries of a block and the selection of the moved entries are one undo step. The pressed entry stays the selected node.
    public void DropBlock(IReadOnlyList<TreeNode> nodes, TreeNode pressed, TreeNode target, DropPosition position)
    {
        DropBlockMove move;
        var pressedItem = pressed.Item;
        using (var transaction = transactions.Begin())
        {
            try
            {
                // Read before the drop: the drop removes the source nodes, and NodeRemoved moves the inspector.
                var inspected = nodes.FirstOrDefault(source => ReferenceEquals(inspector.InspectedNode, source))?.Item;
                move = drop.MoveBlock(root(), nodes, target, position);
                if (move.Refusal is not null && move.MovedNodes.Count > 0)
                {
                    TakeBack(transaction);
                }
                else if (move.MovedNodes.Count > 0)
                {
                    selection.SelectBlock(MovedNodeOf(move, pressedItem) ?? move.MovedNodes[^1], move.MovedNodes);
                    if (inspected is not null && MovedNodeOf(move, inspected) is { } moved)
                        inspector.Inspect(moved);
                }
            }
            catch
            {
                TakeBack(transaction);
                throw;
            }
        }

        if (move.Refusal is { } refusal)
            drop.LogBlock(refusal.Source, refusal.Target, refusal.Position, refusal.Outcome);
    }

    public void LogDropError(TreeNode source, Exception exception) => drop.LogError(source, exception);

    // A drop moves whole or not at all: the entries that moved before a refusal or an error go back.
    private void TakeBack(Transaction transaction)
    {
        transaction.Revert();
        inspector.ShowSelectedAfterUndo();
    }

    private static TreeNode? MovedNodeOf(DropBlockMove move, object? item) =>
        move.MovedNodes.FirstOrDefault(node => ReferenceEquals(node.Item, item));
}
