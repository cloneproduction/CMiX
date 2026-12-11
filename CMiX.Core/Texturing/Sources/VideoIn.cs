// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class VideoIn : TextureSourceBase, ITextureSource
    {
        public VideoIn(PrefabManager textureModifierManager,
                       ModulatorHost modulators,
                       Integer2 resolution,
                       GenericValue<bool> useCompositionResolution)
            : base(textureModifierManager, modulators, useCompositionResolution)
        {
            SizeX = resolution.X;
            SizeY = resolution.Y;
            Resolution = resolution;
        }

        public GenericValue<int> SizeX { get; set; }
        public GenericValue<int> SizeY { get; set; }
        public Integer2 Resolution { get; set; }
    }
}
