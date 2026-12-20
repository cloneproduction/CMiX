// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The position of the playhead on the unfolded media line, from its anchor and the shared clock.
internal static class ClockExtrapolation
{
    // The whole media ticks that the playhead travels in the elapsed seconds, rounded down.
    public static long TravelTicks(double elapsedSeconds, double speed, long timescale)
    {
        return (long)Math.Floor(elapsedSeconds * timescale * speed);
    }

    public static long TicksAt(PlayheadAnchor anchor, double time, long timescale)
    {
        if (anchor.Ended)
            return anchor.Ticks;
        var travel = TravelTicks(time - anchor.Time, anchor.Speed, timescale);
        if (anchor.Direction == PlayDirection.Backward)
            return anchor.Ticks - travel;
        return anchor.Ticks + travel;
    }

    // The position with the part of a tick. The audio follows it, so its place does not wait for the next tick.
    public static double ExactTicksAt(PlayheadAnchor anchor, double time, long timescale)
    {
        if (anchor.Ended)
            return anchor.Ticks;
        var travel = (time - anchor.Time) * timescale * anchor.Speed;
        if (anchor.Direction == PlayDirection.Backward)
            return anchor.Ticks - travel;
        return anchor.Ticks + travel;
    }

    // The tick that the playhead shows. Backward shows the tick before the position,
    // so a backward run from the end of a frame shows that frame first.
    public static long ShownTicks(long ticks, PlayDirection direction)
    {
        if (direction == PlayDirection.Backward)
            return ticks - 1;
        return ticks;
    }
}
