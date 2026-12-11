// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree
{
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

        public bool CanDrag(TreeNode node) => !IsSearchActive && dragState.CanDrag(node);

        public bool CanDrop(TreeNode source, TreeNode target, DropPosition position) => dragState.CanDrop(source, target, position);

        public void BeginDrag(TreeNode source) => BeginDrag(new[] { source });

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

        // The move and the selection of the moved item are one undo step.
        public async Task DropAsync(TreeNode source, TreeNode target, DropPosition position)
        {
            DropMove move;
            using (transactions.Begin())
            {
                // Read before the drop: the drop removes the source node, and NodeRemoved passes the inspector up.
                var inspected = ReferenceEquals(inspectedNode, source);
                move = drop.Move(root, source, target, position);
                if (move.MovedNode is { } moved)
                {
                    Select(moved, SelectionOrigin.Program);
                    if (inspected)
                        Inspect(moved);
                }
            }

            await drop.NoticeBlockAsync(source, target, move.Outcome);
        }

        // The moves of the entries of a block and the selection of the moved entries are one undo step. The pressed entry stays the selected node.
        public async Task DropBlockAsync(IReadOnlyList<TreeNode> nodes, TreeNode pressed, TreeNode target, DropPosition position)
        {
            DropBlockMove move;
            var pressedItem = pressed.Item;
            using (var transaction = transactions.Begin())
            {
                // Read before the drop: the drop removes the source nodes, and NodeRemoved passes the inspector up.
                var inspected = nodes.FirstOrDefault(source => ReferenceEquals(inspectedNode, source))?.Item;
                move = drop.MoveBlock(root, nodes, target, position);
                if (move.Refusal != null && move.MovedNodes.Count > 0)
                {
                    // A block moves whole or not at all: the entries that moved before the refusal go back.
                    transaction.Revert();
                }
                else if (move.MovedNodes.Count > 0)
                {
                    SelectBlock(MovedNodeOf(move, pressedItem) ?? move.MovedNodes[^1], move.MovedNodes);
                    if (inspected != null && MovedNodeOf(move, inspected) is { } moved)
                        Inspect(moved);
                }
            }

            if (move.Refusal is { } refusal)
                await drop.NoticeBlockAsync(refusal.Source, refusal.Target, refusal.Outcome);
        }

        private static TreeNode? MovedNodeOf(DropBlockMove move, object? item) =>
            move.MovedNodes.FirstOrDefault(node => ReferenceEquals(node.Item, item));
    }
}
