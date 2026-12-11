// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Cartoon : TextureFilterBase
    {
        public Cartoon(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            EdgeBoost = parts.Modulatable<float>().Labeled(nameof(EdgeBoost));
            ColorBoost = parts.Modulatable<float>().Labeled(nameof(ColorBoost));
            ShadeGamma = parts.Modulatable<float>().Labeled(nameof(ShadeGamma));

            // The order of the shader pins.
            Bindables = new() { Amount, Radius, EdgeBoost, ColorBoost, ShadeGamma };
            BindableIntegers = new() { Samples };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> EdgeBoost { get; }
        public ModulatableValue<float> ColorBoost { get; }
        public ModulatableValue<float> ShadeGamma { get; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
