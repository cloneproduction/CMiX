// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed
{
    public class StepModulatorTests
    {
        private static ControlFactory CreateFactory() =>
            TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        private static StepModulator Create() => (StepModulator)CreateFactory().Create(typeof(StepModulator));

        private static StepPattern Preset(string name) => StepPatternPresets.All.Single(preset => preset.Name == name).Pattern;

        private static IControlModel ThroughJson(IControlModel model) =>
            JsonSerializer.Deserialize<IControlModel>(JsonSerializer.Serialize(model, ProjectSerializer.Options), ProjectSerializer.Options)!;

        private static void AssertDefaults(StepModulator modulator)
        {
            Assert.Equal(Preset("Ramp up"), modulator.Steps.Value);
            Assert.Equal(16, modulator.StepCount.Value);
            Assert.Equal(StepDirection.Forward, modulator.Direction.Value);
            Assert.False(modulator.Bipolar.Value);
            Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
            Assert.Equal(1.0f, modulator.Timing.Seconds.Value);
        }

        [Fact]
        public void Create_ANewModulator_PlaysTheRampUpPresetForwardOnSixteenSteps()
        {
            AssertDefaults(Create());
        }

        // The fake clock has a period of 500 ms. A time of 2750 ms is in the middle of the sixth loop: 5 whole loops.
        [Theory]
        [InlineData(StepDirection.Forward, 2)]
        [InlineData(StepDirection.Backward, 0)]
        [InlineData(StepDirection.PingPong, 1)]
        public void PlayheadAt_AfterFiveLoops_IsTheMiddleOfTheStepOfTheDirection(StepDirection direction, int index)
        {
            var modulator = Create();
            modulator.AnimatedDouble = new FakeAnimatedDouble();
            modulator.StepCount.Value = 3;
            modulator.Direction.Value = direction;

            var playhead = modulator.PlayheadAt(2750);

            Assert.Equal((index + 0.5) / 3, playhead, 9);
            Assert.Equal(index, (int)Math.Floor(playhead * 3));
        }

        [Fact]
        public void PlayheadAt_RandomAfterFiveLoops_IsTheMiddleOfTheStepOfStepPatternMath()
        {
            var modulator = Create();
            modulator.AnimatedDouble = new FakeAnimatedDouble();
            modulator.StepCount.Value = 3;
            modulator.Direction.Value = StepDirection.Random;
            var index = StepPatternMath.IndexAt(3, StepDirection.Random, 5);

            Assert.Equal((index + 0.5) / 3, modulator.PlayheadAt(2750), 9);
        }

        [Fact]
        public void PlayheadAt_BeatsWithNoClock_IsNaN()
        {
            var modulator = Create();
            modulator.AnimatedDouble = null;

            Assert.True(double.IsNaN(modulator.PlayheadAt(2750)));
        }

        [Fact]
        public void Deserialize_OfASerializedModulator_KeepsTheStepsAndTheirSettings()
        {
            var modulator = Create();
            modulator.Steps.Value = Preset("Triangle");
            modulator.StepCount.Value = 8;
            modulator.Direction.Value = StepDirection.PingPong;
            modulator.Bipolar.Value = true;
            modulator.Timing.Timebase.Value = Timebase.Seconds;

            var model = Assert.IsType<StepModulatorModel>(ThroughJson(modulator.ToModel()));
            var loaded = (StepModulator)CreateFactory().Create(model);

            Assert.Equal(Preset("Triangle"), loaded.Steps.Value);
            Assert.Equal(8, loaded.StepCount.Value);
            Assert.Equal(StepDirection.PingPong, loaded.Direction.Value);
            Assert.True(loaded.Bipolar.Value);
            Assert.Equal(Timebase.Seconds, loaded.Timing.Timebase.Value);
        }

        [Fact]
        public void Deserialize_OfAnOldBeatStepModulator_OpensAStepModulatorWithTheDefaults()
        {
            const string json = """
                {
                  "$type": "CMiX.Core.Modulation.Modulators.BeatStepModulatorModel",
                  "ID": "6f1c1e8a-3d2b-4c55-9a77-0b1d2e3f4a5b",
                  "BeatSteps": { "Steps": [ { "Value": true }, { "Value": false } ] },
                  "StepManager": {
                    "ManagerData": {
                      "Items": [ { "$type": "CMiX.Core.Tempo.BeatStepModel", "Value": 0.5 } ]
                    }
                  }
                }
                """;

            var model = JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options);
            var loaded = Assert.IsType<StepModulator>(CreateFactory().Create(model));

            Assert.Equal(Guid.Parse("6f1c1e8a-3d2b-4c55-9a77-0b1d2e3f4a5b"), loaded.ID);
            AssertDefaults(loaded);
        }
    }
}
