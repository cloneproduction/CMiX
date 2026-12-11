// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class Mirror : TextureFilterBase
    {
        public Mirror(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));

            // The order of the shader pins.
            Bindables = new() { Angle, Amount, Center.X, Center.Y };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Amount { get; }
    }
}
