// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public class Frost : TextureFilterBase
    {
        public Frost(PartFactory parts) : base(parts)
        {
            NoiseMapSelector = parts.Make<PrefabManager>();
            Radius = parts.Make<ModulatableVector2>().Labeled(nameof(Radius));
            Seed = parts.Modulatable<int>().Labeled(nameof(Seed));
            Frequency = parts.Modulatable<float>().Labeled(nameof(Frequency));

            // The order of the shader pins.
            Bindables = new() { Frequency, Radius.X, Radius.Y };
            BindableIntegers = new() { Seed };

            RefuseLoops();
        }

        // The noise map, Input 2 of the node. A hash of the composition texel gives the random number when it is empty.
        public PrefabManager NoiseMapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { NoiseMapSelector };

        public ModulatableVector2 Radius { get; }
        public ModulatableValue<int> Seed { get; set; }
        public ModulatableValue<float> Frequency { get; }
    }
}
