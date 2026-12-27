// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tempo;

// The beats of the Studio follow the beats of the engine. One beat is 1000 ms.
public sealed class BeatAnimationsEngineTests : IDisposable
{
    private readonly FakeEngineBeats engine = new();

    private BeatAnimations Animations => engine.Animations;

    private MasterBeat MasterBeat => engine.MasterBeat;

    public void Dispose() => engine.Dispose();

    [AvaloniaTheory]
    [InlineData(-2, 4)]
    [InlineData(0, 1)]
    [InlineData(2, 0.25)]
    public void Tick_WithTheBeatsOfTheEngine_ShowsThePhaseOfTheEngine(int offset, double loopsInABeat)
    {
        AssertFollows(1260.3);

        MasterBeat.Multiply();
        AssertFollows(2520.85);

        MasterBeat.Divide();
        MasterBeat.Divide();
        AssertFollows(631.45);

        void AssertFollows(double beats)
        {
            engine.Receive(beats);
            AssertPlace(beats * loopsInABeat, MasterBeat.AnimatedDoubleProvider(MasterBeat.BeatIndex.Value + offset));
        }
    }

    [AvaloniaFact]
    public void Tick_AfterTheEngineStopsAndComesBack_GoesOnThenAligns()
    {
        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            engine.Advance(250);
            AssertPlace(beats + 0.25, MasterBeat.AnimatedDouble);

            engine.Advance(400);
            AssertPlace(beats + 0.65, MasterBeat.AnimatedDouble);

            engine.Advance(3000);
            AssertPlace(beats + 3.65, MasterBeat.AnimatedDouble);
        }
    }

    [AvaloniaFact]
    public void Tick_AfterTheEngineStopsWhileNoBeatIsObserved_GoesOnFromTheLastTick()
    {
        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            engine.Receive(5000.1);
            engine.Advance(2400);

            AssertPlace(beats + 2.4, MasterBeat.AnimatedDouble);
        }
    }

    [AvaloniaFact]
    public void BPM_ChangedWithTheEngine_KeepsThePlaceUntilTheEngineGivesItsOwn()
    {
        foreach (var (bpm, beats) in new[] { (120f, 1260.3), (60f, 7.85) })
        {
            engine.Receive(beats);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            MasterBeat.BPM = bpm;
            AssertPlaceBeforeATick(beats, MasterBeat.AnimatedDouble);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            engine.Receive(beats * 2);
            AssertPlace(beats * 2, MasterBeat.AnimatedDouble);
        }
    }

    [AvaloniaFact]
    public void Period_OfZeroWithTheEngine_TakesTheEngineThenHolds()
    {
        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            MasterBeat.Period.Value = 0;
            engine.Receive(beats);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            engine.Advance(700);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            MasterBeat.Period.Value = 1000;
            engine.Advance(250);
            AssertPlace(beats + 0.25, MasterBeat.AnimatedDouble);
        }
    }

    [AvaloniaFact]
    public void Pause_WithTheEngine_HoldsThenGoesOn()
    {
        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            MasterBeat.Pause.Value = true;
            engine.Advance(300);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            engine.Receive(beats);
            engine.Advance(300);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            engine.Receive(beats);
            MasterBeat.Pause.Value = false;
            engine.Advance(400);
            AssertPlace(beats + 0.4, MasterBeat.AnimatedDouble);
        }
    }

    [AvaloniaFact]
    public void Pause_AfterTheEngineStops_HoldsThenGoesOn()
    {
        engine.Receive(1260.3);
        AssertPlace(1260.3, MasterBeat.AnimatedDouble);
        engine.Advance(600);

        for (var beats = 1260.9; beats < 1262; beats += 0.4)
        {
            MasterBeat.Pause.Value = true;
            engine.Advance(700);
            AssertPlace(beats, MasterBeat.AnimatedDouble);

            MasterBeat.Pause.Value = false;
            engine.Advance(400);
            AssertPlace(beats + 0.4, MasterBeat.AnimatedDouble);
        }
    }

    // The engine sends its old place until it has the Resync.
    [AvaloniaFact]
    public void Resync_WithTheEngine_EndsAtTheFirstBeat()
    {
        var strip = engine.Provider.GetRequiredService<MasterBeatTempo>();

        foreach (var beats in new[] { 1262.3, 7.85 })
        {
            engine.Receive(beats);
            AssertPlace(beats, MasterBeat.AnimatedDouble);
            Assert.Equal((int)beats % 4, strip.CurrentBeat);

            strip.ResyncCommand.Execute(null);
            Assert.Equal(0, strip.CurrentBeat);

            engine.Advance(20);
            AssertPlace(beats + 0.02, MasterBeat.AnimatedDouble);
            Assert.Equal((int)beats % 4, strip.CurrentBeat);

            engine.Receive(0.01);
            AssertPlace(0.01, MasterBeat.AnimatedDouble);
            Assert.Equal(0, strip.CurrentBeat);

            engine.Receive(1.1);
            AssertPlace(1.1, MasterBeat.AnimatedDouble);
            Assert.Equal(1, strip.CurrentBeat);
        }
    }

    [AvaloniaFact]
    public void Tick_WithTheBeatsOfTheEngine_LeavesTheProjectUnchanged()
    {
        var undo = engine.Provider.GetRequiredService<UndoManager>();
        var unsaved = engine.Provider.GetRequiredService<UnsavedChanges>();
        var recorder = new RecordingMessageSender();
        engine.Provider.GetRequiredService<ControlMessenger>().Register(recorder);
        engine.Peer.IsJoined = true;
        undo.Clear();
        unsaved.MarkSaved();

        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            AssertPlace(beats, MasterBeat.AnimatedDouble);
        }

        Assert.Equal(0, UndoCounts.StepsOf(undo));
        Assert.False(unsaved.HasChanges);
        Assert.Empty(recorder.Outgoing);

        MasterBeat.Multiply();
        Assert.NotEmpty(recorder.Outgoing);
    }

    [AvaloniaFact]
    public void Tick_WithEveryBeatObserved_ReadsTheEngineOnce()
    {
        EventHandler handler = (_, _) => { };
        foreach (var animatedDouble in Animations.AnimatedDoubles)
            animatedDouble.PositionChanged += handler;
        var before = engine.Messages.ReadCount;

        Animations.Tick();
        Assert.Equal(before + 1, engine.Messages.ReadCount);

        Animations.Tick();
        Assert.Equal(before + 2, engine.Messages.ReadCount);
    }

    // The fastest loop is 1/128 of a beat. Its count leaves the range of an int before the count of the beat does.
    [AvaloniaTheory]
    [InlineData(1e6 + 0.25)]
    [InlineData(2e7 + 0.25)]
    public void Tick_AfterManyDays_KeepsThePlaceOfTheBeat(double beats)
    {
        EventHandler handler = (_, _) => { };
        Animations.AnimatedDoubles[0].PositionChanged += handler;
        engine.Receive(beats);

        AssertPlace(beats, MasterBeat.AnimatedDouble);

        Assert.Equal((int)Math.Min(beats * 128, int.MaxValue), Animations.AnimatedDoubles[0].Loops);
    }

    // Ticks while the beat is observed, then compares its whole loops and its phase.
    private void AssertPlace(double loops, IAnimatedDouble beat)
    {
        EventHandler handler = (_, _) => { };
        beat.PositionChanged += handler;
        Animations.Tick();
        beat.PositionChanged -= handler;

        AssertPlaceBeforeATick(loops, beat);
    }

    // An elapsed time is cut to 100 ns, so the phase has 6 good decimals.
    private static void AssertPlaceBeforeATick(double loops, IAnimatedDouble beat)
    {
        Assert.Equal((int)loops, beat.Loops);
        Assert.Equal(loops - (int)loops, beat.Phase, 6);
    }
}
