// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class ColorGrading : TextureFilterBase
    {
        public ColorGrading(PartFactory parts) : base(parts)
        {
            Exposure = parts.Modulatable<float>().Labeled(nameof(Exposure));
            InLow = parts.Modulatable<float>().Labeled(nameof(InLow));
            InHigh = parts.Modulatable<float>().Labeled(nameof(InHigh));
            OutLow = parts.Modulatable<float>().Labeled(nameof(OutLow));
            OutHigh = parts.Modulatable<float>().Labeled(nameof(OutHigh));
            Lift = parts.Value<string>().Labeled(nameof(Lift));
            LiftValue = parts.Modulatable<float>().Labeled(nameof(LiftValue));
            Gamma = parts.Value<string>().Labeled(nameof(Gamma));
            GammaValue = parts.Modulatable<float>().Labeled(nameof(GammaValue));
            Gain = parts.Value<string>().Labeled(nameof(Gain));
            GainValue = parts.Modulatable<float>().Labeled(nameof(GainValue));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            Pivot = parts.Modulatable<float>().Labeled(nameof(Pivot));
            Saturation = parts.Modulatable<float>().Labeled(nameof(Saturation));
            Vibrance = parts.Value<string>().Labeled(nameof(Vibrance));
            Hue = parts.Modulatable<float>().Labeled(nameof(Hue));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));

            // The order of the shader pins.
            Bindables = new()
            {
                Exposure, InLow, InHigh, OutLow, OutHigh,
                Contrast, Pivot, Saturation, Hue, Invert,
                LiftValue, GammaValue, GainValue
            };
            Colors = new() { Lift, Gamma, Gain, Vibrance };
        }

        public ModulatableValue<float> Exposure { get; }
        public ModulatableValue<float> InLow { get; }
        public ModulatableValue<float> InHigh { get; }
        public ModulatableValue<float> OutLow { get; }
        public ModulatableValue<float> OutHigh { get; }
        public GenericValue<string> Lift { get; set; }
        public ModulatableValue<float> LiftValue { get; }
        public GenericValue<string> Gamma { get; set; }
        public ModulatableValue<float> GammaValue { get; }
        public GenericValue<string> Gain { get; set; }
        public ModulatableValue<float> GainValue { get; }
        public ModulatableValue<float> Contrast { get; }
        public ModulatableValue<float> Pivot { get; }
        public ModulatableValue<float> Saturation { get; }
        public GenericValue<string> Vibrance { get; set; }
        public ModulatableValue<float> Hue { get; }
        public ModulatableValue<float> Invert { get; }

        [ObservableProperty]
        private bool levelsIsExpanded;

        [ObservableProperty]
        private bool wheelsIsExpanded;
    }
}
