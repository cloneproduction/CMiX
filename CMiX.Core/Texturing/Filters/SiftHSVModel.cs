// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Serialization;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Filters;

public record SiftHSVModel : TextureFilterModel
{
    [JsonPropertyName("MatchTextureSelector")]
    public PrefabManagerModel MatchSelector { get; set; } = new();
    [JsonPropertyName("OtherTextureSelector")]
    public PrefabManagerModel OtherSelector { get; set; } = new();
    public GenericValueModel<string> KeyColor { get; set; } = new("#FFFFFFFF");
    public ModulatableValueModel<float> HueRange { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> SaturationRange { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> ValueRange { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public GenericValueModel<string> MatchColor { get; set; } = new("#FF000000");
    public GenericValueModel<string> OtherColor { get; set; } = new("#FF000000");
    public ModulatableValueModel<float> MatchAmount { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> OtherAmount { get; set; } = ModulatableValueModel<float>.Of(1.0f);
}
