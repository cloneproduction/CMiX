// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// A clip of 10 frames at 30 fps. The playhead starts to play at PlayheadClock.Start.
public class PlayheadPlayModeTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(9, 9)]
    [InlineData(10, 0)]
    [InlineData(23, 3)]
    public void Update_Loop_GivesTheFrameOfTheTimeAndWraps(long interval, long frame)
    {
        var transport = Playing(PlayMode.Loop);
        var playhead = StartedWith(transport);

        var position = playhead.Update(transport, PlayheadClock.MiddleOf(interval));

        Assert.Equal(frame, position.Frame);
        Assert.Equal(1, position.AudioDirection);
        Assert.False(position.Ended);
    }

    // The first and the last frame show once at a turn.
    [Fact]
    public void Update_PingPong_TurnsAtBothEnds()
    {
        var transport = Playing(PlayMode.PingPong);
        var playhead = StartedWith(transport);
        long[] expected = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0, 1, 2];

        var frames = Enumerable.Range(0, expected.Length)
            .Select(interval => playhead.Update(transport, PlayheadClock.MiddleOf(interval)).Frame)
            .ToArray();

        Assert.Equal(expected, frames);
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(12, -1)]
    [InlineData(18, 1)]
    public void Update_PingPong_GivesTheAudioDirectionOfTheLeg(long interval, int direction)
    {
        var transport = Playing(PlayMode.PingPong);
        var playhead = StartedWith(transport);

        Assert.Equal(direction, playhead.Update(transport, PlayheadClock.MiddleOf(interval)).AudioDirection);
    }

    [Fact]
    public void Update_PlayOnceAndHold_StaysOnTheLastFrameAndEnds()
    {
        var transport = Playing(PlayMode.PlayOnceAndHold);
        var playhead = StartedWith(transport);

        var before = playhead.Update(transport, PlayheadClock.MiddleOf(9));
        var after = playhead.Update(transport, PlayheadClock.MiddleOf(15));

        Assert.Equal(9, before.Frame);
        Assert.False(before.Ended);
        Assert.Equal(9, after.Frame);
        Assert.True(after.Ended);
        Assert.Equal(0, after.AudioDirection);
    }

    [Fact]
    public void Update_PlayOnceAndEject_GivesNoFrameAndEnds()
    {
        var transport = Playing(PlayMode.PlayOnceAndEject);
        var playhead = StartedWith(transport);

        var before = playhead.Update(transport, PlayheadClock.MiddleOf(9));
        var after = playhead.Update(transport, PlayheadClock.MiddleOf(15));

        Assert.Equal(9, before.Frame);
        Assert.False(after.HasFrame);
        Assert.Equal(PlayheadPosition.NoFrame, after.Frame);
        Assert.True(after.Ended);
        Assert.Equal(0, after.AudioDirection);
    }

    [Fact]
    public void Update_PlayOnceAndHoldWithNoUpdateNearTheEnd_EndsAtTheSameFrame()
    {
        var transport = Playing(PlayMode.PlayOnceAndHold);
        var playhead = StartedWith(transport);

        var position = playhead.Update(transport, PlayheadClock.MiddleOf(500));

        Assert.Equal(9, position.Frame);
        Assert.True(position.Ended);
    }

    // 3 frames of 1000 ticks, then 2 frames of 500 ticks, at the timescale 1000.
    [Theory]
    [InlineData(0.5, 0)]
    [InlineData(2.5, 2)]
    [InlineData(3.25, 3)]
    [InlineData(3.75, 4)]
    [InlineData(4.25, 0)]
    public void Update_VariableFrameRate_GivesTheFrameOfTheTime(double seconds, long frame)
    {
        var playhead = new Playhead(TimeTable.FromEntries([new TimeEntry(3, 1000), new TimeEntry(2, 500)]), 1000);
        var transport = new Transport { Playing = true };
        playhead.Update(transport, PlayheadClock.Start);

        Assert.Equal(frame, playhead.Update(transport, PlayheadClock.Start + seconds).Frame);
    }

    private static Transport Playing(PlayMode mode) => new() { Playing = true, PlayMode = mode };

    private static Playhead StartedWith(Transport transport)
    {
        var playhead = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);
        playhead.Update(transport, PlayheadClock.Start);
        return playhead;
    }
}
