// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Modulation.Modulators.Beat
{
    public class CurveModulatorTests
    {
        private static CurveModulator Create() =>
            (CurveModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(CurveModulator));

        [Fact]
        public void Create_ANewModulator_PlaysTheTrianglePresetInLoopOnOneBeat()
        {
            var modulator = Create();

            Assert.Equal(CurvePresets.Time.Single(preset => preset.Name == "Triangle").Curve, modulator.Curve.Value);
            Assert.Equal(CurvePlayMode.Loop, modulator.Mode.Value);
            Assert.Equal(0, modulator.BeatIndex.Value);
            Assert.Equal(0.0f, modulator.Center.Value);
            Assert.Equal(1.0f, modulator.Width.Value);
            Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
            Assert.Equal(1.0f, modulator.Timing.Seconds.Value);
        }

        // A clock of 500 ms per period, at a time and a phase that the test sets.
        private sealed class FakeAnimatedDouble : IAnimatedDouble
        {
            public double AnimationPosition => 0;
            public double Phase { get; set; }
            public double Period => 500;
            public double ElapsedMilliseconds { get; set; }
            public double ResyncMilliseconds { get; set; }
            public event EventHandler PositionChanged { add { } remove { } }
        }

        private static CurveModulator CreateOn(FakeAnimatedDouble clock)
        {
            var modulator = Create();
            modulator.AnimatedDouble = clock;
            return modulator;
        }

        [Fact]
        public void PlayheadAt_LoopOnBeats_IsThePhaseOfTheBeat()
        {
            var modulator = CreateOn(new FakeAnimatedDouble { Phase = 0.25 });

            Assert.Equal(0.25, modulator.PlayheadAt(1250), 6);
        }

        [Fact]
        public void PlayheadAt_LoopOnSeconds_WrapsTheTimeOnTheSeconds()
        {
            var modulator = CreateOn(new FakeAnimatedDouble());
            modulator.Timing.Timebase.Value = Timebase.Seconds;
            modulator.Timing.Seconds.Value = 2;

            Assert.Equal(0.5, modulator.PlayheadAt(3000), 6);
        }

        [Fact]
        public void PlayheadAt_LoopAfterPlayAndResync_StaysOnTheBeat()
        {
            var clock = new FakeAnimatedDouble { Phase = 0.25, ElapsedMilliseconds = 1100 };
            var modulator = CreateOn(clock);

            modulator.Play.ClickCommand.Execute(null);
            modulator.MasterBeat.Resync.ClickCommand.Execute(null);

            Assert.Equal(0.25, modulator.PlayheadAt(1100), 6);
        }

        [Fact]
        public void PlayheadAt_OnceBeforePlay_IsAtTheEnd()
        {
            var modulator = CreateOn(new FakeAnimatedDouble());
            modulator.Mode.Value = CurvePlayMode.Once;

            Assert.Equal(1, modulator.PlayheadAt(1000));
        }

        [Fact]
        public void PlayheadAt_OnceAfterPlay_RunsOneLengthThenHoldsAtTheEnd()
        {
            var clock = new FakeAnimatedDouble();
            var modulator = CreateOn(clock);
            modulator.Mode.Value = CurvePlayMode.Once;
            clock.ElapsedMilliseconds = 1000;

            modulator.Play.ClickCommand.Execute(null);

            Assert.Equal(0, modulator.PlayheadAt(1000), 6);
            Assert.Equal(0.5, modulator.PlayheadAt(1250), 6);
            Assert.Equal(1, modulator.PlayheadAt(5000));
        }

        [Fact]
        public void PlayheadAt_OnceAtATimeBeforeThePlay_IsAtTheStart()
        {
            var clock = new FakeAnimatedDouble();
            var modulator = CreateOn(clock);
            modulator.Mode.Value = CurvePlayMode.Once;
            clock.ElapsedMilliseconds = 1000;
            modulator.Play.ClickCommand.Execute(null);

            Assert.Equal(0, modulator.PlayheadAt(0), 6);
        }

        [Fact]
        public void PlayheadAt_OncePlayedBeforeTheClockIsSet_RunsFromTheFirstTimeOfTheClock()
        {
            var modulator = Create();
            modulator.Mode.Value = CurvePlayMode.Once;
            Assert.Null(modulator.AnimatedDouble);

            modulator.Play.ClickCommand.Execute(null);
            modulator.AnimatedDouble = new FakeAnimatedDouble { ElapsedMilliseconds = 1000 };

            Assert.Equal(0, modulator.PlayheadAt(1000), 6);
            Assert.Equal(0.5, modulator.PlayheadAt(1250), 6);
        }

        [Fact]
        public void Reset_OfAChangedCurve_GivesTheTrianglePresetBack()
        {
            var modulator = Create();
            modulator.Curve.Value = Curve.Flat(0.5f);

            modulator.Curve.Reset();

            Assert.Equal(CurvePresets.Time.Single(preset => preset.Name == "Triangle").Curve, modulator.Curve.Value);
        }

        [Fact]
        public void ValueWalker_OfACurveModulator_FindsTheCurveTheModeTheTimebaseAndTheSecondsOnce()
        {
            var paths = ValueWalker.Collect(Create()).Keys.ToList();

            Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Curve)}");
            Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Mode)}");
            Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Timing)}.{nameof(Timing.Timebase)}");
            Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Timing)}.{nameof(Timing.Seconds)}");
        }

        [Fact]
        public void ClickCommand_OfPlay_RaisesTheClickEvent()
        {
            var modulator = Create();
            var count = 0;
            modulator.Play.Click += (s, e) => count++;

            modulator.Play.ClickCommand.Execute(null);

            Assert.Equal(1, count);
        }
    }
}
