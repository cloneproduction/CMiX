// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas.Tree
{
    public partial class AreaSplit : AreaNode
    {
        [ObservableProperty]
        private SplitDirection direction;

        // The share of the first child, from 0 to 1.
        [ObservableProperty]
        private double ratio;

        public AreaSplit(SplitDirection direction, double ratio, AreaNode first, AreaNode second)
        {
            this.direction = direction;
            this.ratio = ratio;
            First = first;
            Second = second;
            first.Parent = this;
            second.Parent = this;
        }

        public AreaNode First { get; private set; }

        public AreaNode Second { get; private set; }

        public override T Match<T>(Func<AreaSplit, T> split, Func<AreaLeaf, T> leaf) => split(this);

        public override void Match(Action<AreaSplit> split, Action<AreaLeaf> leaf) => split(this);

        public static bool IsShare(double value) => value > 0 && value < 1;

        public AreaNode ChildAt(AreaSide side)
        {
            if (side == AreaSide.First)
            {
                return First;
            }

            return Second;
        }

        internal override IEnumerable<AreaNode> Nodes() => base.Nodes().Concat(First.Nodes()).Concat(Second.Nodes());

        internal void Replace(AreaNode child, AreaNode replacement)
        {
            var side = nameof(Second);
            if (child == First)
            {
                First = replacement;
                side = nameof(First);
            }
            else
            {
                Second = replacement;
            }

            // A child that left the tree tells it nothing. A child that moved into the replacement has a new parent already.
            if (child.Parent == this)
            {
                child.Parent = null;
            }

            replacement.Parent = this;
            OnPropertyChanged(side);
        }

        // The two children change places and keep their sizes.
        internal void Swap()
        {
            var first = First;
            First = Second;
            Second = first;
            Ratio = 1 - Ratio;
            OnPropertyChanged(nameof(First));
            OnPropertyChanged(nameof(Second));
        }
    }
}
