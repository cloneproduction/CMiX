// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public class Pixelate : TextureFilterBase
    {
        public Pixelate(PartFactory parts) : base(parts)
        {
            X = parts.Modulatable<float>().Labeled(nameof(X));
            Y = parts.Modulatable<float>().Labeled(nameof(Y));

            // The order of the shader pins.
            Bindables = new() { X, Y };
        }

        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
    }
}
