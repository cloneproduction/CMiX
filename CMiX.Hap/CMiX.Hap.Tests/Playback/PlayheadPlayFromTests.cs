// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// A clip at 30 fps. A playhead that gets Update makes the anchor. A second playhead gets PlayFrom with that anchor.
public class PlayheadPlayFromTests
{
    [Fact]
    public void PlayFrom_AnchorOfAnotherPlayhead_GivesItsFrame()
    {
        var early = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var late = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var play = new Transport { Playing = true };
        early.Update(play, PlayheadClock.Start);
        late.Update(play, PlayheadClock.Start + 0.1);
        var follower = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);

        foreach (var interval in new long[] { 10, 40, 77, 130 })
        {
            var time = PlayheadClock.MiddleOf(interval);
            var shown = early.Update(play, time);

            Assert.Equal(shown, follower.PlayFrom(early.Anchor, PlayMode.Loop, time));
        }
        Assert.Equal(40, follower.PlayFrom(early.Anchor, PlayMode.Loop, PlayheadClock.MiddleOf(40)).Frame);
        Assert.Equal(37, late.Update(play, PlayheadClock.MiddleOf(40)).Frame);
    }

    [Fact]
    public void PlayFrom_EndedAnchorInPlayOnceAndEject_GivesNoFrame()
    {
        var transport = new Transport { Playing = true, PlayMode = PlayMode.PlayOnceAndEject };
        var source = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);
        source.Update(transport, PlayheadClock.Start);
        source.Update(transport, PlayheadClock.MiddleOf(15));
        var follower = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);

        var position = follower.PlayFrom(source.Anchor, PlayMode.PlayOnceAndEject, PlayheadClock.MiddleOf(16));

        Assert.True(source.Anchor.Ended);
        Assert.False(position.HasFrame);
        Assert.True(position.Ended);
        Assert.Equal(0, position.AudioDirection);
    }

    [Fact]
    public void PlayFrom_AnchorThatPassesTheEndInPlayOnceAndEject_EndsAndGivesNoFrame()
    {
        var transport = new Transport { Playing = true, PlayMode = PlayMode.PlayOnceAndEject };
        var source = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);
        source.Update(transport, PlayheadClock.Start);
        var follower = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);

        var before = follower.PlayFrom(source.Anchor, PlayMode.PlayOnceAndEject, PlayheadClock.MiddleOf(9));
        var after = follower.PlayFrom(source.Anchor, PlayMode.PlayOnceAndEject, PlayheadClock.MiddleOf(15));

        Assert.False(source.Anchor.Ended);
        Assert.Equal(9, before.Frame);
        Assert.False(after.HasFrame);
        Assert.True(after.Ended);
        Assert.True(follower.Anchor.Ended);
    }

    [Theory]
    [InlineData(12, 7)]
    [InlineData(19, 0)]
    public void PlayFrom_PingPongAnchor_GivesTheFrameOfTheReturnLeg(long interval, long frame)
    {
        var transport = new Transport { Playing = true, PlayMode = PlayMode.PingPong };
        var source = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);
        source.Update(transport, PlayheadClock.Start);
        var follower = new Playhead(PlayheadClock.ThirtyFps(10), PlayheadClock.Timescale);

        var position = follower.PlayFrom(source.Anchor, PlayMode.PingPong, PlayheadClock.MiddleOf(interval));

        Assert.Equal(frame, position.Frame);
        Assert.Equal(-1, position.AudioDirection);
    }
}
