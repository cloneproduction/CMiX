// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The positions of the audio on the cycle of the play mode, in clip frames. ClipFrames is the clip length of the clock.
// Loop goes round the clip. PingPong goes round two clip lengths: the clip forward, then the clip backward, and the
// audio always goes forward on this cycle. Stop has no cycle: a cycle position is a clip position.
internal readonly record struct AudioCycle(AudioEdge Edge, long ClipFrames)
{
    public static AudioCycle Stop => new(AudioEdge.Stop, 0);

    // The length of the cycle in clip frames, 0 when there is no cycle.
    public double Length
    {
        get
        {
            if (ClipFrames <= 0)
                return 0;
            if (Edge == AudioEdge.Loop)
                return ClipFrames;
            if (Edge == AudioEdge.PingPong)
                return 2.0 * ClipFrames;
            return 0;
        }
    }

    public bool HasCycle => Length > 0;

    // The cycle position of a clip position. In PingPong, a negative velocity is on the backward half.
    public double PositionOf(double clipPosition, double velocity)
    {
        if (Edge == AudioEdge.PingPong && velocity < 0)
            return 2.0 * ClipFrames - 1 - clipPosition;
        return clipPosition;
    }

    // The speed on the cycle in clip frames per second.
    public double VelocityOf(double velocity)
    {
        if (Edge == AudioEdge.PingPong)
            return Math.Abs(velocity);
        return velocity;
    }

    // Puts a position into the cycle, from 0 to the length. With no cycle the position does not change.
    public double Wrap(double position)
    {
        var length = Length;
        if (length <= 0)
            return position;
        var wrapped = position % length;
        if (wrapped < 0)
            wrapped += length;
        if (wrapped >= length)
            wrapped -= length;
        return wrapped;
    }

    // The clip frame at a frame of the cycle. PingPong plays each edge frame twice at a turn.
    public long ClipFrameOf(long frame)
    {
        var length = (long)Length;
        if (length <= 0)
            return frame;
        var place = frame % length;
        if (place < 0)
            place += length;
        if (place < ClipFrames)
            return place;
        return length - 1 - place;
    }
}
