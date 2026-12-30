// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

// A loop takes 2 seconds. The number of an assert is the loops that the modulator played, with the fraction.
public class TimedModulatorBaseTests
{
    private const int LoopMilliseconds = 2000;
    private const int LowestIndex = -4;
    private const int HighestIndex = 4;

    private readonly FakeTimeProvider time = new();
    private readonly LFOModulator modulator;
    private readonly UndoManager undoManager;

    public TimedModulatorBaseTests()
    {
        var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<TimeProvider>(time));
        modulator = (LFOModulator)provider.GetRequiredService<ControlFactory>().Create(typeof(LFOModulator));
        undoManager = provider.GetRequiredService<UndoManager>();
    }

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
    [InlineData(typeof(StepModulator))]
    public async Task PlayheadAt_SecondsWithAMessageFromBeforeTheResync_StartsAtZero(Type type)
    {
        await using var engine = CreateInSeconds(type);

        foreach (var loops in new[] { 3.25, 9.5 })
        {
            engine.Wait(100);
            engine.Receive(loops);
            AssertPlayed(engine, loops);

            engine.Resync();
            engine.Wait(20);
            AssertPlayed(engine, 0.01);

            engine.Wait(400);
            AssertPlayed(engine, 0.21);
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
        engine.Wait(1000);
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

    [Fact]
    public void MultiplyCommand_AtTheLowestIndex_CanNotExecuteUntilADivide()
    {
        Assert.True(modulator.MultiplyCommand.CanExecute(null));

        MoveToTheLowestIndex();
        Assert.Equal(LowestIndex, modulator.BeatIndex.Value);
        Assert.False(modulator.MultiplyCommand.CanExecute(null));
        Assert.True(modulator.DivideCommand.CanExecute(null));

        modulator.Divide();
        Assert.True(modulator.MultiplyCommand.CanExecute(null));
    }

    [Fact]
    public void DivideCommand_AtTheHighestIndex_CanNotExecuteUntilAMultiply()
    {
        Assert.True(modulator.DivideCommand.CanExecute(null));

        MoveToTheHighestIndex();
        Assert.Equal(HighestIndex, modulator.BeatIndex.Value);
        Assert.False(modulator.DivideCommand.CanExecute(null));
        Assert.True(modulator.MultiplyCommand.CanExecute(null));

        modulator.Multiply();
        Assert.True(modulator.DivideCommand.CanExecute(null));
    }

    [Fact]
    public void Multiply_AtTheLowestIndex_AddsNoUndoStep()
    {
        MoveToTheLowestIndex();
        var steps = undoManager.StepCount;

        modulator.Multiply();
        LeaveTheMergeWindow();
        modulator.Multiply();

        Assert.Equal(LowestIndex, modulator.BeatIndex.Value);
        Assert.Equal(steps, undoManager.StepCount);
    }

    [Fact]
    public void Divide_AtTheHighestIndex_AddsNoUndoStep()
    {
        MoveToTheHighestIndex();
        var steps = undoManager.StepCount;

        modulator.Divide();
        LeaveTheMergeWindow();
        modulator.Divide();

        Assert.Equal(HighestIndex, modulator.BeatIndex.Value);
        Assert.Equal(steps, undoManager.StepCount);
    }

    [Fact]
    public void MultiplyCommand_WhenTheIndexReachesAndLeavesTheLimit_RaisesCanExecuteChanged()
    {
        modulator.BeatIndex.Value = LowestIndex + 1;
        var raised = 0;
        modulator.MultiplyCommand.CanExecuteChanged += (_, _) => raised++;

        modulator.Multiply();
        Assert.Equal(1, raised);

        modulator.Divide();
        Assert.Equal(2, raised);
    }

    [Fact]
    public void DivideCommand_WhenTheIndexReachesAndLeavesTheLimit_RaisesCanExecuteChanged()
    {
        modulator.BeatIndex.Value = HighestIndex - 1;
        var raised = 0;
        modulator.DivideCommand.CanExecuteChanged += (_, _) => raised++;

        modulator.Divide();
        Assert.Equal(1, raised);

        modulator.Multiply();
        Assert.Equal(2, raised);
    }

    [Theory]
    [InlineData(LowestIndex, false, true)]
    [InlineData(HighestIndex, true, false)]
    public void FromModel_WithTheIndexAtALimit_OnlyTheOtherCommandCanExecute(int index, bool canMultiply, bool canDivide)
    {
        var raised = 0;
        modulator.MultiplyCommand.CanExecuteChanged += (_, _) => raised++;
        modulator.DivideCommand.CanExecuteChanged += (_, _) => raised++;

        modulator.FromModel(new LFOModulatorModel { BeatIndex = new GenericValueModel<int>(index) });

        Assert.Equal(2, raised);
        Assert.Equal(canMultiply, modulator.MultiplyCommand.CanExecute(null));
        Assert.Equal(canDivide, modulator.DivideCommand.CanExecute(null));
    }

    [Fact]
    public void Dispose_ThenAChangeOfTheIndex_RaisesNoCanExecuteChanged()
    {
        var raised = 0;
        modulator.MultiplyCommand.CanExecuteChanged += (_, _) => raised++;
        modulator.DivideCommand.CanExecuteChanged += (_, _) => raised++;

        modulator.Dispose();
        modulator.BeatIndex.Value = LowestIndex;

        Assert.Equal(0, raised);
    }

    // The moves are inside the merge window: they are one undo step.
    private void MoveToTheLowestIndex()
    {
        for (var i = 0; i < 4; i++)
            modulator.Multiply();
        LeaveTheMergeWindow();
    }

    private void MoveToTheHighestIndex()
    {
        for (var i = 0; i < 4; i++)
            modulator.Divide();
        LeaveTheMergeWindow();
    }

    private void LeaveTheMergeWindow() => time.Now += time.TimestampFrequency;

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
