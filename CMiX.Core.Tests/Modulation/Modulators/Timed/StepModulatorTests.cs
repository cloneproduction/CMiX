// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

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

    [Theory]
    [InlineData(StepDirection.Forward, 2)]
    [InlineData(StepDirection.Backward, 0)]
    [InlineData(StepDirection.PingPong, 1)]
    public void PlayheadAt_AfterFiveLoops_IsTheMiddleOfTheStepOfTheDirection(StepDirection direction, int index)
    {
        var modulator = Create();
        modulator.AnimatedDouble = new FakeAnimatedDouble { Loops = 5 };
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
        modulator.AnimatedDouble = new FakeAnimatedDouble { Loops = 5 };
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
    public async Task PlayheadAt_BeatsWithTheEngine_IsTheStepOfTheEngine()
    {
        await using var engine = new FakeEnginePlayheads(typeof(StepModulator));

        foreach (var (beats, loops) in new[] { (3.25, 40.25), (100.5, 5.5) })
        {
            engine.Wait(100);
            PlayBeats(engine, beats);
            engine.Receive(loops);
            AssertStepOfCycle(engine, (int)loops);

            engine.Wait(1000);
            PlayBeats(engine, beats + 2);
            AssertStepOfCycle(engine, (int)loops + 2);
        }
    }

    // The message is 0 to 16 ms old, and the beat of the Studio is up to 16 ms before or after the engine.
    [Theory]
    [InlineData(37)]
    [InlineData(-13)]
    public async Task PlayheadAt_BeatsAtTheEdgeOfAStep_ChangesWithTheBeat(int offset)
    {
        await using var engine = new FakeEnginePlayheads(typeof(StepModulator));
        engine.Wait(100);

        foreach (var error in new[] { -16, 0, 16 })
        {
            for (var place = -20; place <= 20; place++)
            {
                for (var age = 0; age <= 16; age++)
                {
                    engine.Receive(20 + offset + (place - age) / 500.0);
                    engine.Wait(age);
                    PlayBeats(engine, 20 + (place + error) / 500.0);

                    AssertStepOfCycle(engine, engine.Beat.Loops + offset);
                }
            }
        }
    }

    [Fact]
    public async Task PlayheadAt_BeatsAfterAResyncWithNoEngine_IsTheFirstStep()
    {
        await using var engine = new FakeEnginePlayheads(typeof(StepModulator));

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(100);
            PlayBeats(engine, 3.25);
            engine.Receive(40.25);
            AssertStepOfCycle(engine, 40);
            engine.Wait(1000);

            engine.Resync();
            PlayBeats(engine, 0);
            AssertStepOfCycle(engine, 0);

            engine.Wait(1000);
            PlayBeats(engine, 2);
            AssertStepOfCycle(engine, 2);
        }
    }

    [Fact]
    public async Task PlayheadAt_BeatsWithAMessageFromBeforeTheResync_IsTheStepOfTheBeat()
    {
        await using var engine = new FakeEnginePlayheads(typeof(StepModulator));

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(100);
            PlayBeats(engine, 3.25);
            engine.Receive(40.25);
            AssertStepOfCycle(engine, 40);

            engine.Resync();
            engine.Wait(20);
            PlayBeats(engine, 0.04);
            AssertStepOfCycle(engine, 0);
        }
    }

    // The beat starts again at 0 with no Resync, so the last offset gives a cycle below 0.
    [Theory]
    [InlineData(StepDirection.Forward)]
    [InlineData(StepDirection.Backward)]
    [InlineData(StepDirection.PingPong)]
    [InlineData(StepDirection.Random)]
    public async Task PlayheadAt_BeatsWithACycleBelowZero_WrapsThenAligns(StepDirection direction)
    {
        await using var engine = new FakeEnginePlayheads(typeof(StepModulator));
        ((StepModulator)engine.Modulator).Direction.Value = direction;

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(100);
            PlayBeats(engine, 100.5);
            engine.Receive(3.5);
            AssertStepOfCycle(engine, 3);

            engine.Wait(1000);
            PlayBeats(engine, 5.5);
            AssertStepOfCycle(engine, -92);
        }
    }

    [Theory]
    [InlineData(2_000_000_001)]
    [InlineData(int.MaxValue - 1)]
    public async Task PlayheadAt_BeatsWithManyLoops_IsTheStepOfTheEngine(int cycle)
    {
        await using var engine = new FakeEnginePlayheads(typeof(StepModulator));

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(100);
            PlayBeats(engine, 3.5);
            engine.Receive(cycle + 0.5);
            AssertStepOfCycle(engine, cycle);

            engine.Wait(1000);
            PlayBeats(engine, 13.5);
            AssertStepOfCycle(engine, unchecked(cycle + 10));
        }
    }

    private static void PlayBeats(FakeEnginePlayheads engine, double beats)
    {
        engine.Beat.Loops = (int)Math.Floor(beats);
        engine.Beat.Phase = beats - engine.Beat.Loops;
    }

    private static void AssertStepOfCycle(FakeEnginePlayheads engine, int cycle)
    {
        var step = (StepModulator)engine.Modulator;
        var index = StepPatternMath.IndexAt(step.StepCount.Value, step.Direction.Value, cycle);
        Assert.Equal((index + 0.5) / step.StepCount.Value, engine.Playhead, 9);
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
