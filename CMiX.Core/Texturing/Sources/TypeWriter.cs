// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Text;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Sources;

public class TypeWriter : TextureSourceBase
{
    public TypeWriter(PartFactory parts) : base(parts)
    {
        StringControl = parts.Value<string>().Labeled(nameof(StringControl));
        FontFamily = parts.Value<string>().Labeled(nameof(FontFamily));
        FontSize = parts.Value<float>().Labeled(nameof(FontSize));
        Style = parts.Value<TextStyle>().Labeled(nameof(Style));
        FontColor = parts.Value<string>().Labeled(nameof(FontColor));
        BackgroundColor = parts.Value<string>().Labeled(nameof(BackgroundColor));
        TextureResolution = parts.Make<TextureResolution>();
        Position = parts.Make<Vector2>();
    }

    public GenericValue<string> StringControl { get; }
    public GenericValue<TextStyle> Style { get; }
    public GenericValue<string> FontFamily { get; }
    public GenericValue<float> FontSize { get; }
    public GenericValue<string> FontColor { get; }
    public GenericValue<string> BackgroundColor { get; }
    public TextureResolution TextureResolution { get; }
    public Vector2 Position { get; }
}
