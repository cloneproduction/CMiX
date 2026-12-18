// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // Plays a wave of a Wave Type over a length in beats of the master beat or in seconds, bent by the Easing and shifted by the Phase.
    public class LFOModulator : BeatTimedModulatorBase, ITimedModulator
    {
        public LFOModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Timing = parts.Make<Timing>();
            WaveType = parts.Value<WaveType>().Labeled(nameof(WaveType));
            Phase = parts.Value<float>().Labeled(nameof(Phase));
            Quantize = parts.Make<Quantize>();
        }

        // The place in the loop plus the Phase, wrapped. A NaN place stays NaN.
        public double PlayheadAt(double elapsedMilliseconds) =>
            Fraction(Timing.LoopPhaseAt(AnimatedDouble, elapsedMilliseconds) + Phase.Value);

        private static double Fraction(double value) => value - Math.Floor(value);

        public Timing Timing { get; set; }
        public GenericValue<WaveType> WaveType { get; set; }
        public GenericValue<float> Phase { get; set; }
        public Quantize Quantize { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
            new ModulatorOutput<int>("Cycles"),
            new ModulatorOutput<bool>("Gate"),
        };
    }
}
