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
    public record LensModel : TextureFilterModel
    {
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Twirl { get; set; } = ModulatableValueModel<float>.Of(0.159f);
        public ModulatableVector2Model Magnify { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Rings { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> RingCount { get; set; } = ModulatableValueModel<float>.Of(8.0f);
        public ModulatableValueModel<float> RingPhase { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    }
}
