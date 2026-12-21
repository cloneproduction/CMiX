// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// The frame of a clip at a time of the shared clock. The caller gives the transport and the time at each update.
// The frame comes from the time only, so every peer with the same clock and transport shows the same frame.
// PingPong shows the first and the last frame twice at a turn: 0 1 ... N-1 N-1 ... 1 0 0 1 ...
// So the picture and the sound go round the same cycle of two clip lengths.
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
        // Before the changes: a change starts from the end, not from a position past it.
        EndAtTheEnd(last.PlayMode, time);
        ApplyTransport(transport, time);
        last = transport;
        // After the changes: a change that puts the playhead at the end tells the end in this update.
        EndAtTheEnd(transport.PlayMode, time);
        return PositionAt(transport.PlayMode, time);
    }

    // Takes the given anchor and gives its position. A playhead gets Update or PlayFrom, never both.
    public PlayheadPosition PlayFrom(PlayheadAnchor given, PlayMode mode, double time)
    {
        anchor = given;
        EndAtTheEnd(mode, time);
        return PositionAt(mode, time);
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

    // The folded media position at the time, in seconds, with the part of a tick: the place of the audio.
    // It samples the anchor of the last Update and changes nothing.
    public double MediaSecondsAt(PlayMode mode, double time)
    {
        var ticks = ClockExtrapolation.ExactTicksAt(anchor, time, timescale);
        return FoldedExactTicks(mode, ticks) / timescale;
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
            return FloorMod.Of(shown, TotalTicks);
        if (mode == PlayMode.PingPong)
            return PingPongTicks(shown);
        return Math.Clamp(shown, 0, TotalTicks - 1);
    }

    // As FoldedTicks, on the position itself: PingPong reflects at the total ticks.
    private double FoldedExactTicks(PlayMode mode, double ticks)
    {
        if (mode == PlayMode.Loop)
            return FloorMod.Of(ticks, TotalTicks);
        if (mode == PlayMode.PingPong)
        {
            var place = FloorMod.Of(ticks, 2.0 * TotalTicks);
            if (place < TotalTicks)
                return place;
            return 2.0 * TotalTicks - place;
        }
        return Math.Clamp(ticks, 0, TotalTicks);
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

    // The return leg is the whole clip backward, as the PingPong cycle of the audio.
    private bool IsOnTheReturnLeg(long shown)
    {
        return FloorMod.Of(shown, 2 * TotalTicks) >= TotalTicks;
    }

    private long PingPongTicks(long shown)
    {
        var place = FloorMod.Of(shown, 2 * TotalTicks);
        if (place < TotalTicks)
            return place;
        return 2 * TotalTicks - 1 - place;
    }
}
