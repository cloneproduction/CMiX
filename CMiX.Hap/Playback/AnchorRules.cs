// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// The rules that take a new anchor of the playhead.
// Play, Pause and a change of Speed, Direction or PlayMode keep the shown frame: no jump.
// A seek and a restart jump, and they increment the generation.
internal static class AnchorRules
{
    public static PlayheadAnchor Initial()
    {
        return new PlayheadAnchor(0, 0, 0, PlayDirection.Forward, 0, false);
    }

    // The speed of the anchor: 0 while paused.
    public static double SpeedOf(Transport transport)
    {
        if (transport.Playing)
            return transport.Speed;
        return 0;
    }

    public static bool IsPlayOnce(PlayMode mode)
    {
        return mode == PlayMode.PlayOnceAndEject || mode == PlayMode.PlayOnceAndHold;
    }

    // Forward ends at the total ticks. Backward ends at tick 0.
    public static bool IsAtOrPastTheEnd(long ticks, PlayDirection direction, long totalTicks)
    {
        if (direction == PlayDirection.Backward)
            return ticks <= 0;
        return ticks >= totalTicks;
    }

    public static PlayheadAnchor Play(PlayheadAnchor anchor, Transport transport, double time, long ticks)
    {
        return TakeSpeed(anchor, transport, time, ticks);
    }

    // The position freezes. An ended anchor stays ended.
    public static PlayheadAnchor Pause(PlayheadAnchor anchor, double time, long ticks)
    {
        return anchor with { Time = time, Ticks = ticks, Speed = 0 };
    }

    // An ended anchor stays ended.
    public static PlayheadAnchor ChangeSpeed(PlayheadAnchor anchor, Transport transport, double time, long ticks)
    {
        return TakeSpeed(anchor, transport, time, ticks);
    }

    // The playhead runs back from where it is, also from the end.
    public static PlayheadAnchor ChangeDirection(PlayheadAnchor anchor, Transport transport, double time, long ticks)
    {
        return anchor with
        {
            Time = time,
            Ticks = ticks,
            Direction = transport.Direction,
            Speed = SpeedOf(transport),
            Ended = false,
        };
    }

    // Ticks is the position that shows the same tick in the new play mode.
    public static PlayheadAnchor ChangePlayMode(PlayheadAnchor anchor, Transport transport, double time, long ticks)
    {
        return TakeSpeed(anchor, transport, time, ticks) with { Ended = false };
    }

    // The anchor holds at the end of its direction: the total ticks forward, tick 0 backward.
    public static PlayheadAnchor End(PlayheadAnchor anchor, double time, long totalTicks)
    {
        var ticks = totalTicks;
        if (anchor.Direction == PlayDirection.Backward)
            ticks = 0;
        return anchor with { Time = time, Ticks = ticks, Ended = true };
    }

    // Forward shows the seek frame from its start. Backward shows it from its end.
    public static PlayheadAnchor Seek(PlayheadAnchor anchor, Transport transport, double time, TimeTable times)
    {
        var frame = Math.Clamp(transport.SeekFrame, 0, times.SampleCount - 1);
        var ticks = times.TicksOfSample(frame);
        if (transport.Direction == PlayDirection.Backward)
            ticks = times.TicksOfSample(frame + 1);
        return Jump(anchor, transport, time, ticks);
    }

    // A play after the end starts again: from the first frame forward, from the last frame backward.
    public static PlayheadAnchor Restart(PlayheadAnchor anchor, Transport transport, double time, TimeTable times)
    {
        long ticks = 0;
        if (transport.Direction == PlayDirection.Backward)
            ticks = times.TotalTicks;
        return Jump(anchor, transport, time, ticks);
    }

    // The anchor at the position of this time, with the speed of the transport.
    private static PlayheadAnchor TakeSpeed(PlayheadAnchor anchor, Transport transport, double time, long ticks)
    {
        return anchor with { Time = time, Ticks = ticks, Speed = SpeedOf(transport) };
    }

    private static PlayheadAnchor Jump(PlayheadAnchor anchor, Transport transport, double time, long ticks)
    {
        return new PlayheadAnchor(anchor.Generation + 1, time, ticks, transport.Direction, SpeedOf(transport), false);
    }
}
