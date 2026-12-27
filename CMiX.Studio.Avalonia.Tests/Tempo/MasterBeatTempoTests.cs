// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tempo;

public class MasterBeatTempoTests
{
    private readonly AnimatedDouble pulse = new(500);
    private readonly MasterBeatTempo tempo;

    public MasterBeatTempoTests()
    {
        var masterBeat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();
        masterBeat.AnimatedDouble = pulse;
        tempo = new MasterBeatTempo(masterBeat);
    }

    // Moves the pulse to a part of the beat, from 0 (the start) to 1.
    private void MoveTo(double done) => pulse.AnimationPosition = (1 - done) * (1 - done);

    private void NextBeat()
    {
        MoveTo(0.9);
        MoveTo(0);
    }

    [Fact]
    public void Pulse_FourBeats_CountsThemAndFlashesOnTheFirst()
    {
        tempo.ResyncCommand.Execute(null);
        MoveTo(0);

        foreach (var expected in new[] { 1, 2, 3 })
        {
            NextBeat();
            Assert.Equal(expected, tempo.CurrentBeat);
            Assert.Equal(0, tempo.BarFlash);
        }

        NextBeat();
        Assert.Equal(0, tempo.CurrentBeat);
        Assert.Equal(1, tempo.BarFlash, 0.001);

        MoveTo(0.5);
        Assert.Equal(0, tempo.BarFlash, 0.001);
    }

    [Fact]
    public void Pause_ANewBeat_KeepsTheBeatAndHidesTheFlash()
    {
        tempo.ResyncCommand.Execute(null);

        tempo.Pause = true;
        NextBeat();

        Assert.Equal(0, tempo.CurrentBeat);
        Assert.Equal(0, tempo.BarFlash);
    }

    // A Resync starts the beat clock again: the first tick after it is a little into beat 1.
    [Theory]
    [InlineData(0.01)]
    [InlineData(0.3)]
    [InlineData(0.9)]
    public void Resync_AnywhereInABeat_StartsBeatOneNowAndBeatTwoAtTheNextPulse(double done)
    {
        MoveTo(0);
        MoveTo(done);

        tempo.ResyncCommand.Execute(null);
        MoveTo(0.03);

        Assert.Equal(0, tempo.CurrentBeat);
        Assert.True(tempo.BarFlash > 0.9);
        NextBeat();
        Assert.Equal(1, tempo.CurrentBeat);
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
