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

public record GrainModel : TextureFilterModel
{
    public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of(0.1f);
    public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    [JsonPropertyName("GreyScale")]
    public ModulatableValueModel<float> Grayscale { get; set; } = ModulatableValueModel<float>.Of(1.0f);
}
