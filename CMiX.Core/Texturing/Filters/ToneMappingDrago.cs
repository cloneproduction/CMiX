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
    public partial class ToneMappingDrago : TextureFilterBase
    {
        public ToneMappingDrago(PrefabService prefabService,
                                ModulatableValue<float> exposure,
                                ModulatableValue<float> keyValue,
                                ModulatableValue<float> averageLuminance,
                                ModulatableValue<float> whiteLevel,
                                ModulatableValue<float> bias,
                                ModulatableValue<float> saturation,
                                ModulatableValue<float> maxValue,
                                ModulatableValue<float> amount,
                                Blend blend,
                                Transform2D transform2D,
                                GenericValue<SampleMode> sampleMode,
                                SamplerState samplerState,
                                ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { exposure, keyValue, averageLuminance, whiteLevel, bias, saturation, maxValue, amount };
            Exposure.Labeled(nameof(Exposure));
            KeyValue.Labeled(nameof(KeyValue));
            AverageLuminance.Labeled(nameof(AverageLuminance));
            WhiteLevel.Labeled(nameof(WhiteLevel));
            Bias.Labeled(nameof(Bias));
            Saturation.Labeled(nameof(Saturation));
            MaxValue.Labeled(nameof(MaxValue));
            Amount.Labeled(nameof(Amount));
        }

        public ModulatableValue<float> Exposure => Bindables[0];
        public ModulatableValue<float> KeyValue => Bindables[1];
        public ModulatableValue<float> AverageLuminance => Bindables[2];
        public ModulatableValue<float> WhiteLevel => Bindables[3];
        public ModulatableValue<float> Bias => Bindables[4];
        public ModulatableValue<float> Saturation => Bindables[5];
        public ModulatableValue<float> MaxValue => Bindables[6];
        public ModulatableValue<float> Amount => Bindables[7];

        [ObservableProperty]
        private bool luminanceIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ToneMappingDragoModel
            {
                Exposure = (ModulatableValueModel<float>)Exposure.ToModel(),
                KeyValue = (ModulatableValueModel<float>)KeyValue.ToModel(),
                AverageLuminance = (ModulatableValueModel<float>)AverageLuminance.ToModel(),
                WhiteLevel = (ModulatableValueModel<float>)WhiteLevel.ToModel(),
                Bias = (ModulatableValueModel<float>)Bias.ToModel(),
                Saturation = (ModulatableValueModel<float>)Saturation.ToModel(),
                MaxValue = (ModulatableValueModel<float>)MaxValue.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ToneMappingDragoModel)model;
            LoadBaseModel(m);
            Exposure.FromModel(m.Exposure);
            KeyValue.FromModel(m.KeyValue);
            AverageLuminance.FromModel(m.AverageLuminance);
            WhiteLevel.FromModel(m.WhiteLevel);
            Bias.FromModel(m.Bias);
            Saturation.FromModel(m.Saturation);
            MaxValue.FromModel(m.MaxValue);
            Amount.FromModel(m.Amount);
        }
    }
}
