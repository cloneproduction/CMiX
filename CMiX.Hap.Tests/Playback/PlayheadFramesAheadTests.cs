// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// A clip of 100 frames at 30 fps and an engine at 60 fps: a sample every half update, 1 / 120 second.
// The playhead starts to play at PlayheadClock.Start. A place is a frame position with its fraction.
public class PlayheadFramesAheadTests
{
    private const double EngineFramesPerSecond = 60;

    [Fact]
    public void FramesAhead_Speed1_SamplesOnUntilItHoldsFourFrames()
    {
        Assert.Equal([10, 11, 12, 13], Ahead(PlayMode.Loop, 1, 10.6));
    }

    [Fact]
    public void FramesAhead_Speed4AtTheEndOfALoop_FillsTheWindowAcrossTheWrap()
    {
        Assert.Equal([95, 96, 97, 98, 99, 0, 1, 2, 3], Ahead(PlayMode.Loop, 4, 95.5));
    }

    [Fact]
    public void FramesAhead_Speed10_GivesTheFramesOfEachHalfUpdate()
    {
        Assert.Equal([0, 3, 5, 8, 10, 13, 15, 18, 20], Ahead(PlayMode.Loop, 10, 0.6));
    }

    [Fact]
    public void FramesAhead_Speed4PingPongAtTheTurn_GivesEachFrameOnceInPlayOrder()
    {
        Assert.Equal([97, 98, 99, 96, 95, 94, 93], Ahead(PlayMode.PingPong, 4, 97.5));
    }

    [Fact]
    public void FramesAhead_PlayOnceAndHoldAtTheEnd_StopsAtTheLastFrame()
    {
        Assert.Equal([97, 98, 99], Ahead(PlayMode.PlayOnceAndHold, 4, 97.5));
    }

    [Fact]
    public void FramesAhead_Paused_GivesTheFrameOnly()
    {
        var playhead = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        playhead.Update(new Transport(), PlayheadClock.Start);

        Assert.Equal([0], FramesAhead(playhead, PlayMode.Loop, PlayheadClock.Start + 1));
    }

    [Fact]
    public void FramesAhead_PlayOnceAndEjectAfterTheEnd_GivesNoFrame()
    {
        var transport = new Transport { Playing = true, PlayMode = PlayMode.PlayOnceAndEject };
        var playhead = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        playhead.Update(transport, PlayheadClock.Start);
        var time = PlayheadClock.Start + 5;
        playhead.Update(transport, time);

        Assert.Empty(FramesAhead(playhead, PlayMode.PlayOnceAndEject, time));
    }

    private static long[] Ahead(PlayMode mode, double speed, double place)
    {
        var transport = new Transport { Playing = true, PlayMode = mode, Speed = speed };
        var playhead = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        playhead.Update(transport, PlayheadClock.Start);
        var time = PlayheadClock.Start + place / (30.0 * speed);
        playhead.Update(transport, time);
        return FramesAhead(playhead, mode, time);
    }

    private static long[] FramesAhead(Playhead playhead, PlayMode mode, double time)
    {
        var frames = new long[ReadAheadRules.WindowSize];
        var count = playhead.FramesAhead(mode, time, EngineFramesPerSecond, frames);
        return frames[..count];
    }
}
