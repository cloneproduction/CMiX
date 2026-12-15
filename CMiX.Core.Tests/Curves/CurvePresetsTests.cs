// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using Xunit;

namespace CMiX.Core.Tests.Curves
{
    public class CurvePresetsTests
    {
        private const float MinGap = 1f / 1024f;

        [Fact]
        public void Points_OfEveryPreset_StartAtZeroEndAtOneAndKeepTheMinimumGap()
        {
            var presets = CurvePresets.Tone.Concat(CurvePresets.Time).ToList();

            Assert.Equal(12, presets.Count);
            foreach (var preset in presets)
            {
                var points = preset.Curve.Points;
                Assert.True(points.Count >= 2, preset.Name);
                Assert.Equal(0f, points[0].X);
                Assert.Equal(1f, points[points.Count - 1].X);
                for (var i = 1; i < points.Count; i++)
                    Assert.True(points[i].X - points[i - 1].X >= MinGap, $"{preset.Name}: point {i}");
            }
        }

        [Fact]
        public void TimeAt_SinePreset_StaysNearASine()
        {
            var sine = CurvePresets.Time.Single(preset => preset.Name == "Sine").Curve;

            for (var i = 0; i <= 100; i++)
            {
                var x = i / 100f;
                var expected = 0.5f + 0.5f * MathF.Sin(2f * MathF.PI * x);
                Assert.Equal(expected, CurveMath.TimeAt(sine, x), 0.05f);
            }
        }
    }
}
