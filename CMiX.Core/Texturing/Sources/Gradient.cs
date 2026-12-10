// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    public class Gradient : TextureSourceBase, ITextureSource
    {
        public Gradient(PrefabService prefabService,
                        PrefabManager textureModifierManager,
                        ModulatorHost modulators,
                        Integer2 resolution,
                        GenericValue<bool> useCompositionResolution,
                        GenericValue<string> from,
                        GenericValue<string> to,
                        ModulatableValue<float> gamma,
                        GenericValue<bool> horizontal)
            : base(prefabService, textureModifierManager, modulators, useCompositionResolution)
        {
            Resolution = resolution;
            From = from;
            To = to;
            Gamma = gamma;
            Horizontal = horizontal;

            Modulators.Add(Gamma);
            Gamma.Labeled(nameof(Gamma));
        }

        public Integer2 Resolution { get; set; }
        public GenericValue<string> From { get; set; }
        public GenericValue<string> To { get; set; }
        public ModulatableValue<float> Gamma { get; set; }
        public GenericValue<bool> Horizontal { get; set; }
    }
}
