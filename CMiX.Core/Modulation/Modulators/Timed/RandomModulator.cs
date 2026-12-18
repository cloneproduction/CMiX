// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // Picks a new random value of a Seed on each loop, over a length in beats of the master beat or in seconds, bent by the Easing.
    public class RandomModulator : BeatTimedModulatorBase, ITimedModulator
    {
        public RandomModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Timing = parts.Make<Timing>();
            Seed = parts.Value<int>().Labeled(nameof(Seed));
        }

        public double PlayheadAt(double elapsedMilliseconds) => Timing.LoopPhaseAt(AnimatedDouble, elapsedMilliseconds);

        public Timing Timing { get; set; }
        public GenericValue<int> Seed { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
        };
    }
}
