// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Serialization;
using CMiX.Core.Text;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record TypeWriterModel : TextureSourceModel
{
    [JsonPropertyName("StringControl")]
    public GenericValueModel<string> Text { get; set; } = new("CMiX");
    public GenericValueModel<string> FontColor { get; set; } = new("#FF000000");
    public GenericValueModel<string> BackgroundColor { get; set; } = new("#00000000");
    public TextureResolutionModel TextureResolution { get; set; } = new() { Resolution = new(1024, 1024) };
    public Vector2Model Position { get; set; } = new();
    public GenericValueModel<float> FontSize { get; set; } = new(0.45f);
    public GenericValueModel<string> FontFamily { get; set; } = new("Arial");
    public GenericValueModel<TextStyle> Style { get; set; } = new(TextStyle.Normal);
}
