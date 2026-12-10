// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class Mirror : TextureFilterBase
    {
        public Mirror(PrefabService prefabService,
                      ModulatableVector2 center,
                      ModulatableValue<float> angle,
                      ModulatableValue<float> amount,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Center = center;
            Bindables = new List<ModulatableValue<float>> { angle, amount, center.X, center.Y };
            Center.Labeled(nameof(Center));
            Angle.Labeled(nameof(Angle));
            Amount.Labeled(nameof(Amount));
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Angle => Bindables[0];
        public ModulatableValue<float> Amount => Bindables[1];
    }
}
