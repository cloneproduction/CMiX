// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Tempo;

public class MasterBeatTests
{
    private readonly FakeTimeProvider time = new();
    private readonly RecordingMessageSender sender = new();
    private readonly MasterBeat masterBeat;
    private readonly UndoManager undoManager;

    public MasterBeatTests()
    {
        var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<TimeProvider>(time));
        masterBeat = provider.GetRequiredService<MasterBeat>();
        undoManager = provider.GetRequiredService<UndoManager>();
        provider.GetRequiredService<ControlMessenger>().Register(sender);
    }

    [Fact]
    public void Multiply_OfTheMasterBeat_IsOneStepAndOneMessage()
    {
        masterBeat.Multiply();

        Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
        Assert.Equal(3, sender.Sent.Count);
        Assert.Equal(1, undoManager.StepCount);
    }

    [Fact]
    public void Multiply_TwiceInsideTheWindow_IsOneStepAndTwoMessages()
    {
        var period = masterBeat.Period.Value;

        masterBeat.Multiply();
        masterBeat.Multiply();

        Assert.Equal(2, sender.Outgoing.Count);
        Assert.Equal(1, undoManager.StepCount);
        undoManager.Undo();
        Assert.Equal(period, masterBeat.Period.Value);
    }

    [Fact]
    public void Multiply_TwiceOutsideTheWindow_IsTwoSteps()
    {
        masterBeat.Multiply();
        time.Now += time.TimestampFrequency / 2;
        masterBeat.Multiply();

        Assert.Equal(2, undoManager.StepCount);
    }

    [Fact]
    public void Divide_OfTheMasterBeat_IsOneStep()
    {
        masterBeat.Divide();

        Assert.Equal(1, masterBeat.Index.Value);
        Assert.Equal(1, undoManager.StepCount);
    }

    [Fact]
    public void Multiply_PastTheLowestIndex_StaysAtTheLimit()
    {
        for (var i = 0; i < 4; i++)
            masterBeat.Multiply();

        Assert.Equal(-3, masterBeat.Index.Value);
    }

    [Fact]
    public void Divide_PastTheHighestIndex_StaysAtTheLimit()
    {
        for (var i = 0; i < 4; i++)
            masterBeat.Divide();

        Assert.Equal(3, masterBeat.Index.Value);
    }

    [Fact]
    public void Multiply_AtTheLowestIndex_AddsNoUndoStep()
    {
        MoveToTheLowestIndex();
        var steps = undoManager.StepCount;

        masterBeat.Multiply();
        LeaveTheMergeWindow();
        masterBeat.Multiply();

        Assert.Equal(steps, undoManager.StepCount);
        Assert.Empty(sender.Outgoing);
    }

    [Fact]
    public void Divide_AtTheHighestIndex_AddsNoUndoStep()
    {
        MoveToTheHighestIndex();
        var steps = undoManager.StepCount;

        masterBeat.Divide();
        LeaveTheMergeWindow();
        masterBeat.Divide();

        Assert.Equal(steps, undoManager.StepCount);
        Assert.Empty(sender.Outgoing);
    }

    [Fact]
    public void MultiplyCommand_AtTheLowestIndex_CanNotExecuteUntilADivide()
    {
        Assert.True(masterBeat.MultiplyCommand.CanExecute(null));

        MoveToTheLowestIndex();
        Assert.False(masterBeat.MultiplyCommand.CanExecute(null));
        Assert.True(masterBeat.DivideCommand.CanExecute(null));

        masterBeat.Divide();
        Assert.True(masterBeat.MultiplyCommand.CanExecute(null));
    }

    [Fact]
    public void DivideCommand_AtTheHighestIndex_CanNotExecuteUntilAMultiply()
    {
        Assert.True(masterBeat.DivideCommand.CanExecute(null));

        MoveToTheHighestIndex();
        Assert.False(masterBeat.DivideCommand.CanExecute(null));
        Assert.True(masterBeat.MultiplyCommand.CanExecute(null));

        masterBeat.Multiply();
        Assert.True(masterBeat.DivideCommand.CanExecute(null));
    }

    [Fact]
    public void MultiplyCommand_WhenTheIndexReachesAndLeavesTheLimit_RaisesCanExecuteChanged()
    {
        masterBeat.Multiply();
        masterBeat.Multiply();
        var raised = 0;
        masterBeat.MultiplyCommand.CanExecuteChanged += (_, _) => raised++;

        masterBeat.Multiply();
        Assert.Equal(1, raised);

        masterBeat.Divide();
        Assert.Equal(2, raised);
    }

    [Fact]
    public void DivideCommand_WhenTheIndexReachesAndLeavesTheLimit_RaisesCanExecuteChanged()
    {
        masterBeat.Divide();
        masterBeat.Divide();
        var raised = 0;
        masterBeat.DivideCommand.CanExecuteChanged += (_, _) => raised++;

        masterBeat.Divide();
        Assert.Equal(1, raised);

        masterBeat.Multiply();
        Assert.Equal(2, raised);
    }

    [Fact]
    public void Undo_OfTheStepToTheLimit_RaisesCanExecuteChangedAndTheCommandsCanExecute()
    {
        MoveToTheLowestIndex();
        var multiplyRaised = 0;
        var divideRaised = 0;
        masterBeat.MultiplyCommand.CanExecuteChanged += (_, _) => multiplyRaised++;
        masterBeat.DivideCommand.CanExecuteChanged += (_, _) => divideRaised++;

        undoManager.Undo();

        Assert.Equal(0, masterBeat.Index.Value);
        Assert.Equal(1, multiplyRaised);
        Assert.Equal(1, divideRaised);
        Assert.True(masterBeat.MultiplyCommand.CanExecute(null));

        undoManager.Redo();

        Assert.Equal(2, multiplyRaised);
        Assert.False(masterBeat.MultiplyCommand.CanExecute(null));
    }

    [Fact]
    public void BPM_TypedAfterMultiply_GivesTheModulatorsTheTypedTempo()
    {
        foreach (var bpm in new[] { 120f, 90f })
        {
            masterBeat.Multiply();
            sender.Outgoing.Clear();

            masterBeat.BPM = bpm;

            Assert.Equal(bpm, masterBeat.BPM);
            Assert.Equal(bpm, ModulatorBpm());
            Assert.Equal(0, masterBeat.Index.Value);
            var transaction = Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
            Assert.Contains(transaction.Messages, message => message.ID == masterBeat.BeatIndex.ID);
        }
    }

    [Fact]
    public void Tap_AfterMultiply_GivesTheModulatorsTheTappedTempo()
    {
        foreach (var bpm in new[] { 120f, 150f })
        {
            masterBeat.Multiply();

            TapTwice(bpm);

            Assert.Equal(bpm, masterBeat.BPM);
            Assert.Equal(bpm, ModulatorBpm());
            Assert.Equal(0, masterBeat.Index.Value);
            LetTheTapsEnd();
        }
    }

    [Fact]
    public void Tap_OnceAfterMultiply_KeepsTheTempoOfTheModulators()
    {
        masterBeat.BPM = 60f;
        foreach (var bpm in new[] { 120f, 240f })
        {
            masterBeat.Multiply();
            var index = masterBeat.Index.Value;
            var beatIndex = masterBeat.BeatIndex.Value;

            masterBeat.Tap();

            Assert.Equal(index, masterBeat.Index.Value);
            Assert.Equal(beatIndex, masterBeat.BeatIndex.Value);
            Assert.Equal(bpm, masterBeat.BPM);
            Assert.Equal(bpm, ModulatorBpm());
            time.Now += 6 * time.TimestampFrequency;
        }
    }

    [Fact]
    public void Undo_OfABPMTypedAfterMultiply_GivesTheEarlierTempoBack()
    {
        foreach (var bpm in new[] { 100f, 90f })
        {
            masterBeat.Multiply();
            var index = masterBeat.Index.Value;
            var beatIndex = masterBeat.BeatIndex.Value;
            var earlierBpm = masterBeat.BPM;
            var steps = undoManager.StepCount;
            time.Now += time.TimestampFrequency;

            masterBeat.BPM = bpm;
            Assert.Equal(steps + 1, undoManager.StepCount);
            Assert.Equal(bpm, ModulatorBpm());
            undoManager.Undo();

            Assert.Equal(index, masterBeat.Index.Value);
            Assert.Equal(beatIndex, masterBeat.BeatIndex.Value);
            Assert.Equal(earlierBpm, masterBeat.BPM);
            Assert.Equal(earlierBpm, ModulatorBpm());
        }
    }

    // The moves are inside the merge window: they are one undo step.
    private void MoveToTheLowestIndex()
    {
        for (var i = 0; i < 3; i++)
            masterBeat.Multiply();
        LeaveTheMergeWindow();
        sender.Outgoing.Clear();
    }

    private void MoveToTheHighestIndex()
    {
        for (var i = 0; i < 3; i++)
            masterBeat.Divide();
        LeaveTheMergeWindow();
        sender.Outgoing.Clear();
    }

    [Fact]
    public void ResetBpm_AfterANewTempoAndADivide_BringsBackTheDefaultAsOneStep()
    {
        var bpm = masterBeat.BPM;
        masterBeat.BPM = bpm + 20;
        LeaveTheMergeWindow();
        masterBeat.Divide();
        LeaveTheMergeWindow();
        var changed = masterBeat.BPM;
        var steps = undoManager.StepCount;

        masterBeat.ResetBpmCommand.Execute(null);

        Assert.Equal(bpm, masterBeat.BPM);
        Assert.Equal(0, masterBeat.Index.Value);
        Assert.Equal(steps + 1, undoManager.StepCount);
        undoManager.Undo();
        Assert.Equal(changed, masterBeat.BPM);
    }

    private void LeaveTheMergeWindow() => time.Now += time.TimestampFrequency;

    // The tempo of a modulator in Beats at its own index 0.
    private float ModulatorBpm() => MasterBeat.BpmOf(masterBeat.Periods[masterBeat.BeatIndex.Value]);

    private void TapTwice(float bpm)
    {
        masterBeat.Tap();
        time.Now += (long)(time.TimestampFrequency * 60 / bpm);
        masterBeat.Tap();
    }

    // The first tap after the pause only clears the earlier taps.
    private void LetTheTapsEnd()
    {
        time.Now += 6 * time.TimestampFrequency;
        masterBeat.Tap();
    }
}
