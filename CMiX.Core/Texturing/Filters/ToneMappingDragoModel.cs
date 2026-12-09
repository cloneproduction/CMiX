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
        public ModulatableValueModel<float> Exposure { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> KeyValue { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> AverageLuminance { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> WhiteLevel { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.85f);
        public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> MaxValue { get; set; } = ModulatableValueModel<float>.Of(1.25f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    }
}
