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

public record SetAlphaModel : TextureFilterModel
{
    [JsonPropertyName("TextureSelector")]
    public PrefabManagerModel AlphaSelector { get; set; } = new();
    public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Alpha);
    public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    public ModulatableValueModel<float> Opacity { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public GenericValueModel<AlphaBlend> AlphaBlend { get; set; } = new(Shaders.AlphaBlend.Normal);
    public ModulatableValueModel<float> Premultiply { get; set; } = ModulatableValueModel<float>.Of(0.0f);
}
