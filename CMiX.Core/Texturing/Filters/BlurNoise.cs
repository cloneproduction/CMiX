// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public partial class BlurNoise : TextureFilterBase
    {
        public BlurNoise(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Length = parts.Modulatable<float>().Labeled(nameof(Length));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            TintA = parts.Value<string>().Labeled(nameof(TintA));
            TintB = parts.Value<string>().Labeled(nameof(TintB));
            Emboss = parts.Modulatable<float>().Labeled(nameof(Emboss));
            Vignette = parts.Modulatable<float>().Labeled(nameof(Vignette));
            Gain = parts.Modulatable<float>().Labeled(nameof(Gain));

            // The order of the shader pins.
            Bindables = new() { Amount, Length, Size, Time, Emboss, Vignette, Gain };
            BindableIntegers = new() { Samples };
            Colors = new() { TintA, TintB };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Length { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> Time { get; }
        public GenericValue<string> TintA { get; set; }
        public GenericValue<string> TintB { get; set; }
        public ModulatableValue<float> Emboss { get; }
        public ModulatableValue<float> Vignette { get; }
        public ModulatableValue<float> Gain { get; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
