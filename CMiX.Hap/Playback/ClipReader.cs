// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// Reads and decodes the wanted frames of a clip into its frame window, one frame per step, the nearest first.
// A frame that fails is skipped until it leaves the wanted frames or the generation changes.
internal sealed class ClipReader
{
    private readonly ClipFile file;
    private readonly SampleTable samples;
    private readonly HapFrameLayout layout;
    private readonly FramePool pool;
    private readonly FrameWindow window;
    private readonly int windowSize;
    private readonly List<long> failed;
    private long failedGeneration;

    public ClipReader(ClipFile file, SampleTable samples, HapFrameLayout layout, FramePool pool, FrameWindow window, int windowSize)
    {
        this.file = file;
        this.samples = samples;
        this.layout = layout;
        this.pool = pool;
        this.window = window;
        this.windowSize = windowSize;
        failed = new List<long>(windowSize);
    }

    // The reader of a clip with a window of windowSize frames and a pool of one more buffer for the leased frame.
    // The pool makes a buffer at its first use only, so a clip that needs fewer frames allocates fewer buffers.
    public static ClipReader Create(ClipFile file, SampleTable samples, HapFrameLayout layout, int windowSize)
    {
        var pool = new FramePool(layout.TotalByteCount, windowSize + 1, LargestSampleSize(samples));
        return new ClipReader(file, samples, layout, pool, new FrameWindow(pool), windowSize);
    }

    public FrameWindow Window => window;

    public FramePool Pool => pool;

    public long FrameCount => samples.SampleCount;

    public long DecodedCount { get; private set; }

    public int FailureCount { get; private set; }

    public FrameFailure? LastFailure { get; private set; }

    // The first frame that failed in the life of the reader. It does not change after that.
    public FrameFailure? FirstFailure { get; private set; }

    // Drops the frames that are not wanted, then reads and decodes the first wanted frame that the window does not hold.
    // Only the first windowSize frames count. Gives false when the window holds every wanted frame, so the caller can wait.
    public bool Step(ReadOnlySpan<long> frames, long generation)
    {
        var wantedFrames = frames[..Math.Min(frames.Length, windowSize)];
        window.Keep(wantedFrames, generation);
        KeepFailures(wantedFrames, generation);
        foreach (var next in wantedFrames)
        {
            if (next < 0 || next >= FrameCount)
                continue;
            if (window.Contains(next) || failed.Contains(next))
                continue;
            Read(next, generation);
            return true;
        }
        return false;
    }

    private void Read(long frame, long generation)
    {
        var range = samples.RangeOf(frame);
        var sample = pool.SampleBuffer;
        if (!file.TryRead(range, sample))
        {
            Fail(frame, HapDecodeError.Truncated);
            return;
        }
        var buffer = pool.Rent();
        if (!HapDecoder.TryDecodeParallel(sample.AsMemory(0, (int)range.Length), layout, buffer, out var error))
        {
            pool.Return(buffer);
            Fail(frame, error);
            return;
        }
        DecodedCount++;
        window.Add(new DecodedFrame(frame, generation, buffer, layout));
    }

    private void Fail(long frame, HapDecodeError error)
    {
        failed.Add(frame);
        FailureCount++;
        LastFailure = new FrameFailure(frame, error);
        FirstFailure ??= LastFailure;
    }

    // Forgets the failures of frames that are not wanted any more, and all of them at a new generation.
    private void KeepFailures(ReadOnlySpan<long> wantedFrames, long generation)
    {
        if (generation != failedGeneration)
        {
            failed.Clear();
            failedGeneration = generation;
            return;
        }
        for (var index = failed.Count - 1; index >= 0; index--)
        {
            if (!wantedFrames.Contains(failed[index]))
                failed.RemoveAt(index);
        }
    }

    private static int LargestSampleSize(SampleTable samples)
    {
        if (samples.FixedSampleSize > 0)
            return samples.FixedSampleSize;
        var largest = 0;
        for (long sample = 0; sample < samples.SampleCount; sample++)
            largest = Math.Max(largest, samples.SizeOf(sample));
        return largest;
    }
}
