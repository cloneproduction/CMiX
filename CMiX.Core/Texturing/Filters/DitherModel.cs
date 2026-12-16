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
    public record DitherModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Levels { get; set; } = ModulatableValueModel<float>.Of(2.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> Dither { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> DitherNoise { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableVector2Model Offset { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    }
}
