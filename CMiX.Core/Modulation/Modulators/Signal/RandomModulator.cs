// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    public class RandomModulator : ModulatorBase
    {
        public RandomModulator(PartFactory parts)
        {
            Center = parts.Value<float>();
            Width = parts.Value<float>();
            Seed = parts.Value<int>();
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
        };

        public GenericValue<float> Center { get; set; }
        public GenericValue<float> Width { get; set; }
        public GenericValue<int> Seed { get; set; }
    }
}
