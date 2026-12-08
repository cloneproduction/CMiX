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
    public record ShiftRGBModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Shift { get; set; } = ModulatableValueModel<float>.Of("Shift", 0.018f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public ModulatableVector3Model ChannelFactors { get; set; } = ModulatableVector3Model.Of(1.0f, 0.0f, -1.0f);
        public ModulatableValueModel<float> Hue { get; set; } = ModulatableValueModel<float>.Of("Hue", 0.1f);
    }
}
