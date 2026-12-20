// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

public class ClockExtrapolationTests
{
    private const double Epsilon = 1e-6;

    [Theory]
    [InlineData(0.99999, 0)]
    [InlineData(1, 1)]
    [InlineData(1.5, 1)]
    public void TravelTicks_PartOfATick_RoundsDown(double seconds, long expected)
    {
        Assert.Equal(expected, ClockExtrapolation.TravelTicks(seconds, 1, 1));
    }

    [Fact]
    public void TicksAt_Backward_SubtractsTheTravel()
    {
        var anchor = new PlayheadAnchor(0, 10, 5000, PlayDirection.Backward, 2, false);

        Assert.Equal(5000 - 2 * 30000, ClockExtrapolation.TicksAt(anchor, 11, PlayheadClock.Timescale));
    }

    [Fact]
    public void TicksAt_EndedAnchor_HoldsThePosition()
    {
        var anchor = new PlayheadAnchor(0, 10, 5000, PlayDirection.Forward, 1, true);

        Assert.Equal(5000, ClockExtrapolation.TicksAt(anchor, 20, PlayheadClock.Timescale));
    }

    // 29.97 fps: frames of 1001 ticks at the timescale 30000. 107892 frames last one hour.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(107892)]
    public void Update_NtscOverOneHour_GivesTheFrameAtItsEdgeWithNoDrift(long frame)
    {
        var playhead = new Playhead(TimeTable.FromEntries([new TimeEntry(200000, 1001)]), PlayheadClock.Timescale);
        var transport = new Transport { Playing = true };
        playhead.Update(transport, PlayheadClock.Start);
        var edge = PlayheadClock.Start + frame * 1001 / 30000.0;

        Assert.Equal(frame, playhead.Update(transport, edge + Epsilon).Frame);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(107892)]
    public void Update_NtscJustBeforeAnEdge_GivesTheFrameBefore(long frame)
    {
        var playhead = new Playhead(TimeTable.FromEntries([new TimeEntry(200000, 1001)]), PlayheadClock.Timescale);
        var transport = new Transport { Playing = true };
        playhead.Update(transport, PlayheadClock.Start);
        var edge = PlayheadClock.Start + frame * 1001 / 30000.0;

        Assert.Equal(frame - 1, playhead.Update(transport, edge - Epsilon).Frame);
    }
}
