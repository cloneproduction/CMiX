// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed
{
    public class ITimedModulatorTests
    {
        [Theory]
        [InlineData(typeof(CurveModulator))]
        [InlineData(typeof(LFOModulator))]
        [InlineData(typeof(RandomModulator))]
        public void Timing_OfATimedModulator_IsTheTimingPartOfTheModulator(Type type)
        {
            var modulator = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

            var timed = Assert.IsAssignableFrom<ITimedModulator>(modulator);
            Assert.NotNull(timed.Timing);
            Assert.Same(type.GetProperty(nameof(ITimedModulator.Timing))!.GetValue(modulator), timed.Timing);
        }

        [Fact]
        public void BeatStepModulator_HasNoTiming_IsNotATimedModulator()
        {
            Assert.False(typeof(ITimedModulator).IsAssignableFrom(typeof(BeatStepModulator)));
        }
    }
}
