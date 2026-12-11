// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Edge : TextureFilterBase
    {
        public Edge(PartFactory parts) : base(parts)
        {
            Method = parts.Value<EdgeMethod>().Labeled(nameof(Method));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Gain = parts.Modulatable<float>().Labeled(nameof(Gain));
            Threshold = parts.Modulatable<float>().Labeled(nameof(Threshold));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));
            Ramp = parts.Value<Ramp>().Labeled(nameof(Ramp));
            Cycles = parts.Modulatable<float>().Labeled(nameof(Cycles));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
            Desaturate = parts.Modulatable<float>().Labeled(nameof(Desaturate));

            // The order of the shader pins.
            Bindables = new() { Radius, Mip, Gain, Threshold, Softness, Invert, Cycles, Phase, Desaturate };
        }

        public GenericValue<EdgeMethod> Method { get; set; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Gain { get; }
        public ModulatableValue<float> Threshold { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableValue<float> Invert { get; }
        public GenericValue<Ramp> Ramp { get; set; }
        public ModulatableValue<float> Cycles { get; }
        public ModulatableValue<float> Phase { get; }
        public ModulatableValue<float> Desaturate { get; }

        [ObservableProperty]
        private bool rampIsExpanded;
    }
}
