// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public class BarrelBlurChroma : TextureFilterBase
    {
        public BarrelBlurChroma(PartFactory parts) : base(parts)
        {
            Distort = parts.Modulatable<float>().Labeled(nameof(Distort));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));

            // The order of the shader pins.
            Bindables = new() { Distort };
            BindableIntegers = new() { Samples };
        }

        public ModulatableValue<float> Distort { get; }
        public ModulatableValue<int> Samples { get; set; }
    }
}
