// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modulators
{
    // The preset patterns of the step editor. Each shape repeats every 16 steps, so a count of 32 or 64 shows it again.
    public static class StepPatternPresets
    {
        private const int Period = 16;

        public static IReadOnlyList<StepPatternPreset> All { get; } = new[]
        {
            new StepPatternPreset("Ramp up", Of(RampUp)),
            new StepPatternPreset("Ramp down", Of(step => 1f - RampUp(step))),
            new StepPatternPreset("Triangle", Of(Triangle)),
            new StepPatternPreset("Alternate", Of(Alternate)),
            new StepPatternPreset("Flat", Of(_ => 0.5f)),
        };

        private static StepPattern Of(Func<int, float> valueAt)
        {
            var values = new float[StepPattern.ValueCount];
            for (var step = 0; step < values.Length; step++)
                values[step] = valueAt(step);
            return new StepPattern(values);
        }

        private static float RampUp(int step) => step % Period / (float)(Period - 1);

        private static float Triangle(int step)
        {
            var half = Period / 2;
            var place = step % Period;
            if (place <= half)
                return place / (float)half;
            return (Period - place) / (float)half;
        }

        private static float Alternate(int step)
        {
            if (step % 2 == 0)
                return 1f;
            return 0f;
        }
    }
}
