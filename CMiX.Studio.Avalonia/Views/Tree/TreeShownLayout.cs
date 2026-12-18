// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree
{
    // What the entries of the tree show: the arrangement of the live tree, or the look of a drag until the drag ends.
    internal sealed class TreeShownLayout
    {
        private readonly TreeEntryControls entryControls;
        private readonly TreeSurfaces surfaces;

        private TreeArrangement arrangement = TreeArrangement.Empty;
        private TreeDragLook? dragLook;

        public TreeShownLayout(TreeEntryControls entryControls, TreeSurfaces surfaces)
        {
            this.entryControls = entryControls;
            this.surfaces = surfaces;
        }

        public TreeLayout LiveLayout => arrangement.Layout;

        public IReadOnlyList<TreeEntry> LiveEntries => arrangement.Entries;

        public TreeLayout Layout => dragLook?.Layout ?? arrangement.Layout;

        public bool IsDragShown => dragLook is not null;

        public void Arrange(IEnumerable<TreeNode> roots, TreeSizes sizes, TreeSearchFilter filter)
        {
            arrangement = TreeArrangement.Of(roots, sizes, filter);
            Show();
        }

        // The entries take the places of the candidate of a drag, until the drag ends.
        public void ShowDrag(TreeDragLook look)
        {
            dragLook = look;
            Show();
        }

        public void EndDrag()
        {
            dragLook = null;
            surfaces.EndDrag();
        }

        public void Show()
        {
            if (dragLook is { } look)
            {
                entryControls.ShowDrag(look);
                surfaces.ShowDrag(look);
            }
            else
            {
                entryControls.Show(arrangement.Entries, arrangement.Layout);
                surfaces.Show(arrangement.Entries, arrangement.Layout);
            }
        }
    }
}
