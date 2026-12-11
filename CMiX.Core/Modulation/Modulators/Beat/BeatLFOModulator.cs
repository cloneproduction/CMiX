// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Transactions;

namespace CMiX.Core.Modulation.Modulators
{
    // An LFO whose period is a beat of the master beat, not a time in seconds.
    public class BeatLFOModulator : BeatTimedModulatorBase
    {
        public BeatLFOModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Quantize = parts.Make<Quantize>();
        }

        public Quantize Quantize { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };
    }
}
