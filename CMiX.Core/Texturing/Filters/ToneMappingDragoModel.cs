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
    public record ToneMappingDragoModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Exposure { get; set; } = ModulatableValueModel<float>.Of("Exposure", 0.0f);
        public ModulatableValueModel<float> KeyValue { get; set; } = ModulatableValueModel<float>.Of("Key Value", 1.0f);
        public ModulatableValueModel<float> AverageLuminance { get; set; } = ModulatableValueModel<float>.Of("Average Luminance", 1.0f);
        public ModulatableValueModel<float> WhiteLevel { get; set; } = ModulatableValueModel<float>.Of("White Level", 1.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of("Bias", 0.85f);
        public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of("Saturation", 1.0f);
        public ModulatableValueModel<float> MaxValue { get; set; } = ModulatableValueModel<float>.Of("Max Value", 1.25f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
    }
}
