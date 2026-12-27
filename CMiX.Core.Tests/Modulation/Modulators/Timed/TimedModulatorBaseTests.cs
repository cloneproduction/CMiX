// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

// A loop takes 2 seconds. The number of an assert is the loops that the modulator played, with the fraction.
public class TimedModulatorBaseTests
{
    private const int LoopMilliseconds = 2000;

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    public async Task PlayheadAt_SecondsAfterTheEngineStopsAndComesBack_GoesOnThenAligns(Type type)
    {
        await using var engine = CreateInSeconds(type);

        foreach (var loops in new[] { 3.25, 9.5 })
        {
            engine.Wait(100);
            engine.Receive(loops);
            AssertPlayed(engine, loops);

            engine.Wait(100);
            AssertPlayed(engine, loops + 0.05);

            engine.Wait(3000);
            AssertPlayed(engine, loops + 1.55);
        }
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    [InlineData(typeof(RandomModulator))]
    public async Task PlayheadAt_SecondsAfterAResyncWithNoEngine_StartsAtZero(Type type)
    {
        await using var engine = CreateInSeconds(type);
        engine.Wait(2500);
        AssertPlayed(engine, 1.25);

        for (var round = 1; round <= 2; round++)
        {
            engine.Resync();
            AssertPlayed(engine, 0);

            engine.Wait(1998);
            AssertPlayed(engine, 0.999);

            engine.Wait(2502);
            AssertPlayed(engine, 2.25);
        }
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    public async Task PlayheadAt_SecondsAfterAResyncOfAStoppedEngine_StartsAtZeroThenAligns(Type type)
    {
        await using var engine = CreateInSeconds(type);

        foreach (var loops in new[] { 3.25, 9.5 })
        {
            engine.Wait(100);
            engine.Receive(loops);
            AssertPlayed(engine, loops);
            engine.Wait(1000);

            engine.Resync();
            AssertPlayed(engine, 0);

            engine.Wait(2500);
            AssertPlayed(engine, 1.25);
        }
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    [InlineData(typeof(RandomModulator))]
    public async Task PlayheadAt_SecondsAtATickJustBeforeAResync_StartsAtZero(Type type)
    {
        await using var engine = CreateInSeconds(type);
        engine.Wait(2490);

        engine.Beat.ResyncMilliseconds = 2500;

        AssertPlayed(engine, 0);
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    public async Task PlayheadAt_SecondsAfterAResyncWithTheEngine_EndsAtTheNewPlace(Type type)
    {
        await using var engine = CreateInSeconds(type);

        foreach (var loops in new[] { 3.25, 9.5 })
        {
            engine.Wait(100);
            engine.Receive(loops);
            AssertPlayed(engine, loops);

            engine.Resync();
            AssertPlayed(engine, 0);

            engine.Wait(20);
            engine.Receive(loops + 0.01);
            AssertPlayed(engine, loops + 0.01);

            engine.Wait(20);
            engine.Receive(0.02);
            AssertPlayed(engine, 0.02);

            engine.Wait(2100);
            AssertPlayed(engine, 1.07);
        }
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    public async Task PlayheadAt_BeatsWithTheEngine_IsThePhaseOfTheBeat(Type type)
    {
        await using var engine = new FakeEnginePlayheads(type);

        foreach (var phase in new[] { 0.25, 0.5 })
        {
            engine.Wait(100);
            engine.Receive(3.75);
            engine.Beat.Phase = phase;

            Assert.Equal(phase, engine.Playhead, 6);
        }

        Assert.Equal(0, engine.Messages.ReadCount);
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    public async Task PlayheadAt_InPause_AddsNoAge(Type type)
    {
        await using var engine = CreateInSeconds(type);
        engine.Wait(100);
        engine.Modulator.MasterBeat.Pause.Value = true;

        foreach (var loops in new[] { 3.98, 9.98 })
        {
            engine.Receive(loops);
            AssertPlayed(engine, loops);

            engine.WaitInPause(100);
            AssertPlayed(engine, loops);
        }

        engine.Modulator.MasterBeat.Pause.Value = false;
        AssertPlayed(engine, 10.03);
    }

    private static FakeEnginePlayheads CreateInSeconds(Type type)
    {
        var engine = new FakeEnginePlayheads(type);
        engine.Modulator.Timing.Timebase.Value = Timebase.Seconds;
        engine.Modulator.Timing.Seconds.Value = LoopMilliseconds / 1000f;
        return engine;
    }

    // The Step shows the middle of its step, one step for each loop. The others show the place in the loop.
    private static void AssertPlayed(FakeEnginePlayheads engine, double loops)
    {
        var expected = loops % 1;
        if (engine.Modulator is StepModulator step)
            expected = (Math.Floor(loops) % step.StepCount.Value + 0.5) / step.StepCount.Value;

        Assert.Equal(expected, engine.Playhead, 6);
    }
}
