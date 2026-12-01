// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas
{
    public sealed class AreaTree : ObservableObject
    {
        private const double HalfRatio = 0.5;

        private readonly HashSet<AreaNode> watchedNodes = new();

        private AreaNode root;
        private AreaLeaf? maximized;
        private EventHandler? changed;

        public AreaTree(AreaNode root)
        {
            this.root = root;
        }

        // Raised at a change of Root or of a property of a node in the tree. A change of Maximized raises nothing.
        // The tree watches its nodes from the first handler on.
        public event EventHandler? Changed
        {
            add
            {
                WatchNodes();
                changed += value;
            }
            remove => changed -= value;
        }

        public AreaNode Root
        {
            get => root;
            private set
            {
                if (SetProperty(ref root, value))
                {
                    OnTreeChanged();
                }
            }
        }

        // The leaf that fills the window, or null when the whole tree shows.
        public AreaLeaf? Maximized
        {
            get => maximized;
            private set => SetProperty(ref maximized, value);
        }

        // Puts a new area with the same key after the area. The new split takes the place of the area.
        public AreaSplit SplitArea(AreaLeaf area, SplitDirection direction) => SplitAreaAt(area, direction, HalfRatio);

        // Like SplitArea, with the share of the old area given.
        public AreaSplit SplitAreaAt(AreaLeaf area, SplitDirection direction, double ratio)
        {
            if (!AreaSplitShare.IsShare(ratio))
            {
                throw new ArgumentOutOfRangeException(nameof(ratio), ratio, "The ratio is not a share.");
            }

            var parent = ParentOf(area);
            EnsureInTree(area, parent);
            var split = new AreaSplit(direction, ratio, area, new AreaLeaf(area.Key));
            ReplaceNode(parent, area, split);
            return split;
        }

        // Keeps one child of the split. The kept child takes the place of the split.
        public void JoinArea(AreaSplit split, AreaSide keep)
        {
            var parent = ParentOf(split);
            EnsureInTree(split, parent);
            var removed = split.ChildAt(OtherSide(keep));
            ReplaceNode(parent, split, split.ChildAt(keep));
            if (Maximized != null && NodesFrom(removed).Contains(Maximized))
            {
                RestoreAreas();
            }
        }

        public void SwapAreas(AreaSplit split)
        {
            EnsureInTree(split, ParentOf(split));
            split.SetChildren(split.Second, split.First);
            split.Ratio = 1 - split.Ratio;
        }

        public void MaximizeArea(AreaLeaf area)
        {
            EnsureInTree(area, ParentOf(area));
            Maximized = area;
        }

        public void RestoreAreas()
        {
            Maximized = null;
        }

        // Restores the tree when an area is maximized. Else maximizes the area.
        public void ToggleMaximizeArea(AreaLeaf area)
        {
            if (Maximized != null)
            {
                RestoreAreas();
            }
            else
            {
                MaximizeArea(area);
            }
        }

        // The parent split of the area joins and keeps the other area. The root area stays.
        public void CloseArea(AreaLeaf area)
        {
            var parent = ParentOf(area);
            if (parent == null)
            {
                return;
            }

            var keep = AreaSide.First;
            if (parent.First == area)
            {
                keep = AreaSide.Second;
            }

            JoinArea(parent, keep);
        }

        // Only an area in a split can close.
        public bool CanClose(AreaLeaf area) => ParentOf(area) != null;

        // The nodes in pre-order: a split comes before its children, and the nodes of First come before the nodes of Second.
        public IReadOnlyList<AreaNode> Nodes() => NodesFrom(Root);

        // The leaves in reading order: the leaves of First come before the leaves of Second.
        public IReadOnlyList<AreaLeaf> Leaves() => Nodes().OfType<AreaLeaf>().ToList();

        // The split that holds the node, or null when the node is the root or not in the tree.
        private AreaSplit? ParentOf(AreaNode node) => FindParent(Root, node);

        private void OnNodeChanged(object? sender, PropertyChangedEventArgs e) => OnTreeChanged();

        private void OnTreeChanged()
        {
            WatchNodes();
            changed?.Invoke(this, EventArgs.Empty);
        }

        // Watches the nodes in the tree and stops to watch the nodes that left it.
        private void WatchNodes()
        {
            var nodes = new HashSet<AreaNode>(Nodes());
            foreach (var node in watchedNodes)
            {
                if (!nodes.Contains(node))
                {
                    node.PropertyChanged -= OnNodeChanged;
                }
            }

            foreach (var node in nodes)
            {
                if (!watchedNodes.Contains(node))
                {
                    node.PropertyChanged += OnNodeChanged;
                }
            }

            watchedNodes.Clear();
            watchedNodes.UnionWith(nodes);
        }

        private static AreaSide OtherSide(AreaSide side)
        {
            if (side == AreaSide.First)
            {
                return AreaSide.Second;
            }

            return AreaSide.First;
        }

        private static List<AreaNode> NodesFrom(AreaNode start)
        {
            var nodes = new List<AreaNode>();
            AddNodes(start, nodes);
            return nodes;
        }

        private static void AddNodes(AreaNode node, List<AreaNode> nodes)
        {
            nodes.Add(node);
            if (node is AreaSplit split)
            {
                AddNodes(split.First, nodes);
                AddNodes(split.Second, nodes);
            }
        }

        private void EnsureInTree(AreaNode node, AreaSplit? parent)
        {
            if (node == Root || parent != null)
            {
                return;
            }

            throw new ArgumentException("The area is not in the tree.", nameof(node));
        }

        private void ReplaceNode(AreaSplit? parent, AreaNode node, AreaNode replacement)
        {
            if (parent == null)
            {
                Root = replacement;
            }
            else if (parent.First == node)
            {
                parent.First = replacement;
            }
            else
            {
                parent.Second = replacement;
            }
        }

        private static AreaSplit? FindParent(AreaNode current, AreaNode node)
        {
            if (current is not AreaSplit split)
            {
                return null;
            }

            if (split.First == node || split.Second == node)
            {
                return split;
            }

            return FindParent(split.First, node) ?? FindParent(split.Second, node);
        }
    }
}
