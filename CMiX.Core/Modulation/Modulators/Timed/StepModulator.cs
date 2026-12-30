// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Modulation.Modulators;

// Plays a pattern of steps, one step for each loop of the Timing, in the order of the Direction.
public class StepModulator : EasedModulatorBase
{
    public StepModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions, ModulatorPlayheadReader playheads)
        : base(parts, masterBeat, transactions, playheads)
    {
        Steps = parts.Value<StepPattern>().Labeled(nameof(Steps));
        StepCount = parts.Value<int>().Labeled(nameof(StepCount));
        Direction = parts.Value<StepDirection>().Labeled(nameof(Direction));
        Bipolar = parts.Value<bool>().Labeled(nameof(Bipolar));
    }

    public GenericValue<StepPattern> Steps { get; set; }
    public GenericValue<int> StepCount { get; set; }
    public GenericValue<StepDirection> Direction { get; set; }
    public GenericValue<bool> Bipolar { get; set; }

    // The middle of the current step, from 0 to 1: (index + 0.5) / count. The bar of the step is Floor(playhead * count).
    // The count is clamped as StepPatternMath clamps it. NaN when the length of a step is not known.
    public override double PlayheadAt(double elapsedMilliseconds)
    {
        var length = Timing.LengthMilliseconds(AnimatedDouble);
        if (double.IsNaN(length) || length <= 0)
            return double.NaN;

        var count = Math.Clamp(StepCount.Value, 1, StepPattern.ValueCount);
        var cycle = CycleAt(elapsedMilliseconds, length);
        var index = StepPatternMath.IndexAt(count, Direction.Value, cycle);
        return (index + 0.5) / count;
    }

    // The loops of the engine minus the loops of the beat, and the time of the clock of the Studio that it was taken.
    private int _cycleOffset;
    private double _offsetTakenAt = double.NegativeInfinity;

    // In Beats the step changes with the beat, and the engine gives only its number.
    private int CycleAt(double elapsedMilliseconds, double length)
    {
        var loops = Timing.LoopsAt(AnimatedDouble, TimeSinceStart(elapsedMilliseconds));
        if (Timing.Timebase.Value == Timebase.Seconds)
            return loops;

        TakeCycleOffset(elapsedMilliseconds, length);
        if (!IsAfterResync(_offsetTakenAt))
            return loops;

        return loops + _cycleOffset;
    }

    // The two places are a few milliseconds apart, so the difference is a whole number after the round.
    private void TakeCycleOffset(double elapsedMilliseconds, double length)
    {
        if (EnginePlayheadSince(ResyncMilliseconds, elapsedMilliseconds) is not { } playhead)
            return;

        var engineLoops = playhead.Cycle + playhead.Phase + playhead.AgeMilliseconds / length;
        _cycleOffset = (int)Math.Round(engineLoops - (AnimatedDouble.Loops + AnimatedDouble.Phase));
        _offsetTakenAt = elapsedMilliseconds;
    }

    public override IReadOnlyList<IModulatorOutput> Outputs { get; } = [new ModulatorOutput<float>("Value")];
}
