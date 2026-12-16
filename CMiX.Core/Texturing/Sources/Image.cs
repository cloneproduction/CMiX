// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing.Sources
{
    public class Image : TextureSourceBase, IAssetTextureSource
    {
        public Image(PartFactory parts) : base(parts)
        {
            AssetSelector = parts.Make<AssetSelector>().OfKind(AssetKind.Image);
        }

        public AssetSelector AssetSelector { get; set; }
    }
}
