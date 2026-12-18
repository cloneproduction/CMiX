// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modulators
{
    // The engine and the Studio call this code, so both give the same step for one cycle.
    public static class StepPatternMath
    {
        // The step of a cycle. The count is clamped from 1 to StepPattern.ValueCount. A negative cycle wraps.
        public static int IndexAt(int count, StepDirection direction, int cycle)
        {
            var steps = Math.Clamp(count, 1, StepPattern.ValueCount);
            switch (direction)
            {
                case StepDirection.Backward:
                    return steps - 1 - Wrap(cycle, steps);
                case StepDirection.PingPong:
                    return PingPongIndex(steps, cycle);
                case StepDirection.Random:
                    return (int)(Mix((uint)cycle) % (uint)steps);
                default:
                    return Wrap(cycle, steps);
            }
        }

        // The value of the step of a cycle. The count is clamped from 1 to the number of values of the pattern.
        public static float ValueAt(StepPattern pattern, int count, StepDirection direction, int cycle)
        {
            if (pattern?.Values is null || pattern.Values.Count == 0)
                return 0f;
            var steps = Math.Clamp(count, 1, pattern.Values.Count);
            return pattern.Values[IndexAt(steps, direction, cycle)];
        }

        private static int PingPongIndex(int steps, int cycle)
        {
            if (steps == 1)
                return 0;
            var period = 2 * steps - 2;
            var place = Wrap(cycle, period);
            if (place < steps)
                return place;
            return period - place;
        }

        private static int Wrap(int value, int length)
        {
            var rest = value % length;
            if (rest < 0)
                rest += length;
            return rest;
        }

        // The finalizer of MurmurHash3 (fmix32): a fixed hash, the same on every peer and every run.
        private static uint Mix(uint value)
        {
            value ^= value >> 16;
            value *= 0x85ebca6b;
            value ^= value >> 13;
            value *= 0xc2b2ae35;
            value ^= value >> 16;
            return value;
        }
    }
}
