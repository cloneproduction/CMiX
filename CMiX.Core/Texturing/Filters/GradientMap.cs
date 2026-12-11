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
    [FilterCategory(FilterCategory.Color)]
    public partial class GradientMap : TextureFilterBase
    {
        public GradientMap(PartFactory parts) : base(parts)
        {
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Low = parts.Modulatable<float>().Labeled(nameof(Low));
            High = parts.Modulatable<float>().Labeled(nameof(High));
            Blur = parts.Modulatable<float>().Labeled(nameof(Blur));
            Ramp = parts.Value<Ramp>().Labeled(nameof(Ramp));
            Cycles = parts.Modulatable<float>().Labeled(nameof(Cycles));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
            Soften = parts.Modulatable<float>().Labeled(nameof(Soften));

            // The order of the shader pins.
            Bindables = new() { Low, High, Blur, Cycles, Phase, Soften };
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Low { get; }
        public ModulatableValue<float> High { get; }
        public ModulatableValue<float> Blur { get; }
        public GenericValue<Ramp> Ramp { get; set; }
        public ModulatableValue<float> Cycles { get; }
        public ModulatableValue<float> Phase { get; }
        public ModulatableValue<float> Soften { get; }

        [ObservableProperty]
        private bool rampIsExpanded;
    }
}
