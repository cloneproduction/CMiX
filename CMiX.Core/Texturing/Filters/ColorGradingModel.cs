// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record ColorGradingModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Exposure { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> InLow { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> InHigh { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> OutLow { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> OutHigh { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<string> Lift { get; set; } = new("#FF808080");
        public ModulatableValueModel<float> LiftValue { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> Gamma { get; set; } = new("#FF808080");
        public ModulatableValueModel<float> GammaValue { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<string> Gain { get; set; } = new("#FF808080");
        public ModulatableValueModel<float> GainValue { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Pivot { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<string> Vibrance { get; set; } = new("#FF808080");
        public ModulatableValueModel<float> Hue { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    }
}
