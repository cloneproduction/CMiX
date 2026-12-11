// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class PolarToCartesian : TextureFilterBase
    {
        public PolarToCartesian(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));

            // The order of the shader pins.
            Bindables = new()
            {
                Amount, Radius, Angle, Center.X, Center.Y
            };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Angle { get; }
    }
}
