// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // Plays a pattern of steps, one step for each loop of the Timing, in the order of the Direction.
    public class StepModulator : TimedModulatorBase, ITimedModulator
    {
        public StepModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Steps = parts.Value<StepPattern>().Labeled(nameof(Steps));
            StepCount = parts.Value<int>().Labeled(nameof(StepCount));
            Direction = parts.Value<StepDirection>().Labeled(nameof(Direction));
            Bipolar = parts.Value<bool>().Labeled(nameof(Bipolar));
            Timing = parts.Make<Timing>();
        }

        public GenericValue<StepPattern> Steps { get; set; }
        public GenericValue<int> StepCount { get; set; }
        public GenericValue<StepDirection> Direction { get; set; }
        public GenericValue<bool> Bipolar { get; set; }
        public Timing Timing { get; set; }

        // The middle of the current step, from 0 to 1: (index + 0.5) / count. The bar of the step is Floor(playhead * count).
        // The count is clamped as StepPatternMath clamps it. NaN when the length of a step is not known.
        public double PlayheadAt(double elapsedMilliseconds)
        {
            var length = Timing.LengthMilliseconds(AnimatedDouble);
            if (double.IsNaN(length) || length <= 0)
                return double.NaN;

            var count = Math.Clamp(StepCount.Value, 1, StepPattern.ValueCount);
            var cycle = Timing.LoopsAt(AnimatedDouble, elapsedMilliseconds);
            var index = StepPatternMath.IndexAt(count, Direction.Value, cycle);
            return (index + 0.5) / count;
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };
    }
}
