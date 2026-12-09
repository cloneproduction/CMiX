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
    [FilterCategory(FilterCategory.Blur)]
    public partial class BlurNoise : TextureFilterBase
    {
        public BlurNoise(PrefabService prefabService,
                         ModulatableValue<float> amount,
                         ModulatableValue<float> length,
                         ModulatableValue<int> samples,
                         ModulatableValue<float> size,
                         ModulatableValue<float> time,
                         GenericValue<string> tintA,
                         GenericValue<string> tintB,
                         ModulatableValue<float> emboss,
                         ModulatableValue<float> vignette,
                         ModulatableValue<float> gain,
                         Blend blend,
                         Transform2D transform2D,
                         GenericValue<SampleMode> sampleMode,
                         SamplerState samplerState,
                         ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Samples = samples;
            TintA = tintA;
            TintB = tintB;
            Bindables = new List<ModulatableValue<float>> { amount, length, size, time, emboss, vignette, gain };
            BindableIntegers = new() { Samples };
            Colors = new() { TintA.Labeled(nameof(TintA)), TintB.Labeled(nameof(TintB)) };
            Amount.Labeled(nameof(Amount));
            Length.Labeled(nameof(Length));
            Samples.Labeled(nameof(Samples));
            Size.Labeled(nameof(Size));
            Time.Labeled(nameof(Time));
            Emboss.Labeled(nameof(Emboss));
            Vignette.Labeled(nameof(Vignette));
            Gain.Labeled(nameof(Gain));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Length => Bindables[1];
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Size => Bindables[2];
        public ModulatableValue<float> Time => Bindables[3];
        public GenericValue<string> TintA { get; set; }
        public GenericValue<string> TintB { get; set; }
        public ModulatableValue<float> Emboss => Bindables[4];
        public ModulatableValue<float> Vignette => Bindables[5];
        public ModulatableValue<float> Gain => Bindables[6];

        [ObservableProperty]
        private bool fineIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new BlurNoiseModel
            {
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Length = (ModulatableValueModel<float>)Length.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                Size = (ModulatableValueModel<float>)Size.ToModel(),
                Time = (ModulatableValueModel<float>)Time.ToModel(),
                TintA = (GenericValueModel<string>)TintA.ToModel(),
                TintB = (GenericValueModel<string>)TintB.ToModel(),
                Emboss = (ModulatableValueModel<float>)Emboss.ToModel(),
                Vignette = (ModulatableValueModel<float>)Vignette.ToModel(),
                Gain = (ModulatableValueModel<float>)Gain.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BlurNoiseModel)model;
            LoadBaseModel(m);
            Amount.FromModel(m.Amount);
            Length.FromModel(m.Length);
            Samples.FromModel(m.Samples);
            Size.FromModel(m.Size);
            Time.FromModel(m.Time);
            TintA.FromModel(m.TintA);
            TintB.FromModel(m.TintB);
            Emboss.FromModel(m.Emboss);
            Vignette.FromModel(m.Vignette);
            Gain.FromModel(m.Gain);
        }
    }
}
