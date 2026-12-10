// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class VideoIn : TextureSourceBase, ITextureSource
    {
        public VideoIn(PrefabService prefabService,
                       PrefabManager textureModifierManager,
                       ModulatorHost modulators,
                       GenericValue<int> sizeX,
                       GenericValue<int> sizeZ,
                       GenericValue<bool> useCompositionResolution)
            : base(prefabService, textureModifierManager, modulators, useCompositionResolution)
        {
            SizeX = sizeX;
            SizeY = sizeZ;
            Resolution = new Integer2(sizeX, sizeZ);
        }

        public GenericValue<int> SizeX { get; set; }
        public GenericValue<int> SizeY { get; set; }
        public Integer2 Resolution { get; set; }
    }
}
