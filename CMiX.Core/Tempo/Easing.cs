// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CommunityToolkit.Mvvm.ComponentModel;
using VL.Lib.Mathematics;
namespace CMiX.Core.Tempo
{
    public partial class Easing : ControlBase
    {
        public Easing(PartFactory parts)
        {
            IsEnabled = parts.Value<bool>();
            Transition = parts.Value<TweenerTransition>();
            Mode = parts.Value<TweenerMode>();
        }

        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<TweenerTransition> Transition { get; set; }
        public GenericValue<TweenerMode> Mode { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
