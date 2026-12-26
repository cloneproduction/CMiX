// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Serialization;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters;

public record TransformTextureModel : TextureFilterModel
{
    public ModulatableValueModel<float> Rotation { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    [JsonPropertyName("Uniform")]
    public ModulatableValueModel<float> UniformScale { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    [JsonPropertyName("Location")]
    public ModulatableVector2Model Offset { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
    public ModulatableVector2Model Scale { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
}
