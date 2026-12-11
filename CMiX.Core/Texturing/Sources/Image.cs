// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing.Sources
{
    public class Image : TextureSourceBase, IAssetTextureSource
    {
        public Image(PartFactory parts) : base(parts)
        {
            Resolution = parts.Make<Integer2>();
            AssetSelector = parts.Make<AssetSelector>();
        }

        public Integer2 Resolution { get; set; }
        public AssetSelector AssetSelector { get; set; }
    }
}
