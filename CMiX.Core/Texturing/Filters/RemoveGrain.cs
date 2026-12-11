// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public class RemoveGrain : TextureFilterBase
    {
        public RemoveGrain(PartFactory parts) : base(parts)
        {
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            EdgeMip = parts.Modulatable<float>().Labeled(nameof(EdgeMip));
            Falloff = parts.Modulatable<float>().Labeled(nameof(Falloff));
            SharpEdges = parts.Modulatable<float>().Labeled(nameof(SharpEdges));
            Balance = parts.Modulatable<float>().Labeled(nameof(Balance));

            // The order of the shader pins.
            Bindables = new() { Mip, EdgeMip, Falloff, SharpEdges, Balance };
        }

        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> EdgeMip { get; }
        public ModulatableValue<float> Falloff { get; }
        public ModulatableValue<float> SharpEdges { get; }
        public ModulatableValue<float> Balance { get; }
    }
}
