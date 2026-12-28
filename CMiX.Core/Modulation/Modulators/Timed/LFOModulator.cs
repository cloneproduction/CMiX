// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Modulation.Modulators;

// Plays a wave of a Wave Type over a length in beats of the master beat or in seconds, bent by the Easing and shifted by the Phase.
public class LFOModulator : EasedModulatorBase
{
    public LFOModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions, ModulatorPlayheadReader playheads)
        : base(parts, masterBeat, transactions, playheads)
    {
        WaveType = parts.Value<WaveType>().Labeled(nameof(WaveType));
        Phase = parts.Value<float>().Labeled(nameof(Phase));
        Quantize = parts.Make<Quantize>();
    }

    // The place in the loop plus the Phase, wrapped. A NaN place stays NaN.
    public override double PlayheadAt(double elapsedMilliseconds) =>
        Fraction(Timing.LoopPhaseAt(AnimatedDouble, TimeSinceStart(elapsedMilliseconds)) + Phase.Value);

    private static double Fraction(double value) => value - Math.Floor(value);

    public GenericValue<WaveType> WaveType { get; set; }
    public GenericValue<float> Phase { get; set; }
    public Quantize Quantize { get; set; }

    public override IReadOnlyList<IModulatorOutput> Outputs { get; } = [
        new ModulatorOutput<float>("Value"),
        new ModulatorOutput<int>("Cycles"),
        new ModulatorOutput<bool>("Gate"),
    ];
}
