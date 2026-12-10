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
    }
}
