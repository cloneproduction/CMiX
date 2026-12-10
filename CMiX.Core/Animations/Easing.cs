// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;
using VL.Lib.Mathematics;
namespace CMiX.Core.Animations
{
    public partial class Easing : ControlBase
    {
        public Easing(GenericValue<bool> isEnabled, 
                      GenericValue<TweenerTransition> tweenerTransition, 
                      GenericValue<TweenerMode> tweenerMode)
        {
            IsEnabled = isEnabled;
            Transition = tweenerTransition;
            Mode = tweenerMode;
        }

        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<TweenerTransition> Transition { get; set; }
        public GenericValue<TweenerMode> Mode { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
