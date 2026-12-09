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
    [FilterCategory(FilterCategory.Color)]
    public partial class ToneMappingChannel : TextureFilterBase
    {
        public ToneMappingChannel(PrefabService prefabService,
                                  GenericValue<ToneMappingChannelCurve> curve,
                                  ModulatableValue<float> exposure,
                                  ModulatableValue<float> keyValue,
                                  ModulatableValue<float> averageLuminance,
                                  ModulatableValue<float> maxValue,
                                  ModulatableValue<float> amount,
                                  Blend blend,
                                  Transform2D transform2D,
                                  GenericValue<SampleMode> sampleMode,
                                  SamplerState samplerState,
                                  ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Curve = curve;
            Bindables = new List<ModulatableValue<float>> { exposure, keyValue, averageLuminance, maxValue, amount };
            Integers = new() { new EnumPin<ToneMappingChannelCurve>(Curve.Labeled(nameof(Curve))) };
            Exposure.Labeled(nameof(Exposure));
            KeyValue.Labeled(nameof(KeyValue));
            AverageLuminance.Labeled(nameof(AverageLuminance));
            MaxValue.Labeled(nameof(MaxValue));
            Amount.Labeled(nameof(Amount));
        }

        public GenericValue<ToneMappingChannelCurve> Curve { get; set; }
        public ModulatableValue<float> Exposure => Bindables[0];
        public ModulatableValue<float> KeyValue => Bindables[1];
        public ModulatableValue<float> AverageLuminance => Bindables[2];
        public ModulatableValue<float> MaxValue => Bindables[3];
        public ModulatableValue<float> Amount => Bindables[4];

        [ObservableProperty]
        private bool luminanceIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ToneMappingChannelModel
            {
                Curve = (GenericValueModel<ToneMappingChannelCurve>)Curve.ToModel(),
                Exposure = (ModulatableValueModel<float>)Exposure.ToModel(),
                KeyValue = (ModulatableValueModel<float>)KeyValue.ToModel(),
                AverageLuminance = (ModulatableValueModel<float>)AverageLuminance.ToModel(),
                MaxValue = (ModulatableValueModel<float>)MaxValue.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ToneMappingChannelModel)model;
            LoadBaseModel(m);
            Curve.FromModel(m.Curve);
            Exposure.FromModel(m.Exposure);
            KeyValue.FromModel(m.KeyValue);
            AverageLuminance.FromModel(m.AverageLuminance);
            MaxValue.FromModel(m.MaxValue);
            Amount.FromModel(m.Amount);
        }
    }
}
