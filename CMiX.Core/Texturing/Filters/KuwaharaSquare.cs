// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public class KuwaharaSquare : TextureFilterBase
    {
        public KuwaharaSquare(PartFactory parts) : base(parts)
        {
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));

            // The order of the shader pins.
            Bindables = new() { Radius, Mip };
            BindableIntegers = new() { Samples };
        }

        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip { get; }
    }
}
