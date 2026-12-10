// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;

namespace CMiX.Core.Texturing.Sources
{
    public class CheckerBoard : TextureSourceBase, ITextureSource
    {
        public CheckerBoard(PrefabService prefabService,
                            PrefabManager textureModifierManager,
                            ModulatorHost modulators,
                            Integer2 resolution,
                            GenericValue<bool> useCompositionResolution,
                            ModulatableVector2 cellCount,
                            GenericValue<string> colorA,
                            GenericValue<string> colorB,
                            Transform2D transform2D)
            : base(prefabService, textureModifierManager, modulators, useCompositionResolution)
        {
            Resolution = resolution;
            ColorA = colorA;
            ColorB = colorB;
            CellCount = cellCount;
            Transform2D = transform2D;

            Modulators.Add(CellCount.X, CellCount.Y);
        }

        public Integer2 Resolution { get; set; }
        public Transform2D Transform2D { get; set; }
        public ModulatableVector2 CellCount { get; set; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
