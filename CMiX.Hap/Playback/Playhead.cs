// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// The frame of a clip at a time of the shared clock. The caller gives the transport and the time at each update.
// The frame comes from the time only, so every peer with the same clock and transport shows the same frame.
// PingPong shows the first and the last frame once at a turn: 0 1 2 ... N-1 N-2 ... 1 0 1 ...
internal sealed class Playhead
{
    private readonly TimeTable times;
    private readonly long timescale;
    private PlayheadAnchor anchor;
    private Transport last;

    public Playhead(TimeTable times, long timescale)
    {
        if (times.SampleCount == 0)
            throw new ArgumentException("The time table has no sample.", nameof(times));
        this.times = times;
        this.timescale = timescale;
        anchor = AnchorRules.Initial();
        last = new Transport();
    }

    public PlayheadAnchor Anchor => anchor;

    // Media ticks per second of the video track.
    public long Timescale => timescale;

    // The length of the clip in media ticks.
    public long TotalTicks => times.TotalTicks;

    public PlayheadPosition Update(Transport transport, double time)
    {
        EndAtTheEnd(last.PlayMode, time);
        ApplyTransport(transport, time);
        last = transport;
        EndAtTheEnd(transport.PlayMode, time);
        return PositionAt(transport.PlayMode, time);
    }

    // Writes the frames that the playhead shows at the next engine updates into frames, the nearest first, each once,
    // and gives their count. It samples the anchor of the last Update, as ReadAheadRules says, and changes nothing.
    // A paused or ended playhead gives its frame only. After the end in PlayOnceAndEject it gives no frame.
    public int FramesAhead(PlayMode mode, double time, double engineFramesPerSecond, Span<long> frames)
    {
        var count = 0;
        for (var sample = 0; count < frames.Length && ReadAheadRules.NeedsSample(sample, count); sample++)
        {
            var position = PositionAt(mode, time + ReadAheadRules.SampleTimeOf(sample, engineFramesPerSecond));
            if (!position.HasFrame)
                break;
            if (!frames[..count].Contains(position.Frame))
            {
                frames[count] = position.Frame;
                count++;
            }
            if (anchor.Ended || anchor.Speed == 0)
                break;
        }
        return count;
    }

    private long TicksAt(double time) => ClockExtrapolation.TicksAt(anchor, time, timescale);

    private void ApplyTransport(Transport transport, double updateTime)
    {
        var time = AnchorTime(transport, updateTime);
        if (transport.DoSeek)
        {
            anchor = AnchorRules.Seek(anchor, transport, time, times);
            return;
        }
        if (transport.Playing && !last.Playing)
        {
            if (anchor.Ended)
            {
                anchor = AnchorRules.Restart(anchor, transport, time, times);
                return;
            }
            anchor = AnchorRules.Play(anchor, transport, time, TicksAt(time));
        }
        if (!transport.Playing && last.Playing)
            anchor = AnchorRules.Pause(anchor, time, TicksAt(time));
        if (transport.PlayMode != last.PlayMode)
            anchor = AnchorRules.ChangePlayMode(anchor, transport, time, TicksInNewPlayMode(time));
        if (transport.Direction != last.Direction)
            anchor = AnchorRules.ChangeDirection(anchor, transport, time, TicksAt(time));
        if (transport.Speed != last.Speed)
            anchor = AnchorRules.ChangeSpeed(anchor, transport, time, TicksAt(time));
    }

    // A change anchors at its ChangeTime when the transport has one, else at the time of the update.
    private static double AnchorTime(Transport transport, double updateTime)
    {
        if (transport.ChangeTime is double changeTime)
            return changeTime;
        return updateTime;
    }

    // The position that shows, in any play mode, the tick that the last play mode shows now.
    private long TicksInNewPlayMode(double time)
    {
        var shown = FoldedTicks(last.PlayMode, TicksAt(time));
        if (anchor.Direction == PlayDirection.Backward)
            return shown + 1;
        return shown;
    }

    private void EndAtTheEnd(PlayMode mode, double time)
    {
        if (anchor.Ended || !AnchorRules.IsPlayOnce(mode))
            return;
        if (AnchorRules.IsAtOrPastTheEnd(TicksAt(time), anchor.Direction, TotalTicks))
            anchor = AnchorRules.End(anchor, time, TotalTicks);
    }

    private PlayheadPosition PositionAt(PlayMode mode, double time)
    {
        var ticks = TicksAt(time);
        var folded = FoldedTicks(mode, ticks);
        if (anchor.Ended && mode == PlayMode.PlayOnceAndEject)
            return new PlayheadPosition(PlayheadPosition.NoFrame, folded, 0, true);
        var frame = times.SampleAtTicks(folded);
        return new PlayheadPosition(frame, folded, AudioDirection(mode, ticks), anchor.Ended);
    }

    // Loop wraps, PingPong reflects, the two PlayOnce modes clamp to the clip.
    private long FoldedTicks(PlayMode mode, long ticks)
    {
        var shown = ClockExtrapolation.ShownTicks(ticks, anchor.Direction);
        if (mode == PlayMode.Loop)
            return FloorMod(shown, TotalTicks);
        if (mode == PlayMode.PingPong)
            return PingPongTicks(shown);
        return Math.Clamp(shown, 0, TotalTicks - 1);
    }

    private int AudioDirection(PlayMode mode, long ticks)
    {
        if (anchor.Ended || anchor.Speed == 0)
            return 0;
        var sign = 1;
        if (anchor.Direction == PlayDirection.Backward)
            sign = -1;
        if (mode == PlayMode.PingPong && IsOnTheReturnLeg(ClockExtrapolation.ShownTicks(ticks, anchor.Direction)))
            return -sign;
        return sign;
    }

    // The return leg goes from the frame before the last one down to the frame after the first one.
    private long ReturnLegTicks()
    {
        var first = times.DurationOfSample(0);
        var lastFrame = times.DurationOfSample(times.SampleCount - 1);
        return Math.Max(0, TotalTicks - lastFrame - first);
    }

    private bool IsOnTheReturnLeg(long shown)
    {
        return FloorMod(shown, TotalTicks + ReturnLegTicks()) >= TotalTicks;
    }

    private long PingPongTicks(long shown)
    {
        var place = FloorMod(shown, TotalTicks + ReturnLegTicks());
        if (place < TotalTicks)
            return place;
        var lastFrame = times.DurationOfSample(times.SampleCount - 1);
        return TotalTicks - lastFrame - 1 - (place - TotalTicks);
    }

    private static long FloorMod(long value, long divisor)
    {
        var remainder = value % divisor;
        if (remainder < 0)
            return remainder + divisor;
        return remainder;
    }
}
