// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// A clip of 100 frames at 30 fps. The playhead starts to play at PlayheadClock.Start.
public class PlayheadTransportTests
{
    private const double Change = PlayheadClock.Start + 2.0123;
    private const double Moment = 1e-4;

    private static readonly Transport Loop = new() { Playing = true };

    [Fact]
    public void Update_ChangeOfSpeed_MakesNoJump()
    {
        var playhead = StartedWith(Loop);
        var before = playhead.Update(Loop, Change - Moment).Frame;

        var after = playhead.Update(Loop with { Speed = 2.5 }, Change).Frame;

        Assert.Equal(60, before);
        Assert.Equal(before, after);
    }

    [Fact]
    public void Update_ChangeOfDirection_MakesNoJump()
    {
        var playhead = StartedWith(Loop);
        var before = playhead.Update(Loop, Change - Moment).Frame;
        var backward = Loop with { Direction = PlayDirection.Backward };

        var after = playhead.Update(backward, Change).Frame;
        var later = playhead.Update(backward, Change + 0.5).Frame;

        Assert.Equal(before, after);
        Assert.Equal(45, later);
    }

    [Fact]
    public void Update_ChangeOfPlayMode_MakesNoJump()
    {
        var playhead = StartedWith(Loop);
        var before = playhead.Update(Loop, Change - Moment).Frame;

        var after = playhead.Update(Loop with { PlayMode = PlayMode.PingPong }, Change).Frame;

        Assert.Equal(before, after);
    }

    [Fact]
    public void Update_PauseThenPlay_ResumesAtTheSameFrame()
    {
        var playhead = StartedWith(Loop);
        var paused = playhead.Update(Loop with { Playing = false }, Change);
        var held = playhead.Update(Loop with { Playing = false }, Change + 5);

        var resumed = playhead.Update(Loop, Change + 5);
        var later = playhead.Update(Loop, Change + 5 + 1);

        Assert.Equal(paused.Frame, held.Frame);
        Assert.Equal(0, held.AudioDirection);
        Assert.Equal(paused.Frame, resumed.Frame);
        Assert.Equal(paused.Frame + 30, later.Frame);
    }

    [Fact]
    public void Update_Seek_SetsTheFrameAndClearsEnded()
    {
        var hold = Loop with { PlayMode = PlayMode.PlayOnceAndHold };
        var playhead = StartedWith(hold);
        var ended = playhead.Update(hold, PlayheadClock.Start + 10);

        var sought = playhead.Update(hold with { SeekFrame = 42, DoSeek = true }, PlayheadClock.Start + 11);

        Assert.True(ended.Ended);
        Assert.Equal(42, sought.Frame);
        Assert.False(sought.Ended);
    }

    [Fact]
    public void Update_SeekPastTheLastFrame_GoesToTheLastFrame()
    {
        var playhead = StartedWith(Loop with { Playing = false, SeekFrame = 500, DoSeek = true });

        Assert.Equal(99, playhead.Update(Loop with { Playing = false }, Change).Frame);
    }

    [Fact]
    public void Update_PlayAfterTheEnd_RestartsAtFrameZero()
    {
        var hold = Loop with { PlayMode = PlayMode.PlayOnceAndHold };
        var playhead = StartedWith(hold);
        playhead.Update(hold, PlayheadClock.Start + 10);
        playhead.Update(hold with { Playing = false }, PlayheadClock.Start + 11);

        var restarted = playhead.Update(hold, PlayheadClock.Start + 12);

        Assert.Equal(0, restarted.Frame);
        Assert.False(restarted.Ended);
    }

    [Fact]
    public void Update_SpeedZero_HoldsTheFrameWhilePlaying()
    {
        var playhead = StartedWith(Loop);
        var stopped = Loop with { Speed = 0 };
        var first = playhead.Update(stopped, Change);

        var second = playhead.Update(stopped, Change + 3);

        Assert.True(stopped.Playing);
        Assert.Equal(first.Frame, second.Frame);
        Assert.Equal(0, second.AudioDirection);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 10)]
    [InlineData(2, 20)]
    public void Update_SpeedTen_SkipsFrames(long interval, long frame)
    {
        var fast = Loop with { Speed = 10 };
        var playhead = StartedWith(fast);

        Assert.Equal(frame, playhead.Update(fast, PlayheadClock.Start + (interval + 0.05) / 30.0).Frame);
    }

    [Fact]
    public void Update_ChangeOfSpeedThenSeek_OnlyTheSeekIncrementsTheGeneration()
    {
        var hold = Loop with { PlayMode = PlayMode.PlayOnceAndHold };
        var playhead = StartedWith(hold);
        playhead.Update(hold with { Speed = 2 }, Change);
        var afterSpeed = playhead.Anchor.Generation;
        playhead.Update(hold with { Speed = 2, SeekFrame = 3, DoSeek = true }, Change + 1);
        var afterSeek = playhead.Anchor.Generation;

        Assert.Equal(0, afterSpeed);
        Assert.Equal(1, afterSeek);
    }

    private static Playhead StartedWith(Transport transport)
    {
        var playhead = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        playhead.Update(transport, PlayheadClock.Start);
        return playhead;
    }
}
