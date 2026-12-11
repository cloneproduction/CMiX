// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    public class LFOModulator : ModulatorBase
    {
        public LFOModulator(PartFactory parts)
        {
            Period = parts.Value<float>();
            Range = parts.Make<FloatRange>();
            WaveType = parts.Value<WaveType>();
            Quantize = parts.Make<Quantize>();
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Phase"),
            new ModulatorOutput<int>("Cycles"),
            new ModulatorOutput<bool>("Gate"),
        };

        public GenericValue<float> Period { get; set; }
        public FloatRange Range { get; set; }
        public GenericValue<WaveType> WaveType { get; set; }
        public Quantize Quantize { get; set; }
    }
}
