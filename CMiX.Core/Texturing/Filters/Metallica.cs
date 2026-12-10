// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Metallica : TextureFilterBase
    {
        public Metallica(PrefabService prefabService,
                         ModulatableValue<float> amount,
                         GenericValue<string> colorA,
                         GenericValue<string> colorB,
                         ModulatableVector2 angle,
                         ModulatableVector2 bumpAmount,
                         ModulatableVector2 bumpGamma,
                         ModulatableVector2 brightness,
                         ModulatableValue<float> emboss,
                         ModulatableValue<float> shape,
                         ModulatableValue<float> mip,
                         Blend blend,
                         Transform2D transform2D,
                         GenericValue<SampleMode> sampleMode,
                         SamplerState samplerState,
                         ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            ColorA = colorA;
            ColorB = colorB;
            Angle = angle;
            BumpAmount = bumpAmount;
            BumpGamma = bumpGamma;
            Brightness = brightness;
            Bindables = new List<ModulatableValue<float>> { amount, emboss, shape, mip };
            Colors = new() { ColorA.Labeled(nameof(ColorA)), ColorB.Labeled(nameof(ColorB)) };
            Amount.Labeled(nameof(Amount));
            Angle.Labeled(nameof(Angle));
            BumpAmount.Labeled(nameof(BumpAmount));
            BumpGamma.Labeled(nameof(BumpGamma));
            Brightness.Labeled(nameof(Brightness));
            Emboss.Labeled(nameof(Emboss));
            Shape.Labeled(nameof(Shape));
            Mip.Labeled(nameof(Mip));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public ModulatableVector2 Angle { get; }
        public ModulatableVector2 BumpAmount { get; }
        public ModulatableVector2 BumpGamma { get; }
        public ModulatableVector2 Brightness { get; }
        public ModulatableValue<float> Emboss => Bindables[1];
        public ModulatableValue<float> Shape => Bindables[2];
        public ModulatableValue<float> Mip => Bindables[3];

        [ObservableProperty]
        private bool bumpIsExpanded;
    }
}
