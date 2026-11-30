// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas
{
    public partial class AreaSplit : AreaNode
    {
        [ObservableProperty]
        private SplitDirection direction;

        /// <summary>The share of the first child, from 0 to 1.</summary>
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
    }
}
