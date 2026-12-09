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
    public partial class ColorGrading : TextureFilterBase
    {
        public ColorGrading(PrefabService prefabService,
                            ModulatableValue<float> exposure,
                            ModulatableValue<float> inLow,
                            ModulatableValue<float> inHigh,
                            ModulatableValue<float> outLow,
                            ModulatableValue<float> outHigh,
                            GenericValue<string> lift,
                            GenericValue<string> gamma,
                            GenericValue<string> gain,
                            ModulatableValue<float> contrast,
                            ModulatableValue<float> pivot,
                            ModulatableValue<float> saturation,
                            GenericValue<string> vibrance,
                            ModulatableValue<float> hue,
                            ModulatableValue<float> invert,
                            ModulatableValue<float> clip,
                            Blend blend,
                            Transform2D transform2D,
                            GenericValue<SampleMode> sampleMode,
                            SamplerState samplerState,
                            ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Lift = lift;
            Gamma = gamma;
            Gain = gain;
            Vibrance = vibrance;
            Bindables = new List<ModulatableValue<float>>
            {
                exposure, inLow, inHigh, outLow, outHigh,
                contrast, pivot, saturation, hue, invert, clip
            };
            Colors = new() { Lift.Labeled(nameof(Lift)), Gamma.Labeled(nameof(Gamma)), Gain.Labeled(nameof(Gain)), Vibrance.Labeled(nameof(Vibrance)) };
            Exposure.Labeled(nameof(Exposure));
            InLow.Labeled(nameof(InLow));
            InHigh.Labeled(nameof(InHigh));
            OutLow.Labeled(nameof(OutLow));
            OutHigh.Labeled(nameof(OutHigh));
            Contrast.Labeled(nameof(Contrast));
            Pivot.Labeled(nameof(Pivot));
            Saturation.Labeled(nameof(Saturation));
            Hue.Labeled(nameof(Hue));
            Invert.Labeled(nameof(Invert));
            Clip.Labeled(nameof(Clip));
        }

        public ModulatableValue<float> Exposure => Bindables[0];
        public ModulatableValue<float> InLow => Bindables[1];
        public ModulatableValue<float> InHigh => Bindables[2];
        public ModulatableValue<float> OutLow => Bindables[3];
        public ModulatableValue<float> OutHigh => Bindables[4];
        public GenericValue<string> Lift { get; set; }
        public GenericValue<string> Gamma { get; set; }
        public GenericValue<string> Gain { get; set; }
        public ModulatableValue<float> Contrast => Bindables[5];
        public ModulatableValue<float> Pivot => Bindables[6];
        public ModulatableValue<float> Saturation => Bindables[7];
        public GenericValue<string> Vibrance { get; set; }
        public ModulatableValue<float> Hue => Bindables[8];
        public ModulatableValue<float> Invert => Bindables[9];
        public ModulatableValue<float> Clip => Bindables[10];

        [ObservableProperty]
        private bool levelsIsExpanded;

        [ObservableProperty]
        private bool wheelsIsExpanded;

        [ObservableProperty]
        private bool toneIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ColorGradingModel
            {
                Exposure = (ModulatableValueModel<float>)Exposure.ToModel(),
                InLow = (ModulatableValueModel<float>)InLow.ToModel(),
                InHigh = (ModulatableValueModel<float>)InHigh.ToModel(),
                OutLow = (ModulatableValueModel<float>)OutLow.ToModel(),
                OutHigh = (ModulatableValueModel<float>)OutHigh.ToModel(),
                Lift = (GenericValueModel<string>)Lift.ToModel(),
                Gamma = (GenericValueModel<string>)Gamma.ToModel(),
                Gain = (GenericValueModel<string>)Gain.ToModel(),
                Contrast = (ModulatableValueModel<float>)Contrast.ToModel(),
                Pivot = (ModulatableValueModel<float>)Pivot.ToModel(),
                Saturation = (ModulatableValueModel<float>)Saturation.ToModel(),
                Vibrance = (GenericValueModel<string>)Vibrance.ToModel(),
                Hue = (ModulatableValueModel<float>)Hue.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel(),
                Clip = (ModulatableValueModel<float>)Clip.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ColorGradingModel)model;
            LoadBaseModel(m);
            Exposure.FromModel(m.Exposure);
            InLow.FromModel(m.InLow);
            InHigh.FromModel(m.InHigh);
            OutLow.FromModel(m.OutLow);
            OutHigh.FromModel(m.OutHigh);
            Lift.FromModel(m.Lift);
            Gamma.FromModel(m.Gamma);
            Gain.FromModel(m.Gain);
            Contrast.FromModel(m.Contrast);
            Pivot.FromModel(m.Pivot);
            Saturation.FromModel(m.Saturation);
            Vibrance.FromModel(m.Vibrance);
            Hue.FromModel(m.Hue);
            Invert.FromModel(m.Invert);
            Clip.FromModel(m.Clip);
        }
    }
}
