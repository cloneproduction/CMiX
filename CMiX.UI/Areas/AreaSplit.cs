// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas
{
    public partial class AreaSplit : AreaNode
    {
        [ObservableProperty]
        private SplitDirection direction;

        // The share of the first child, from 0 to 1.
        [ObservableProperty]
        private double ratio;

        private AreaNode first;
        private AreaNode second;

        public AreaSplit(SplitDirection direction, double ratio, AreaNode first, AreaNode second)
        {
            this.direction = direction;
            this.ratio = ratio;
            this.first = first;
            this.second = second;
        }

        public AreaNode First
        {
            get => first;
            internal set => SetProperty(ref first, value);
        }

        public AreaNode Second
        {
            get => second;
            internal set => SetProperty(ref second, value);
        }

        public AreaNode ChildAt(AreaSide side)
        {
            if (side == AreaSide.First)
            {
                return First;
            }

            return Second;
        }

        // Sets both children before it raises a change, so a view never sees a node in two places.
        internal void SetChildren(AreaNode first, AreaNode second)
        {
            OnPropertyChanging(nameof(First));
            OnPropertyChanging(nameof(Second));
            this.first = first;
            this.second = second;
            OnPropertyChanged(nameof(First));
            OnPropertyChanged(nameof(Second));
        }
    }
}
