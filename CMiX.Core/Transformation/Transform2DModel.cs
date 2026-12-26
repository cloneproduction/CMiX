// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Serialization;
using CMiX.Core.Modulation;
using CMiX.Foundation;

namespace CMiX.Core.Transformation;

public record Transform2DModel : IControlModel
{
    [JsonPropertyName("Translate")]
    public ModulatableVector2Model Offset { get; init; } = ModulatableVector2Model.Of(0.0f, 0.0f);
    public ModulatableVector2Model Scale { get; init; } = ModulatableVector2Model.Of(1.0f, 1.0f);
    [JsonPropertyName("Rotate")]
    public ModulatableValueModel<float> Rotation { get; init; } = ModulatableValueModel<float>.Of(0.0f);
    public ModulatableValueModel<float> UniformScale { get; init; } = ModulatableValueModel<float>.Of(1.0f);
}
