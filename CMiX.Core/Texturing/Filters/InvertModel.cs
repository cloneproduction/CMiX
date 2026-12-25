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

public record InvertModel : TextureFilterModel
{
    [JsonPropertyName("InvertChannelSelector")]
    public GenericValueModel<InvertChannel> Channel { get; set; } = new(InvertChannel.Value);
    public GenericValueModel<bool> InvertAlpha { get; set; } = new(false);
    public ModulatableValueModel<float> Factor { get; set; } = ModulatableValueModel<float>.Of(1.0f);
}
