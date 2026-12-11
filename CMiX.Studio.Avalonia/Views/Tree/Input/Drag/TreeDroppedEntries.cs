// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Drag
{
    // The drop of a drag of the tree: one undo step that selects the moved items, the open states of before the drag, and a flash on each entry.
    internal sealed class TreeDroppedEntries : TreeBehavior
    {
        public TreeDropping Start(ProjectTree project, TreeDragNodes nodes, TreeSlot slot, IReadOnlyList<TreeCardOpenState> openBefore)
        {
            var items = nodes.Nodes.Select(node => node.Item).ToArray();
            var drop = nodes.IsBlock
                ? project.DropBlockAsync(nodes.Nodes, nodes.Pressed, slot.Target, slot.Position)
                : project.DropAsync(nodes.Pressed, slot.Target, slot.Position);
            var dropped = project.SelectedNodesOf(items);
            foreach (var node in dropped)
                OpenStateOf(openBefore, node)?.RestoreOn(node);
            return new TreeDropping(drop, dropped);
        }

        // The session ends between the start and the show, so the flash shows on the entries of the live tree. The selection reveals the entry.
        public void Show(TreeDropping dropping)
        {
            Context.Entries.ApplyTreeChanges();
            foreach (var dropped in dropping.Dropped)
                Context.Entries.EntryOf(dropped)?.Flash();
            _ = ObserveAsync(dropping.Drop);
        }

        private static TreeCardOpenState? OpenStateOf(IReadOnlyList<TreeCardOpenState> states, TreeNode node) =>
            states.FirstOrDefault(state => ReferenceEquals(state.Model, TreeEntryKey.ModelOf(node)));

        private static async Task ObserveAsync(Task drop)
        {
            try
            {
                await drop;
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"PanelProjectTree: the drop failed. {exception}");
            }
        }
    }
}
