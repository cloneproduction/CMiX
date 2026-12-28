// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Modulation.Modulators;

// Picks a new random value of a Seed on each loop, over a length in beats of the master beat or in seconds, bent by the Easing.
public class RandomModulator : EasedModulatorBase
{
    public RandomModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions, ModulatorPlayheadReader playheads)
        : base(parts, masterBeat, transactions, playheads)
    {
        Seed = parts.Value<int>().Labeled(nameof(Seed));
    }

    public override double PlayheadAt(double elapsedMilliseconds) => Timing.LoopPhaseAt(AnimatedDouble, TimeSinceStart(elapsedMilliseconds));

    public GenericValue<int> Seed { get; set; }

    public override IReadOnlyList<IModulatorOutput> Outputs { get; } = [
        new ModulatorOutput<float>("Value"),
    ];
}
