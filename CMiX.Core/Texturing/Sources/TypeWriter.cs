// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Text;

namespace CMiX.Core.Texturing.Sources
{
    public class TypeWriter : TextureSourceBase, ITextureSource
    {
        public TypeWriter(PartFactory parts) : base(parts)
        {
            StringControl = parts.Value<string>();
            FontFamily = parts.Value<string>();
            FontSize = parts.Value<float>();
            Style = parts.Value<TextStyle>();
            FontColor = parts.Value<string>();
            BackgroundColor = parts.Value<string>();
            TextureResolution = parts.Make<TextureResolution>();
            Position = parts.Make<Vector2>();
        }

        public GenericValue<string> StringControl { get; set; }
        public GenericValue<TextStyle> Style { get; set; }
        public GenericValue<string> FontFamily { get; set; }
        public GenericValue<float> FontSize { get; set; }
        public GenericValue<string> FontColor { get; set; }
        public GenericValue<string> BackgroundColor { get; set; }
        public TextureResolution TextureResolution { get; set; }
        public Vector2 Position { get; set; }
    }
}
