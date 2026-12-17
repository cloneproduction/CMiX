// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Mathematics;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Signal
{
    public class WaveCurveTests
    {
        private const float Tolerance = 1e-4f;

        private static Easing CreateEasing() =>
            (Easing)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Easing));

        // The values at 0, 0.25, 0.5, 0.75 and 1 of the engine waves, mapped to 0..1.
        // The Rectangle keeps its low value up to the edge at 0.5, the Hold point of the curve.
        [Theory]
        [InlineData(WaveType.Cosine, 1f, 0.5f, 0f, 0.5f, 1f)]
        [InlineData(WaveType.Sine, 0.5f, 1f, 0.5f, 0f, 0.5f)]
        [InlineData(WaveType.Sawtooth, 0f, 0.25f, 0.5f, 0.75f, 1f)]
        [InlineData(WaveType.Triangle, 0f, 0.5f, 1f, 0.5f, 0f)]
        [InlineData(WaveType.Rectangle, 0f, 0f, 0f, 1f, 1f)]
        public void Of_EasingOff_GivesThePlainWave(WaveType waveType, float at0, float at25, float at50, float at75, float at100)
        {
            var easing = CreateEasing();
            easing.IsEnabled.Value = false;

            var curve = WaveCurve.Of(waveType, easing);

            Assert.Equal(at0, CurveMath.TimeAt(curve, 0f), Tolerance);
            Assert.Equal(at25, CurveMath.TimeAt(curve, 0.25f), Tolerance);
            Assert.Equal(at50, CurveMath.TimeAt(curve, 0.5f), Tolerance);
            Assert.Equal(at75, CurveMath.TimeAt(curve, 0.75f), Tolerance);
            Assert.Equal(at100, CurveMath.TimeAt(curve, 1f), Tolerance);
        }

        [Fact]
        public void Of_RectangleJustAfterTheMiddle_IsHigh()
        {
            var easing = CreateEasing();
            easing.IsEnabled.Value = false;

            var curve = WaveCurve.Of(WaveType.Rectangle, easing);

            Assert.Equal(0f, CurveMath.TimeAt(curve, 0.49f), Tolerance);
            Assert.Equal(1f, CurveMath.TimeAt(curve, 0.51f), Tolerance);
        }

        [Fact]
        public void Of_SawtoothWithQuadIn_BendsTheMiddleBelowHalf()
        {
            var easing = CreateEasing();
            easing.IsEnabled.Value = true;
            easing.Transition.Value = TweenerTransition.Quad;
            easing.Mode.Value = TweenerMode.In;

            var curve = WaveCurve.Of(WaveType.Sawtooth, easing);

            Assert.True(CurveMath.TimeAt(curve, 0.5f) < 0.5f);
            Assert.Equal(0f, CurveMath.TimeAt(curve, 0f), Tolerance);
            Assert.Equal(1f, CurveMath.TimeAt(curve, 1f), Tolerance);
        }

        [Fact]
        public void Of_EasingOnWithATransition_GivesTheTweenOfTheWave()
        {
            var easing = CreateEasing();
            easing.IsEnabled.Value = true;
            easing.Transition.Value = TweenerTransition.Cubic;
            easing.Mode.Value = TweenerMode.Out;

            var curve = WaveCurve.Of(WaveType.Triangle, easing);

            var expected = TweenerFloat32.Tween(0.5f, TweenerTransition.Cubic, TweenerMode.Out);
            Assert.Equal(expected, CurveMath.TimeAt(curve, 0.25f), Tolerance);
        }
    }
}
