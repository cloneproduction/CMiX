// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// Two peers get the same transport changes at the same times of the shared clock.
// One peer updates at 60 fps, the other at 25 fps. They show the same frame at the same time.
public class PlayheadSyncTests
{
    private const double Duration = 20;

    [Theory]
    [InlineData(PlayMode.Loop)]
    [InlineData(PlayMode.PingPong)]
    [InlineData(PlayMode.PlayOnceAndHold)]
    [InlineData(PlayMode.PlayOnceAndEject)]
    public void Update_SameTransportHistoryAtOtherRates_GivesTheSameFrame(PlayMode mode)
    {
        var fast = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var slow = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var start = new Transport { Playing = true, PlayMode = mode };

        var previous = start;
        var previousTime = PlayheadClock.Start;
        for (var step = 0; step <= Duration * 10; step++)
        {
            var time = PlayheadClock.Start + step / 10.0;
            var transport = TransportAt(start, step);
            UpdateBetween(fast, previous, previousTime, time, 1 / 60.0);
            UpdateBetween(slow, previous, previousTime, time, 1 / 25.0);

            Assert.Equal(fast.Update(transport, time), slow.Update(transport, time));
            previous = transport;
            previousTime = time;
        }
    }

    [Fact]
    public void Update_PlaySeenInOtherUpdatesWithTheSameChangeTime_GivesTheSameFrame()
    {
        var early = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var late = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var play = new Transport { Playing = true, ChangeTime = PlayheadClock.Start };

        early.Update(play, PlayheadClock.Start + 0.001);
        late.Update(play, PlayheadClock.Start + 0.05);
        var time = PlayheadClock.MiddleOf(40);

        Assert.Equal(40, early.Update(play, time).Frame);
        Assert.Equal(early.Update(play, time), late.Update(play, time));
    }

    [Fact]
    public void Update_PlaySeenInOtherUpdatesWithNoChangeTime_AnchorsAtTheUpdate()
    {
        var early = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var late = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var play = new Transport { Playing = true };

        early.Update(play, PlayheadClock.Start);
        late.Update(play, PlayheadClock.Start + 0.1);
        var time = PlayheadClock.MiddleOf(40);

        Assert.Equal(40, early.Update(play, time).Frame);
        Assert.Equal(37, late.Update(play, time).Frame);
    }

    [Fact]
    public void Update_SeekSeenInOtherUpdatesWithTheSameChangeTime_GivesTheSameFrame()
    {
        var early = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var late = new Playhead(PlayheadClock.ThirtyFps(100), PlayheadClock.Timescale);
        var play = new Transport { Playing = true, ChangeTime = PlayheadClock.Start };
        early.Update(play, PlayheadClock.Start);
        late.Update(play, PlayheadClock.Start);
        var seek = play with { SeekFrame = 20, DoSeek = true, ChangeTime = PlayheadClock.Start + 1 };

        early.Update(seek, PlayheadClock.Start + 1.01);
        late.Update(seek, PlayheadClock.Start + 1.06);
        var time = PlayheadClock.Start + 1 + 10.5 / 30.0;

        Assert.Equal(30, early.Update(play, time).Frame);
        Assert.Equal(early.Update(play, time), late.Update(play, time));
    }

    // The changes of the history, one each tenth of a second at the given steps.
    private static Transport TransportAt(Transport start, int step)
    {
        if (step < 20)
            return start;
        if (step < 40)
            return start with { Speed = 3 };
        if (step < 50)
            return start with { Speed = 3, Direction = PlayDirection.Backward };
        if (step < 60)
            return start with { Playing = false, Direction = PlayDirection.Backward };
        if (step == 60)
            return start with { SeekFrame = 70, DoSeek = true };
        return start with { Speed = 0.7 };
    }

    // Updates with the last transport at the rate of the peer, between two changes.
    private static void UpdateBetween(Playhead playhead, Transport transport, double from, double to, double interval)
    {
        for (var time = from + interval; time < to; time += interval)
            playhead.Update(transport with { DoSeek = false }, time);
    }
}
