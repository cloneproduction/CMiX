// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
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
