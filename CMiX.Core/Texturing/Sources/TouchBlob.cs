// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class TouchBlob : TextureSourceBase, ITextureSource
    {
        public TouchBlob(PrefabService prefabService,
                         PrefabManager textureModifierManager,
                         ModulatorHost modulators,
                         Integer2 resolution,
                         GenericValue<bool> useCompositionResolution,
                         GenericValue<float> size,
                         GenericValue<string> color,
                         GenericValue<string> background)
            : base(prefabService, textureModifierManager, modulators, useCompositionResolution)
        {
            Resolution = resolution;
            Size = size;
            Color = color;
            Background = background;
        }

        public Integer2 Resolution { get; set; }
        public GenericValue<float> Size { get; set; }
        public GenericValue<string> Color { get; set; }
        public GenericValue<string> Background { get; set; }
    }
}
