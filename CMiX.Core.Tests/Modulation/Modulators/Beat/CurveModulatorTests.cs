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
            Assert.Equal(CurveTimebase.Beats, modulator.Timebase.Value);
            Assert.Equal(1.0f, modulator.Seconds.Value);
        }

        // A clock of 500 ms per period, at a time that the test sets.
        private sealed class FakeAnimatedDouble : IAnimatedDouble
        {
            public double AnimationPosition => 0;
            public double Phase => 0;
            public double Period => 500;
            public double ElapsedMilliseconds { get; set; }
            public event EventHandler PositionChanged { add { } remove { } }
        }

        private static CurveModulator CreateOn(FakeAnimatedDouble clock)
        {
            var modulator = Create();
            modulator.AnimatedDouble = clock;
            return modulator;
        }

        [Fact]
        public void PlayheadAt_LoopOnBeats_WrapsTheTimeOnThePeriod()
        {
            var modulator = CreateOn(new FakeAnimatedDouble());

            Assert.Equal(0.5, modulator.PlayheadAt(1250), 6);
        }

        [Fact]
        public void PlayheadAt_LoopOnSeconds_WrapsTheTimeOnTheSeconds()
        {
            var modulator = CreateOn(new FakeAnimatedDouble());
            modulator.Timebase.Value = CurveTimebase.Seconds;
            modulator.Seconds.Value = 2;

            Assert.Equal(0.5, modulator.PlayheadAt(3000), 6);
        }

        [Fact]
        public void PlayheadAt_LoopAfterResync_StartsAgainFromTheResync()
        {
            var clock = new FakeAnimatedDouble();
            var modulator = CreateOn(clock);
            clock.ElapsedMilliseconds = 1100;

            modulator.MasterBeat.Resync.ClickCommand.Execute(null);

            Assert.Equal(0, modulator.PlayheadAt(1100), 6);
            Assert.Equal(0.5, modulator.PlayheadAt(1350), 6);
        }

        [Fact]
        public void PlayheadAt_LoopAfterPlay_StartsAgainFromThePlay()
        {
            var clock = new FakeAnimatedDouble();
            var modulator = CreateOn(clock);
            clock.ElapsedMilliseconds = 1100;

            modulator.Play.ClickCommand.Execute(null);

            Assert.Equal(0, modulator.PlayheadAt(1100), 6);
            Assert.Equal(0.5, modulator.PlayheadAt(1350), 6);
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
        public void PlayheadAt_ATimeBeforeThePlay_IsAtTheStartInOnceAndInLoop()
        {
            var clock = new FakeAnimatedDouble();
            var modulator = CreateOn(clock);
            clock.ElapsedMilliseconds = 1000;
            modulator.Play.ClickCommand.Execute(null);

            Assert.Equal(0, modulator.PlayheadAt(0), 6);
            modulator.Mode.Value = CurvePlayMode.Once;
            Assert.Equal(0, modulator.PlayheadAt(0), 6);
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
            Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Timebase)}");
            Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Seconds)}");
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
