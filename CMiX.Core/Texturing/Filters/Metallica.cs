// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Metallica : TextureFilterBase
    {
        public Metallica(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));
            Angle = parts.Make<ModulatableVector2>().Labeled(nameof(Angle));
            BumpAmount = parts.Make<ModulatableVector2>().Labeled(nameof(BumpAmount));
            BumpGamma = parts.Make<ModulatableVector2>().Labeled(nameof(BumpGamma));
            Brightness = parts.Make<ModulatableVector2>().Labeled(nameof(Brightness));
            Emboss = parts.Modulatable<float>().Labeled(nameof(Emboss));
            Shape = parts.Modulatable<float>().Labeled(nameof(Shape));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));

            // The order of the shader pins.
            Bindables = new()
            {
                Amount, Emboss, Shape, Mip,
                Angle.X, Angle.Y, BumpAmount.X, BumpAmount.Y, BumpGamma.X, BumpGamma.Y, Brightness.X, Brightness.Y
            };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Amount { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public ModulatableVector2 Angle { get; }
        public ModulatableVector2 BumpAmount { get; }
        public ModulatableVector2 BumpGamma { get; }
        public ModulatableVector2 Brightness { get; }
        public ModulatableValue<float> Emboss { get; }
        public ModulatableValue<float> Shape { get; }
        public ModulatableValue<float> Mip { get; }

        [ObservableProperty]
        private bool bumpIsExpanded;
    }
}
