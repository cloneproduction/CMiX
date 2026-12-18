// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree
{
    public sealed class TreeOpenState
    {
        private readonly IEntryCloser entryCloser;

        internal TreeOpenState(IEntryCloser entryCloser)
        {
            this.entryCloser = entryCloser;
        }

        public void ExpandBranch(TreeNode target)
        {
            foreach (var node in TreeWalk.AllEntries(new[] { target }).Where(node => node.Children.Count > 0))
                node.IsExpanded = true;
        }

        public void CloseLevel(IEnumerable<TreeNode> roots, TreeNode? target)
        {
            var open = TreeWalk.VisibleEntries(roots).Where(node => node.IsExpanded && node.Children.Count > 0).ToList();
            if (open.Count == 0)
                return;

            var depth = open.Max(TreeWalk.DepthOf);
            CloseEntries(open.Where(node => TreeWalk.DepthOf(node) == depth).ToList(), target);
        }

        public void OpenLevel(IEnumerable<TreeNode> roots)
        {
            var closed = TreeWalk.VisibleEntries(roots).Where(node => !node.IsExpanded && node.Children.Count > 0).ToList();
            if (closed.Count == 0)
                return;

            var depth = closed.Min(TreeWalk.DepthOf);
            foreach (var node in closed.Where(node => TreeWalk.DepthOf(node) == depth))
                node.IsExpanded = true;
        }

        // Also an entry under a closed entry, so an entry opens later with its children closed.
        public void CollapseAll(IEnumerable<TreeNode> roots, TreeNode? target)
        {
            var open = TreeWalk.AllEntries(roots).Where(node => node.IsExpanded && node.Children.Count > 0).ToList();
            if (open.Count > 0)
                CloseEntries(open, target);
        }

        public IReadOnlyList<TreeNode> CollapseOthers(IEnumerable<TreeNode> roots, TreeNode target)
        {
            var closed = new List<TreeNode>();
            var path = new HashSet<TreeNode>(TreeWalk.ParentsOf(target));
            foreach (var node in TreeWalk.AllEntries(roots))
            {
                if (path.Contains(node))
                    node.IsExpanded = true;
                else if (!ReferenceEquals(node, target) && node.IsExpanded && node.Children.Count > 0)
                {
                    node.IsExpanded = false;
                    closed.Add(node);
                }
            }

            return closed;
        }

        public void OpenParents(TreeNode node)
        {
            foreach (var parent in TreeWalk.ParentsOf(node))
                parent.IsExpanded = true;
        }

        // The view keeps still the highest parent of the target that closes, else the target.
        private void CloseEntries(IReadOnlyList<TreeNode> entries, TreeNode? target)
        {
            var closing = new HashSet<TreeNode>(entries);
            var anchor = target is not null ? TreeWalk.ParentsOf(target).LastOrDefault(closing.Contains) ?? target : null;
            entryCloser.CloseEntriesInView(anchor, () =>
            {
                foreach (var node in entries)
                    node.IsExpanded = false;
                return entries;
            });
        }
    }
}
