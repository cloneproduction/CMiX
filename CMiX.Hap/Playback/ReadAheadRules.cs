// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The frames that the reader holds: the wanted frame first, then the next frames in play order.
// Loop wraps, PingPong turns at the first and the last frame, the two PlayOnce modes stop at the end.
internal static class ReadAheadRules
{
    public const int DefaultWindowSize = 4;

    private const int MaxBehindCount = 256;

    // Writes the frames into wanted and gives their count. A frame comes once only, so the count can be smaller
    // than the length of wanted: a clip shorter than the window, a PlayOnce end, or a step that comes back to a frame.
    // Direction is the sign of the play order: 1, -1, or 0 for no motion. Step is the frame count between two frames.
    public static int WantedFrames(long frame, int direction, int step, PlayMode mode, long frameCount, Span<long> wanted)
    {
        if (frame < 0 || frame >= frameCount || wanted.Length == 0)
            return 0;
        wanted[0] = frame;
        if (direction == 0 || step <= 0)
            return 1;
        var count = 1;
        // A PingPong turn comes back over held frames, so the search goes up to twice the window.
        for (var index = 1; index < 2 * wanted.Length && count < wanted.Length; index++)
        {
            var next = FrameAfter(frame, direction, (long)step * index, mode, frameCount);
            if (next < 0)
                break;
            if (wanted[..count].Contains(next))
                continue;
            wanted[count] = next;
            count++;
        }
        return count;
    }

    // Writes the frame, then the frames before it in play order, into behind, and gives their count.
    // Loop wraps. PingPong and the two PlayOnce modes stop at the first and the last frame.
    // Direction is the sign of the play order at the frame: 1, -1, or 0 for no motion, which gives the frame only.
    public static int FramesBehind(long frame, int direction, PlayMode mode, long frameCount, Span<long> behind)
    {
        if (frame < 0 || frame >= frameCount || behind.Length == 0)
            return 0;
        behind[0] = frame;
        if (direction == 0)
            return 1;
        var count = 1;
        while (count < behind.Length && count < frameCount)
        {
            var previous = frame - Math.Sign(direction) * count;
            if (mode == PlayMode.Loop)
                previous = FloorMod(previous, frameCount);
            if (previous < 0 || previous >= frameCount)
                break;
            behind[count] = previous;
            count++;
        }
        return count;
    }

    // The count of the frames that the player looks at behind the playhead: two steps and two frames.
    public static int BehindCountOf(int step)
    {
        return (int)Math.Min(2L * step + 2, MaxBehindCount);
    }

    // The frame count between two frames that the engine shows: the speed times the clip frames per engine frame,
    // rounded, at least 1. An engine rate of 0 or less gives 1.
    public static int StepOf(double speed, double clipFramesPerSecond, double engineFramesPerSecond)
    {
        if (engineFramesPerSecond <= 0 || double.IsNaN(engineFramesPerSecond))
            return 1;
        var step = Math.Round(speed * clipFramesPerSecond / engineFramesPerSecond);
        if (double.IsNaN(step) || step < 1)
            return 1;
        return (int)Math.Min(step, int.MaxValue);
    }

    // Gives -1 when a PlayOnce mode reaches the end before the distance.
    private static long FrameAfter(long frame, int direction, long distance, PlayMode mode, long frameCount)
    {
        if (mode == PlayMode.Loop)
            return FloorMod(frame + Math.Sign(direction) * distance, frameCount);
        if (mode == PlayMode.PingPong)
            return PingPongFrame(frame, direction, distance, frameCount);
        var next = frame + Math.Sign(direction) * distance;
        if (next < 0 || next >= frameCount)
            return -1;
        return next;
    }

    // PingPong shows the first and the last frame once at a turn: 0 1 ... N-1 N-2 ... 1 0 1.
    // A place on the cycle of 2 (N - 1) gives the frame: the first half goes up, the second half goes down.
    private static long PingPongFrame(long frame, int direction, long distance, long frameCount)
    {
        if (frameCount == 1)
            return 0;
        var cycle = 2 * (frameCount - 1);
        var place = frame;
        if (direction < 0)
            place = cycle - frame;
        var folded = FloorMod(place + distance, cycle);
        if (folded < frameCount)
            return folded;
        return cycle - folded;
    }

    private static long FloorMod(long value, long divisor)
    {
        var remainder = value % divisor;
        if (remainder < 0)
            return remainder + divisor;
        return remainder;
    }
}
