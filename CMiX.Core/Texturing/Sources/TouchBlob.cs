// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Sources;

public class TouchBlob : TextureSourceBase
{
    public TouchBlob(PartFactory parts) : base(parts)
    {
        TextureResolution = parts.Make<TextureResolution>();
        Size = parts.Value<float>().Labeled(nameof(Size));
        Color = parts.Value<string>().Labeled(nameof(Color));
        Background = parts.Value<string>().Labeled(nameof(Background));
    }

    public TextureResolution TextureResolution { get; }
    public GenericValue<float> Size { get; }
    public GenericValue<string> Color { get; }
    public GenericValue<string> Background { get; }
}
