// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    public partial class Blend : ControlBase, IBlendable
    {
        public Blend(GenericValue<BlendMode> blendMode,
                     GenericValue<float> opacity)
        {
            BlendMode = blendMode;
            Opacity = opacity;
        }

        public GenericValue<BlendMode> BlendMode { get; set; }
        public GenericValue<float> Opacity { get; set; }

        [ObservableProperty]
        private bool isExpanded = false;
    }
}
