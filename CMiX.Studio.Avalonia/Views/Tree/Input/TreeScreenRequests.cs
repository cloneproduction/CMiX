// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views
{
    // The requests of the tree that the view answers. The tree asks only its active view, through the hooks of PanelProjectTree.
    internal sealed class TreeScreenRequests : TreeBehavior
    {
        private ProjectTree? tree;

        private PanelTreeRows Rows => Context.Rows;

        private TreeRowReveal Reveal => Part<TreeRowReveal>();

        private TreeScrollAnchor ScrollAnchor => Part<TreeScrollAnchor>();

        protected override void OnWatch(ProjectTree watched) => tree = watched;

        protected override void OnUnwatch()
        {
            if (tree == null)
                return;

            ScrollAnchor.EndHold();
            tree = null;
        }

        public void AddAtTarget()
        {
            if (tree is { } active)
                Part<TreeMenus>().OpenAddAtTarget(active);
        }

        public void OpenMenuAtTarget()
        {
            if (tree is { } active)
                Part<TreeMenus>().OpenMenuAtTarget(active);
        }

        public void RevealRow(TreeNode node) => Reveal.RevealRowToMiddle(node);

        public void StartGrab(TreeNode node) => Part<TreeGrab>().Start(node);

        public void StartRename(TreeNode node) => Rows.RowOf(node)?.StartRename();

        public void FocusTree()
        {
            if (tree is not { } active)
                return;

            var node = active.TargetNode ?? active.VisibleNodes().FirstOrDefault();
            if (node != null && Rows.RowOf(node) is { } row && row.Focus(NavigationMethod.Tab))
                return;

            Rows.RealizedRows.FirstOrDefault()?.Focus(NavigationMethod.Tab);
        }

        // The first row in view cannot be the anchor, because it can close away under a parent.
        public void CollapseOthers()
        {
            if (tree is not { } active || active.TargetNode is not { } target)
                return;

            if (ScrollAnchor.CaptureRow(target) is { } anchor)
            {
                ScrollAnchor.KeepStill(anchor, active.CloseOtherRows);
                return;
            }

            active.CloseOtherRows();
            Reveal.RevealRow(target);
        }

        // The hook CloseRowsInView of the view: the row of the node stays still when it is in view, else the first row in view.
        public void CloseRowsInView(TreeNode? node, Func<IReadOnlyList<TreeNode>> close)
        {
            var anchor = (node != null ? ScrollAnchor.CaptureRow(node) : null) ?? ScrollAnchor.CaptureFirstRowInView();
            ScrollAnchor.KeepStill(anchor, close);
        }
    }
}
