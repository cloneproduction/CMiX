// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public partial class Spread : TextureFilterBase
    {
        public Spread(PartFactory parts) : base(parts)
        {
            Width = parts.Modulatable<float>().Labeled(nameof(Width));
            Count = parts.Modulatable<int>().Labeled(nameof(Count));
            Curve = parts.Modulatable<float>().Labeled(nameof(Curve));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Jitter = parts.Modulatable<float>().Labeled(nameof(Jitter));
            Seed = parts.Modulatable<int>().Labeled(nameof(Seed));
            TapBlend = parts.Value<BlendMode>().Labeled(nameof(TapBlend));
            Fade = parts.Modulatable<float>().Labeled(nameof(Fade));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));

            // The order of the shader pins.
            Bindables = new() { Width, Curve, Angle, Jitter, Fade, Mip };
            BindableIntegers = new() { Count, Seed };
        }

        public ModulatableValue<float> Width { get; }
        public ModulatableValue<int> Count { get; set; }
        public ModulatableValue<float> Curve { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Jitter { get; }
        public ModulatableValue<int> Seed { get; set; }
        public GenericValue<BlendMode> TapBlend { get; set; }
        public ModulatableValue<float> Fade { get; }
        public ModulatableValue<float> Mip { get; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
