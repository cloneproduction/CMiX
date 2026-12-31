// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tempo;

public class MasterBeatTempoTests
{
    private readonly AnimatedDouble pulse = new(500);
    private readonly InterfaceState state = new();
    private readonly LanguageWatcher watcher;
    private readonly MasterBeatTempo tempo;

    public MasterBeatTempoTests()
    {
        var provider = TestServiceProviderFactory.Create();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        masterBeat.AnimatedDouble = pulse;
        watcher = LanguageScope.WatcherOf(state);
        tempo = new MasterBeatTempo(masterBeat, provider.GetRequiredService<BeatAnimations>(), watcher);
    }

    // The status of the master beat is empty. TempoRoleRulesTests has the texts of the other roles.
    [AvaloniaFact]
    public void Language_ChangedTwoTimes_RaisesTheStatusTextEachTime()
    {
        watcher.Attach();
        var raised = 0;
        tempo.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(tempo.StatusText))
                raised++;
        };

        LanguageScope.ChangeTwoTimes(state, () => Assert.Equal(1, raised), () => Assert.Equal(2, raised));
    }

    // Moves the clock to a place in beats: 2.5 is the middle of the third beat.
    private void MoveTo(double beats) => pulse.Tick(beats * pulse.Period, beats);

    private void MoveOverTheStartOf(int beat)
    {
        MoveTo(beat - 0.1);
        MoveTo(beat);
    }

    [AvaloniaFact]
    public void Pulse_FourBeats_CountsThemAndFlashesOnTheFirst()
    {
        tempo.ResyncCommand.Execute(null);
        MoveTo(0);

        foreach (var expected in new[] { 1, 2, 3 })
        {
            MoveOverTheStartOf(expected);
            Assert.Equal(expected, tempo.CurrentBeat);
            Assert.Equal(0, tempo.BarFlash);
        }

        MoveOverTheStartOf(4);
        Assert.Equal(0, tempo.CurrentBeat);
        Assert.Equal(1, tempo.BarFlash, 0.001);

        MoveTo(4.5);
        Assert.Equal(0, tempo.BarFlash, 0.001);
    }

    [AvaloniaFact]
    public void CurrentBeat_WhenThePlaceJumps_IsTheBeatOfThePlace()
    {
        MoveTo(0.2);

        MoveTo(6.3);
        Assert.Equal(2, tempo.CurrentBeat);

        MoveTo(3.4);
        Assert.Equal(3, tempo.CurrentBeat);
    }

    [AvaloniaFact]
    public void CurrentBeat_TicksInOneBeat_IsRaisedOnce()
    {
        var raised = 0;
        tempo.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MasterBeatTempo.CurrentBeat))
                raised++;
        };

        MoveTo(1.1);
        MoveTo(1.2);
        MoveTo(1.3);

        Assert.Equal(1, raised);
    }

    [AvaloniaFact]
    public void Pause_ANewBeat_KeepsTheBeatAndHidesTheFlash()
    {
        tempo.ResyncCommand.Execute(null);

        tempo.Pause = true;
        MoveOverTheStartOf(1);

        Assert.Equal(0, tempo.CurrentBeat);
        Assert.Equal(0, tempo.BarFlash);
    }

    [AvaloniaFact]
    public void Resync_InPause_ShowsBeatOneAlsoAfterPlay()
    {
        for (var round = 0; round < 2; round++)
        {
            MoveTo(2.4);
            Assert.Equal(2, tempo.CurrentBeat);

            tempo.Pause = true;
            tempo.ResyncCommand.Execute(null);
            MoveTo(0);
            Assert.Equal(0, tempo.CurrentBeat);
            Assert.Equal(0, tempo.BarFlash);

            tempo.Pause = false;
            Assert.Equal(1, tempo.BarFlash);
            MoveTo(0.1);
            Assert.Equal(0, tempo.CurrentBeat);
            Assert.Equal(0.8, tempo.BarFlash, 0.001);
        }
    }

    // A Resync starts the beat clock again: the first tick after it is a little into beat 1.
    [AvaloniaTheory]
    [InlineData(0.01)]
    [InlineData(0.3)]
    [InlineData(0.9)]
    public void Resync_AnywhereInABeat_StartsBeatOneNowAndBeatTwoAtTheNextPulse(double done)
    {
        MoveTo(2);
        MoveTo(2 + done);

        tempo.ResyncCommand.Execute(null);
        MoveTo(0.03);

        Assert.Equal(0, tempo.CurrentBeat);
        Assert.True(tempo.BarFlash > 0.9);
        MoveOverTheStartOf(1);
        Assert.Equal(1, tempo.CurrentBeat);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void IsEngineBeatLost_OnAndOffTwice_FollowsTheBeatClockAndRaisesEachChange(bool isPaused)
    {
        using var engine = new FakeEngineBeats();
        var strip = engine.Provider.GetRequiredService<MasterBeatTempo>();
        engine.MasterBeat.Pause.Value = isPaused;
        var raised = new List<bool>();
        strip.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MasterBeatTempo.IsEngineBeatLost))
                raised.Add(strip.IsEngineBeatLost);
        };

        engine.Advance(5000);
        engine.Animations.Tick();
        Assert.False(strip.IsEngineBeatLost);

        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            engine.Animations.Tick();
            Assert.False(strip.IsEngineBeatLost);

            engine.Advance(1000);
            engine.Animations.Tick();
            engine.Animations.Tick();
            Assert.True(strip.IsEngineBeatLost);
        }

        engine.Receive(4.5);
        engine.Animations.Tick();
        Assert.Equal([true, false, true, false], raised);
    }

    // Each round changes the tempo in the middle of a beat, then goes to the next beat.
    [AvaloniaFact]
    public void Pulse_TheTempoChangesInABeat_CountsOnlyTheBeatsThatStart()
    {
        var time = new FakeTimeProvider();
        var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<TimeProvider>(time));
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var animations = provider.GetRequiredService<BeatAnimations>();
        animations.Attach();
        var strip = provider.GetRequiredService<MasterBeatTempo>();
        strip.ResyncCommand.Execute(null);
        var beats = 0;

        void Play(double part)
        {
            time.Now += (long)(part * masterBeat.Period.Value * time.TimestampFrequency / 1000);
            animations.Tick();
        }

        foreach (var change in new Action[] { () => masterBeat.BPM = 120, masterBeat.Multiply, masterBeat.Divide, () => masterBeat.BPM = 60 })
        {
            Play(0.5);
            change();
            Play(0.02);
            Assert.Equal(beats, strip.CurrentBeat);

            Play(0.5);
            beats = (beats + 1) % 4;
            Assert.Equal(beats, strip.CurrentBeat);
        }
    }
}
