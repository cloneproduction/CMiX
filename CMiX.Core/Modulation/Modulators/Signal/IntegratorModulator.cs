// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // Drives a value that grows by Offset each frame while Step is true. Reset sets it to ResetValue.
    // The engine holds the accumulator. Core holds the parameters.
    public class IntegratorModulator : ModulatorBase
    {
        public IntegratorModulator(PartFactory parts)
        {
            Offset = parts.Value<float>();
            Step = parts.Value<bool>();
            ResetValue = parts.Value<float>();
            Reset = parts.Make<CMiXButton>();
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
        };

        public GenericValue<float> Offset { get; set; }
        public GenericValue<bool> Step { get; set; }
        public GenericValue<float> ResetValue { get; set; }
        public CMiXButton Reset { get; set; }
    }
}
