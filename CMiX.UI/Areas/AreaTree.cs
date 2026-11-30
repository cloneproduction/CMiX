// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas
{
    public sealed class AreaTree : ObservableObject
    {
        private const double HalfRatio = 0.5;

        private AreaNode root;
        private AreaLeaf? maximized;

        public AreaTree(AreaNode root)
        {
            this.root = root;
        }

        public AreaNode Root
        {
            get => root;
            private set => SetProperty(ref root, value);
        }

        /// <summary>The leaf that fills the window, or null when the whole tree shows.</summary>
        public AreaLeaf? Maximized
        {
            get => maximized;
            private set => SetProperty(ref maximized, value);
        }

        /// <summary>Puts a new area with the same key after the area. The new split takes the place of the area.</summary>
        public AreaSplit SplitArea(AreaLeaf area, SplitDirection direction)
        {
            EnsureInTree(area);
            var split = new AreaSplit(direction, HalfRatio, area, new AreaLeaf(area.Key));
            ReplaceNode(area, split);
            return split;
        }

        /// <summary>Keeps one child of the split. The kept child takes the place of the split.</summary>
        public AreaNode JoinArea(AreaSplit split, AreaSide keep)
        {
            EnsureInTree(split);
            var kept = split.Second;
            if (keep == AreaSide.First)
            {
                kept = split.First;
            }

            ReplaceNode(split, kept);
            if (Maximized != null && !Contains(Root, Maximized))
            {
                RestoreAreas();
            }

            return kept;
        }

        public void SwapAreas(AreaSplit split)
        {
            EnsureInTree(split);
            var first = split.First;
            split.First = split.Second;
            split.Second = first;
            split.Ratio = 1 - split.Ratio;
        }

        public void MaximizeArea(AreaLeaf area)
        {
            EnsureInTree(area);
            Maximized = area;
        }

        public void RestoreAreas()
        {
            Maximized = null;
        }

        private void EnsureInTree(AreaNode node)
        {
            if (!Contains(Root, node))
            {
                throw new ArgumentException("The area is not in the tree.", nameof(node));
            }
        }

        private void ReplaceNode(AreaNode node, AreaNode replacement)
        {
            var parent = FindParent(Root, node);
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

        private static bool Contains(AreaNode current, AreaNode node)
        {
            if (current == node)
            {
                return true;
            }

            if (current is AreaSplit split)
            {
                return Contains(split.First, node) || Contains(split.Second, node);
            }

            return false;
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
