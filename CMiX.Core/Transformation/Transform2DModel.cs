// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;

namespace CMiX.Core.Transformation
{
    public record Transform2DModel : IControlModel
    {
        public ModulatableVector2Model Translate { get; init; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model Scale { get; init; } = ModulatableVector2Model.Of(1.0f, 1.0f);
        public ModulatableValueModel<float> Rotate { get; init; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> UniformScale { get; init; } = ModulatableValueModel<float>.Of(1.0f);
    }
}
