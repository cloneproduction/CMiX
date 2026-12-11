// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public class Grain : TextureFilterBase
    {
        public Grain(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            GreyScale = parts.Modulatable<float>().Labeled(nameof(GreyScale));

            // The order of the shader pins.
            Bindables = new() { Amount, Size, Time, Seed, GreyScale };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> Time { get; }
        public ModulatableValue<float> Seed { get; }
        public ModulatableValue<float> GreyScale { get; }
    }
}
