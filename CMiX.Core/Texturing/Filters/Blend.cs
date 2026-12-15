// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    public partial class Blend : ControlBase
    {
        public Blend(PartFactory parts)
        {
            BlendMode = parts.Value<BlendMode>();
            Opacity = parts.Modulatable<float>().Labeled(nameof(Opacity));
        }

        public GenericValue<BlendMode> BlendMode { get; set; }
        public ModulatableValue<float> Opacity { get; }

        [ObservableProperty]
        private bool isExpanded = false;
    }
}
