// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The frames that the reader holds, and the frames that the player looks at behind the playhead.
// The player samples the playhead at every half engine update, from now to UpdatesAhead updates later. The sample at
// the half update finds the frame of an update that comes early, so a jitter of the clock does not show a gap.
internal static class ReadAheadRules
{
    // The most frames that the window holds: one per sample of the UpdatesAhead updates.
    public const int WindowSize = 2 * UpdatesAhead + 1;

    public const int UpdatesAhead = 4;

    // A slow clip samples on until it holds this many frames, so the reader can read ahead on a slow disk.
    public const int MinFramesAhead = 4;

    // The most samples of one prediction. A clip that plays very slowly holds fewer frames.
    public const int MaxSamples = 64;

    // The player looks this many frames further behind the playhead for the last frame of a reader that is slower
    // than the clip.
    public const int LateFrames = 30;

    private const int MaxBehindCount = 256;

    private const double DefaultEngineFramesPerSecond = 60;

    // The time of a sample after the time of the update: half an engine update per sample.
    // An engine rate of 0 or less, or NaN, gives 60 frames per second.
    public static double SampleTimeOf(int sample, double engineFramesPerSecond)
    {
        var rate = engineFramesPerSecond;
        if (rate <= 0 || double.IsNaN(rate))
            rate = DefaultEngineFramesPerSecond;
        return sample / (2 * rate);
    }

    // True when the prediction needs the next sample: the window is not full, and the samples do not cover the
    // updates ahead yet or hold fewer than MinFramesAhead frames.
    public static bool NeedsSample(int sample, int frameCount)
    {
        if (sample >= MaxSamples || frameCount >= WindowSize)
            return false;
        return sample <= 2 * UpdatesAhead || frameCount < MinFramesAhead;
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
                previous = FloorMod.Of(previous, frameCount);
            if (previous < 0 || previous >= frameCount)
                break;
            behind[count] = previous;
            count++;
        }
        return count;
    }

    // The count of the frames that the player looks at behind the playhead: two steps and two frames, then LateFrames.
    public static int BehindCountOf(int step)
    {
        return (int)Math.Min(2L * step + 2, MaxBehindCount) + LateFrames;
    }

    // The frame buffers of a window: one per frame, one for the leased frame and one for the last decoded frame.
    public static int BufferCountOf(int windowSize) => windowSize + 2;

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
}
