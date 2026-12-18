// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Tempo
{
    public class TimingTests
    {
        private static Timing Create() =>
            (Timing)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Timing));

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

        [Fact]
        public void LoopPhaseAt_SecondsAfterAResync_CountsFromTheResync()
        {
            var timing = Create();
            timing.Timebase.Value = Timebase.Seconds;
            timing.Seconds.Value = 2;
            var beat = new FakeAnimatedDouble { ResyncMilliseconds = 2500 };

            Assert.Equal(0, timing.LoopPhaseAt(beat, 2500), 6);
            Assert.Equal(0.25, timing.LoopPhaseAt(beat, 3000), 6);
        }

        [Fact]
        public void LoopPhaseAt_SecondsAtATickJustBeforeTheResync_IsZero()
        {
            var timing = Create();
            timing.Timebase.Value = Timebase.Seconds;
            timing.Seconds.Value = 2;

            Assert.Equal(0, timing.LoopPhaseAt(new FakeAnimatedDouble { ResyncMilliseconds = 2500 }, 2490), 6);
        }

        [Fact]
        public void Create_ANewTiming_IsOneBeatOrOneSecond()
        {
            var timing = Create();

            Assert.Equal(Timebase.Beats, timing.Timebase.Value);
            Assert.Equal(1.0f, timing.Seconds.Value);
        }

        [Fact]
        public void LoopPhaseAt_Beats_IsThePhaseOfTheBeat()
        {
            var timing = Create();

            Assert.Equal(0.25, timing.LoopPhaseAt(new FakeAnimatedDouble { Phase = 0.25 }, 1250), 6);
        }

        [Fact]
        public void LoopPhaseAt_Seconds_WrapsTheClockOnTheSeconds()
        {
            var timing = Create();
            timing.Timebase.Value = Timebase.Seconds;
            timing.Seconds.Value = 2;

            Assert.Equal(0.5, timing.LoopPhaseAt(new FakeAnimatedDouble { Phase = 0.25 }, 3000), 6);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-1f)]
        public void LoopPhaseAt_SecondsNotPositive_IsNaN(float seconds)
        {
            var timing = Create();
            timing.Timebase.Value = Timebase.Seconds;
            timing.Seconds.Value = seconds;

            Assert.True(double.IsNaN(timing.LoopPhaseAt(new FakeAnimatedDouble(), 3000)));
        }

        [Fact]
        public void LoopPhaseAt_BeatsWithNoBeat_IsNaN()
        {
            var timing = Create();

            Assert.True(double.IsNaN(timing.LoopPhaseAt(null, 3000)));
        }

        [Fact]
        public void LengthMilliseconds_SecondsWithNoBeat_IsTheSecondsInMilliseconds()
        {
            var timing = Create();
            timing.Timebase.Value = Timebase.Seconds;
            timing.Seconds.Value = 2;

            Assert.Equal(2000, timing.LengthMilliseconds(null), 6);
        }
    }
}
