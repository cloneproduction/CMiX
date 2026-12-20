// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// A clip of 10 frames at 30 fps. The playhead starts to play backward from frame 0 at PlayheadClock.Start.
public class PlayheadDirectionTests
{
    [Theory]
    [InlineData(0, 9)]
    [InlineData(1, 8)]
    [InlineData(9, 0)]
    [InlineData(10, 9)]
    [InlineData(13, 6)]
    public void Update_BackwardLoopFromTheStart_GoesToTheLastFrameThenDownAndWraps(long interval, long frame)
    {
        var transport = Backward(PlayMode.Loop);
        var playhead = StartedWith(transport);

        var position = playhead.Update(transport, PlayheadClock.MiddleOf(interval));

        Assert.Equal(frame, position.Frame);
        Assert.Equal(-1, position.AudioDirection);
    }

    [Fact]
    public void Update_BackwardHoldFromTheStart_HoldsOnFrameZero()
    {
        var transport = Backward(PlayMode.PlayOnceAndHold);
        var playhead = StartedWith(transport);

        var position = playhead.Update(transport, PlayheadClock.MiddleOf(4));

        Assert.Equal(0, position.Frame);
        Assert.True(position.Ended);
    }

    [Fact]
    public void Update_BackwardPlayAfterTheEnd_RestartsFromTheLastFrame()
    {
        var transport = Backward(PlayMode.PlayOnceAndHold);
        var playhead = StartedWith(transport);
        playhead.Update(transport with { Playing = false }, PlayheadClock.MiddleOf(1));
        playhead.Update(transport, PlayheadClock.Start + 1);

        var position = playhead.Update(transport, PlayheadClock.Start + 1 + 0.5 / 30);

        Assert.Equal(9, position.Frame);
        Assert.False(position.Ended);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 4)]
    public void Update_BackwardSeek_ShowsTheSeekFrameFirst(long interval, long frame)
    {
        var transport = Backward(PlayMode.Loop);
        var playhead = StartedWith(transport with { SeekFrame = 5, DoSeek = true });

        Assert.Equal(frame, playhead.Update(transport, PlayheadClock.MiddleOf(interval)).Frame);
    }

    // Backward from frame 0 runs the return leg of PingPong backward: the frames go up first.
    // The edge frames show twice at a turn.
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(7, 7, 1)]
    [InlineData(9, 9, 1)]
    [InlineData(10, 9, -1)]
    [InlineData(19, 0, -1)]
    [InlineData(20, 0, 1)]
    [InlineData(21, 1, 1)]
    public void Update_BackwardPingPongFromTheStart_TurnsAtBothEnds(long interval, long frame, int audioDirection)
    {
        var transport = Backward(PlayMode.PingPong);
        var playhead = StartedWith(transport);

        var position = playhead.Update(transport, PlayheadClock.MiddleOf(interval));

        Assert.Equal(frame, position.Frame);
        Assert.Equal(audioDirection, position.AudioDirection);
    }

    // The playhead is at tick 0, the end of the backward direction: the first update tells the end.
    [Fact]
    public void Update_BackwardPlayOnceFromTheStart_EndsInTheFirstUpdate()
    {
        var playhead = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);

        var position = playhead.Update(Backward(PlayMode.PlayOnceAndHold), PlayheadClock.Start);

        Assert.True(position.Ended);
        Assert.Equal(0, position.Frame);
    }

    // The clip ended 90 frame intervals before the update that turns the direction. The playhead runs back from
    // the end, not from the position that the clock has now: 2.5 intervals later it shows frame 7.
    [Fact]
    public void Update_TurnToBackwardLongAfterTheEnd_RunsBackFromTheLastFrameAtOnce()
    {
        var forward = new Transport { Playing = true, PlayMode = PlayMode.PlayOnceAndHold };
        var playhead = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);
        playhead.Update(forward, PlayheadClock.Start);
        var backward = forward with { Direction = PlayDirection.Backward };

        playhead.Update(backward, PlayheadClock.Start + 100 / 30.0);
        var position = playhead.Update(backward, PlayheadClock.MiddleOf(102));

        Assert.Equal(7, position.Frame);
        Assert.False(position.Ended);
    }

    private static Transport Backward(PlayMode mode)
    {
        return new Transport { Playing = true, Direction = PlayDirection.Backward, PlayMode = mode };
    }

    private static Playhead StartedWith(Transport transport)
    {
        var playhead = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);
        playhead.Update(transport, PlayheadClock.Start);
        return playhead;
    }
}
