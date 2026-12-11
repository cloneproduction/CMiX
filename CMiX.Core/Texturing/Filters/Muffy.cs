// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class Muffy : TextureFilterBase
    {
        public Muffy(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Frequency = parts.Make<ModulatableVector2>().Labeled(nameof(Frequency));
            Phase = parts.Make<ModulatableVector2>().Labeled(nameof(Phase));

            // The order of the shader pins.
            Bindables = new() { Amount, Frequency.X, Frequency.Y, Phase.X, Phase.Y };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableVector2 Frequency { get; }
        public ModulatableVector2 Phase { get; }
    }
}
