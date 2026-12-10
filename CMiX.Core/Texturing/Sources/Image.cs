// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class Image : TextureSourceBase, IAssetTextureSource
    {
        public Image(PrefabManager textureModifierManager,
                     ModulatorHost modulators,
                     Integer2 resolution,
                     GenericValue<bool> useCompositionResolution,
                     AssetSelector assetSelector)
            : base(textureModifierManager, modulators, useCompositionResolution)
        {
            Resolution = resolution;
            AssetSelector = assetSelector;
        }

        public Integer2 Resolution { get; set; }
        public AssetSelector AssetSelector { get; set; }
    }
}
