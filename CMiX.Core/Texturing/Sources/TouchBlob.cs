// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing.Sources
{
    public class TouchBlob : TextureSourceBase, ITextureSource
    {
        public TouchBlob(PartFactory parts) : base(parts)
        {
            TextureResolution = parts.Make<TextureResolution>();
            Size = parts.Value<float>();
            Color = parts.Value<string>();
            Background = parts.Value<string>();
        }

        public TextureResolution TextureResolution { get; set; }
        public GenericValue<float> Size { get; set; }
        public GenericValue<string> Color { get; set; }
        public GenericValue<string> Background { get; set; }
    }
}
