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
    public partial class ToneMappingFilmicU2 : TextureFilterBase
    {
        public ToneMappingFilmicU2(PrefabService prefabService,
                                   ModulatableValue<float> exposure,
                                   ModulatableValue<float> keyValue,
                                   ModulatableValue<float> averageLuminance,
                                   ModulatableValue<float> shoulderStrength,
                                   ModulatableValue<float> linearStrength,
                                   ModulatableValue<float> linearAngle,
                                   ModulatableValue<float> toeStrength,
                                   ModulatableValue<float> toeNumerator,
                                   ModulatableValue<float> toeDenominator,
                                   ModulatableValue<float> linearWhite,
                                   ModulatableValue<float> maxValue,
                                   ModulatableValue<float> amount,
                                   Blend blend,
                                   Transform2D transform2D,
                                   GenericValue<SampleMode> sampleMode,
                                   SamplerState samplerState,
                                   ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>>
            {
                exposure, keyValue, averageLuminance, shoulderStrength, linearStrength, linearAngle,
                toeStrength, toeNumerator, toeDenominator, linearWhite, maxValue, amount
            };
            Exposure.Labeled(nameof(Exposure));
            KeyValue.Labeled(nameof(KeyValue));
            AverageLuminance.Labeled(nameof(AverageLuminance));
            ShoulderStrength.Labeled(nameof(ShoulderStrength));
            LinearStrength.Labeled(nameof(LinearStrength));
            LinearAngle.Labeled(nameof(LinearAngle));
            ToeStrength.Labeled(nameof(ToeStrength));
            ToeNumerator.Labeled(nameof(ToeNumerator));
            ToeDenominator.Labeled(nameof(ToeDenominator));
            LinearWhite.Labeled(nameof(LinearWhite));
            MaxValue.Labeled(nameof(MaxValue));
            Amount.Labeled(nameof(Amount));
        }

        public ModulatableValue<float> Exposure => Bindables[0];
        public ModulatableValue<float> KeyValue => Bindables[1];
        public ModulatableValue<float> AverageLuminance => Bindables[2];
        public ModulatableValue<float> ShoulderStrength => Bindables[3];
        public ModulatableValue<float> LinearStrength => Bindables[4];
        public ModulatableValue<float> LinearAngle => Bindables[5];
        public ModulatableValue<float> ToeStrength => Bindables[6];
        public ModulatableValue<float> ToeNumerator => Bindables[7];
        public ModulatableValue<float> ToeDenominator => Bindables[8];
        public ModulatableValue<float> LinearWhite => Bindables[9];
        public ModulatableValue<float> MaxValue => Bindables[10];
        public ModulatableValue<float> Amount => Bindables[11];

        [ObservableProperty]
        private bool curveIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ToneMappingFilmicU2Model
            {
                Exposure = (ModulatableValueModel<float>)Exposure.ToModel(),
                KeyValue = (ModulatableValueModel<float>)KeyValue.ToModel(),
                AverageLuminance = (ModulatableValueModel<float>)AverageLuminance.ToModel(),
                ShoulderStrength = (ModulatableValueModel<float>)ShoulderStrength.ToModel(),
                LinearStrength = (ModulatableValueModel<float>)LinearStrength.ToModel(),
                LinearAngle = (ModulatableValueModel<float>)LinearAngle.ToModel(),
                ToeStrength = (ModulatableValueModel<float>)ToeStrength.ToModel(),
                ToeNumerator = (ModulatableValueModel<float>)ToeNumerator.ToModel(),
                ToeDenominator = (ModulatableValueModel<float>)ToeDenominator.ToModel(),
                LinearWhite = (ModulatableValueModel<float>)LinearWhite.ToModel(),
                MaxValue = (ModulatableValueModel<float>)MaxValue.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ToneMappingFilmicU2Model)model;
            LoadBaseModel(m);
            Exposure.FromModel(m.Exposure);
            KeyValue.FromModel(m.KeyValue);
            AverageLuminance.FromModel(m.AverageLuminance);
            ShoulderStrength.FromModel(m.ShoulderStrength);
            LinearStrength.FromModel(m.LinearStrength);
            LinearAngle.FromModel(m.LinearAngle);
            ToeStrength.FromModel(m.ToeStrength);
            ToeNumerator.FromModel(m.ToeNumerator);
            ToeDenominator.FromModel(m.ToeDenominator);
            LinearWhite.FromModel(m.LinearWhite);
            MaxValue.FromModel(m.MaxValue);
            Amount.FromModel(m.Amount);
        }
    }
}
