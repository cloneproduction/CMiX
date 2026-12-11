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
    public partial class Threshold : TextureFilterBase
    {
        public Threshold(PartFactory parts) : base(parts)
        {
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Low = parts.Modulatable<float>().Labeled(nameof(Low));
            High = parts.Modulatable<float>().Labeled(nameof(High));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Blur = parts.Modulatable<float>().Labeled(nameof(Blur));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));
            Ramp = parts.Value<Ramp>().Labeled(nameof(Ramp));
            Cycles = parts.Modulatable<float>().Labeled(nameof(Cycles));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));

            // The order of the shader pins.
            Bindables = new() { Low, High, Softness, Blur, Invert, Cycles, Phase };
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Low { get; }
        public ModulatableValue<float> High { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableValue<float> Blur { get; }
        public ModulatableValue<float> Invert { get; }
        public GenericValue<Ramp> Ramp { get; set; }
        public ModulatableValue<float> Cycles { get; }
        public ModulatableValue<float> Phase { get; }

        [ObservableProperty]
        private bool rampIsExpanded;
    }
}
