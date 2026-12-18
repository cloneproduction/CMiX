// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas.Tree
{
    public sealed class AreaTree : ObservableObject
    {
        private const double HalfRatio = 0.5;

        private AreaLeaf? maximized;

        public AreaTree(AreaNode root)
        {
            Root = root;
            root.Changed += OnRootChanged;
        }

        // Raised at a change of Root or of a node in the tree. A change of Maximized raises nothing.
        public event EventHandler? Changed;

        public AreaNode Root { get; private set; }

        // The leaf that fills the window, or null when the whole tree shows.
        public AreaLeaf? Maximized
        {
            get => maximized;
            private set => SetProperty(ref maximized, value);
        }

        // The nodes in reading order: a split, then the nodes of First, then the nodes of Second.
        public IReadOnlyList<AreaNode> Nodes() => Root.Nodes().ToList();

        public IReadOnlyList<AreaLeaf> Leaves() => Root.Nodes().OfType<AreaLeaf>().ToList();

        public IReadOnlyList<AreaSplit> Edges() => Root.Nodes().OfType<AreaSplit>().ToList();

        public AreaSplit SplitArea(AreaLeaf area, SplitDirection direction) => SplitAreaAt(area, direction, HalfRatio);

        // Puts a new area with the same key after the area. The ratio is the share of the old area.
        public AreaSplit SplitAreaAt(AreaLeaf area, SplitDirection direction, double ratio)
        {
            if (!AreaSplit.IsShare(ratio))
            {
                throw new ArgumentOutOfRangeException(nameof(ratio), ratio, "The ratio is not a share.");
            }

            EnsureInTree(area);
            var parent = area.Parent;
            var split = new AreaSplit(direction, ratio, area, new AreaLeaf(area.Key));
            Replace(parent, area, split);
            return split;
        }

        // Keeps one child of the split. The kept child takes the place of the split.
        public void JoinArea(AreaSplit split, AreaSide keep)
        {
            EnsureInTree(split);
            Replace(split.Parent, split, split.ChildAt(keep));
            if (Maximized != null && !IsInTree(Maximized))
            {
                RestoreAreas();
            }
        }

        public void SwapAreas(AreaSplit split)
        {
            EnsureInTree(split);
            split.Swap();
        }

        // The sibling of the area takes the place of their split. The root area stays.
        public void CloseArea(AreaLeaf area)
        {
            if (!CanClose(area))
            {
                return;
            }

            var keep = AreaSide.First;
            if (area == area.Parent!.First)
            {
                keep = AreaSide.Second;
            }

            JoinArea(area.Parent, keep);
        }

        // Only an area in a split can close. An area that left the tree can still have its old parent.
        public bool CanClose(AreaLeaf area) => area.Parent != null && IsInTree(area);

        public void MaximizeArea(AreaLeaf area)
        {
            EnsureInTree(area);
            Maximized = area;
        }

        public void RestoreAreas() => Maximized = null;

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

        private void OnRootChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);

        private bool IsInTree(AreaNode node) => Root.Nodes().Contains(node);

        private void EnsureInTree(AreaNode node)
        {
            if (!IsInTree(node))
            {
                throw new ArgumentException("The area is not in the tree.", nameof(node));
            }
        }

        private void Replace(AreaSplit? parent, AreaNode node, AreaNode replacement)
        {
            if (parent != null)
            {
                parent.Replace(node, replacement);
                return;
            }

            Root.Changed -= OnRootChanged;
            Root = replacement;
            Root.Parent = null;
            Root.Changed += OnRootChanged;
            OnPropertyChanged(nameof(Root));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
