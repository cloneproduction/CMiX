// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public class Grain : TextureFilterBase
    {
        public Grain(PrefabService prefabService,
                     ModulatableValue<float> amount,
                     ModulatableValue<float> size,
                     ModulatableValue<float> time,
                     ModulatableValue<float> seed,
                     ModulatableValue<float> greyScale,
                     Blend blend,
                     Transform2D transform2D,
                     GenericValue<SampleMode> sampleMode,
                     SamplerState samplerState,
                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { amount, size, time, seed, greyScale };
            Amount.Labeled(nameof(Amount));
            Size.Labeled(nameof(Size));
            Time.Labeled(nameof(Time));
            Seed.Labeled(nameof(Seed));
            GreyScale.Labeled(nameof(GreyScale));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Size => Bindables[1];
        public ModulatableValue<float> Time => Bindables[2];
        public ModulatableValue<float> Seed => Bindables[3];
        public ModulatableValue<float> GreyScale => Bindables[4];
    }
}
