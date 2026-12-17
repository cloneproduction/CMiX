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
    public class RandomModulatorTests
    {
        private static RandomModulator Create() =>
            (RandomModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(RandomModulator));

        [Fact]
        public void Create_ANewModulator_PicksOnOneBeatWithTheFirstSeed()
        {
            var modulator = Create();

            Assert.Equal(0, modulator.Seed.Value);
            Assert.Equal(0, modulator.BeatIndex.Value);
            Assert.Equal(0f, modulator.Center.Value);
            Assert.Equal(1f, modulator.Width.Value);
            Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
            Assert.Equal(1f, modulator.Timing.Seconds.Value);
            Assert.NotNull(modulator.Easing);
        }

        [Fact]
        public void Model_New_HoldsTheDefaultsOfTheRandom()
        {
            var model = new RandomModulatorModel();

            Assert.Equal(0, model.Seed.Value);
            Assert.Equal(0, model.BeatIndex.Value);
            Assert.Equal(0f, model.Center.Value);
            Assert.Equal(1f, model.Width.Value);
            Assert.Equal(Timebase.Beats, model.Timing.Timebase.Value);
            Assert.NotNull(model.Easing);
            Assert.NotNull(model.BeatSteps);
        }

        [Fact]
        public void Outputs_OfARandom_AreValue()
        {
            Assert.Equal(new[] { "Value" }, Create().Outputs.Select(output => output.Name));
        }

        [Fact]
        public void ToModel_OfARandomInSeconds_KeepsTheTimingAndTheSeed()
        {
            var modulator = Create();
            modulator.Timing.Timebase.Value = Timebase.Seconds;
            modulator.Timing.Seconds.Value = 4;
            modulator.Seed.Value = 7;

            var model = (RandomModulatorModel)modulator.ToModel();

            Assert.Equal(Timebase.Seconds, model.Timing.Timebase.Value);
            Assert.Equal(4f, model.Timing.Seconds.Value);
            Assert.Equal(7, model.Seed.Value);
        }
    }
}
