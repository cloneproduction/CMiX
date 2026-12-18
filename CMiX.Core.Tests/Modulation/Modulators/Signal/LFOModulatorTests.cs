// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Modulation.Modulators.Signal
{
    public class LFOModulatorTests
    {
        private static LFOModulator Create() =>
            (LFOModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(LFOModulator));

        // A clock of 500 ms per period, at a phase that the test sets.
        private sealed class FakeAnimatedDouble : IAnimatedDouble
        {
            public double AnimationPosition => 0;
            public double Phase { get; set; }
            public double Period => 500;
            public double ElapsedMilliseconds { get; set; }
            public double ResyncMilliseconds { get; set; }
            public event EventHandler PositionChanged { add { } remove { } }
        }

        private static LFOModulator CreateOn(FakeAnimatedDouble clock)
        {
            var modulator = Create();
            modulator.AnimatedDouble = clock;
            return modulator;
        }

        [Fact]
        public void Create_ANewModulator_PlaysATriangleOnOneBeatWithNoPhase()
        {
            var modulator = Create();

            Assert.Equal(WaveType.Triangle, modulator.WaveType.Value);
            Assert.Equal(0f, modulator.Phase.Value);
            Assert.Equal(0, modulator.BeatIndex.Value);
            Assert.Equal(0f, modulator.Center.Value);
            Assert.Equal(1f, modulator.Width.Value);
            Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
            Assert.Equal(1f, modulator.Timing.Seconds.Value);
        }

        [Fact]
        public void Model_New_HoldsTheDefaultsOfTheLFO()
        {
            var model = new LFOModulatorModel();

            Assert.Equal(WaveType.Triangle, model.WaveType.Value);
            Assert.Equal(0f, model.Phase.Value);
            Assert.Equal(0, model.BeatIndex.Value);
            Assert.Equal(0f, model.Center.Value);
            Assert.Equal(1f, model.Width.Value);
            Assert.Equal(Timebase.Beats, model.Timing.Timebase.Value);
            Assert.NotNull(model.Easing);
            Assert.NotNull(model.Quantize);
            Assert.NotNull(model.BeatSteps);
        }

        [Fact]
        public void Outputs_OfAnLFO_AreValueCyclesAndGate()
        {
            Assert.Equal(new[] { "Value", "Cycles", "Gate" }, Create().Outputs.Select(output => output.Name));
        }

        [Fact]
        public void PlayheadAt_InBeatsWithAPhase_IsThePhaseOfTheBeatPlusThePhaseWrapped()
        {
            var modulator = CreateOn(new FakeAnimatedDouble { Phase = 0.75 });
            modulator.Phase.Value = 0.5f;

            Assert.Equal(0.25, modulator.PlayheadAt(1250), 6);
        }

        [Fact]
        public void PlayheadAt_InSecondsWithAPhase_WrapsTheTimeOnTheSecondsAndAddsThePhase()
        {
            var modulator = CreateOn(new FakeAnimatedDouble());
            modulator.Timing.Timebase.Value = Timebase.Seconds;
            modulator.Timing.Seconds.Value = 2;
            modulator.Phase.Value = 0.25f;

            Assert.Equal(0.75, modulator.PlayheadAt(3000), 6);
        }

        [Fact]
        public void PlayheadAt_InBeatsWithNoClock_IsNaN()
        {
            var modulator = Create();
            modulator.AnimatedDouble = null;

            Assert.True(double.IsNaN(modulator.PlayheadAt(1000)));
        }
    }
}
