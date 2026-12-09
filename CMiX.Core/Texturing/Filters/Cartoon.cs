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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Cartoon : TextureFilterBase
    {
        public Cartoon(PrefabService prefabService,
                       ModulatableValue<float> amount,
                       ModulatableValue<float> radius,
                       ModulatableValue<int> samples,
                       ModulatableValue<float> edgeBoost,
                       ModulatableValue<float> colorBoost,
                       ModulatableValue<float> shadeGamma,
                       Blend blend,
                       Transform2D transform2D,
                       GenericValue<SampleMode> sampleMode,
                       SamplerState samplerState,
                       ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Samples = samples;
            Bindables = new List<ModulatableValue<float>> { amount, radius, edgeBoost, colorBoost, shadeGamma };
            BindableIntegers = new() { Samples };
            Amount.Labeled(nameof(Amount));
            Radius.Labeled(nameof(Radius));
            Samples.Labeled(nameof(Samples));
            EdgeBoost.Labeled(nameof(EdgeBoost));
            ColorBoost.Labeled(nameof(ColorBoost));
            ShadeGamma.Labeled(nameof(ShadeGamma));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Radius => Bindables[1];
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> EdgeBoost => Bindables[2];
        public ModulatableValue<float> ColorBoost => Bindables[3];
        public ModulatableValue<float> ShadeGamma => Bindables[4];

        [ObservableProperty]
        private bool fineIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new CartoonModel
            {
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                EdgeBoost = (ModulatableValueModel<float>)EdgeBoost.ToModel(),
                ColorBoost = (ModulatableValueModel<float>)ColorBoost.ToModel(),
                ShadeGamma = (ModulatableValueModel<float>)ShadeGamma.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (CartoonModel)model;
            LoadBaseModel(m);
            Amount.FromModel(m.Amount);
            Radius.FromModel(m.Radius);
            Samples.FromModel(m.Samples);
            EdgeBoost.FromModel(m.EdgeBoost);
            ColorBoost.FromModel(m.ColorBoost);
            ShadeGamma.FromModel(m.ShadeGamma);
        }
    }
}
