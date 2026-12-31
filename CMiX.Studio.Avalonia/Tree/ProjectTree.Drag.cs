// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree;

public sealed partial class ProjectTree
{
    private bool isDragging;

    public bool IsDragging
    {
        get => isDragging;
        private set
        {
            if (isDragging == value)
                return;

            isDragging = value;
            OnPropertyChanged();
            FocusSearchCommand.NotifyCanExecuteChanged();
            ClearSearchCommand.NotifyCanExecuteChanged();
        }
    }

    public TreeDropRules DropRules => dropRules;

    public bool CanDrag(TreeNode node) => !Search.IsSearchActive && dragState.CanDrag(node);

    public bool CanDrop(TreeNode source, TreeNode target, DropPosition position) => dragState.CanDrop(source, target, position);

    public void BeginDrag(TreeNode source) => BeginDrag([source]);

    // A block of entries: an entry is lit only where every node of the block can go.
    public void BeginDrag(IReadOnlyList<TreeNode> sources)
    {
        IsDragging = true;
        dragState.MarkEntries(root, sources);
    }

    public void EndDrag()
    {
        IsDragging = false;
        dragState.ClearEntries();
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
                var inspected = ReferenceEquals(Inspector.InspectedNode, source);
                move = drop.Move(root, source, target, position);
                if (move.MovedNode is { } moved)
                {
                    Selection.Select(moved, SelectionOrigin.Program);
                    if (inspected)
                        Inspector.Inspect(moved);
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
                var inspected = nodes.FirstOrDefault(source => ReferenceEquals(Inspector.InspectedNode, source))?.Item;
                move = drop.MoveBlock(root, nodes, target, position);
                if (move.Refusal is not null && move.MovedNodes.Count > 0)
                {
                    TakeBack(transaction);
                }
                else if (move.MovedNodes.Count > 0)
                {
                    Selection.SelectBlock(MovedNodeOf(move, pressedItem) ?? move.MovedNodes[^1], move.MovedNodes);
                    if (inspected is not null && MovedNodeOf(move, inspected) is { } moved)
                        Inspector.Inspect(moved);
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

    // A drop moves whole or not at all: the entries that moved before a refusal or an error go back.
    private void TakeBack(Transaction transaction)
    {
        transaction.Revert();
        Inspector.ShowSelectedAfterUndo();
    }

    public void LogDropError(TreeNode source, Exception exception) => drop.LogError(source, exception);

    private static TreeNode? MovedNodeOf(DropBlockMove move, object? item) =>
        move.MovedNodes.FirstOrDefault(node => ReferenceEquals(node.Item, item));
}
