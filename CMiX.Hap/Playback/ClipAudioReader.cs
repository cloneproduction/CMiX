// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// Reads and decodes the PCM audio of a clip into its sample ring, one block per step, on the reader thread.
// The wanted blocks go from the audio position in the play direction, and a quarter of the ring behind it.
// Loop wraps at the end of the clip. The other play modes stop at the ends: the blocks behind hold a PingPong turn.
// A block that fails is skipped until it leaves the wanted blocks or the generation changes.
internal sealed class ClipAudioReader
{
    private readonly ClipFile file;
    private readonly SampleTable samples;
    private readonly PcmFormat format;
    private readonly SampleRing ring;
    private readonly byte[] bytes;
    private readonly float[] decoded;
    private readonly long[] wanted;
    private readonly List<long> failed;
    private long failedGeneration;

    public ClipAudioReader(ClipFile file, SampleTable samples, PcmFormat format, SampleRing ring)
    {
        this.file = file;
        this.samples = samples;
        this.format = format;
        this.ring = ring;
        bytes = new byte[ring.BlockFrames * format.BytesPerFrame];
        decoded = new float[ring.BlockSampleCount];
        wanted = new long[AheadBlocks + BehindBlocks + 1];
        failed = new List<long>(wanted.Length);
    }

    public SampleRing Ring => ring;

    public long FrameCount => samples.SampleCount;

    public int FailureCount { get; private set; }

    public AudioFailure? LastFailure { get; private set; }

    private int AheadBlocks => ring.BlockCount * 5 / 8;

    private int BehindBlocks => ring.BlockCount / 4;

    private long BlockTotal => (FrameCount + ring.BlockFrames - 1) / ring.BlockFrames;

    // Reads the first wanted block that the ring does not hold. Gives false when the ring holds every wanted block.
    public bool Step(long frame, int direction, PlayMode mode, long generation)
    {
        if (FrameCount == 0)
            return false;
        var count = WantedBlocks(frame, direction, mode);
        var wantedBlocks = wanted.AsSpan(0, count);
        KeepFailures(wantedBlocks, generation);
        foreach (var block in wantedBlocks)
        {
            if (ring.Holds(block, generation) || failed.Contains(block))
                continue;
            Read(block, generation, wantedBlocks);
            return true;
        }
        return false;
    }

    private int WantedBlocks(long frame, int direction, PlayMode mode)
    {
        var center = Math.Clamp(frame, 0, FrameCount - 1) / ring.BlockFrames;
        var sign = 1;
        if (direction < 0)
            sign = -1;
        var count = 0;
        for (var index = 0; index <= AheadBlocks; index++)
            count = Add(center + sign * index, mode, count);
        for (var index = 1; index <= BehindBlocks; index++)
            count = Add(center - sign * index, mode, count);
        return count;
    }

    private int Add(long block, PlayMode mode, int count)
    {
        if (mode == PlayMode.Loop)
            block = ((block % BlockTotal) + BlockTotal) % BlockTotal;
        if (block < 0 || block >= BlockTotal || wanted.AsSpan(0, count).Contains(block))
            return count;
        wanted[count] = block;
        return count + 1;
    }

    // The frames of a block can lie in several chunks: each run inside one chunk is one read.
    private void Read(long block, long generation, ReadOnlySpan<long> keep)
    {
        var first = block * ring.BlockFrames;
        var count = (int)Math.Min(ring.BlockFrames, FrameCount - first);
        var done = 0;
        while (done < count)
        {
            var chunk = samples.ChunkOf(first + done);
            var run = (int)Math.Min(count - done, chunk.FirstSample + chunk.SampleCount - (first + done));
            var range = format.RangeOfFrames(samples, first + done, run);
            if (!file.TryRead(range, bytes))
            {
                Fail(block, first, count);
                return;
            }
            PcmDecoder.Decode(format, bytes.AsSpan(0, (int)range.Length), decoded.AsSpan(done * format.ChannelCount));
            done += run;
        }
        ring.Write(block, generation, decoded, count, keep);
    }

    private void Fail(long block, long first, int count)
    {
        failed.Add(block);
        FailureCount++;
        LastFailure = new AudioFailure(first, count);
    }

    // Forgets the failures of blocks that are not wanted any more, and all of them at a new generation.
    private void KeepFailures(ReadOnlySpan<long> wantedBlocks, long generation)
    {
        if (generation != failedGeneration)
        {
            failed.Clear();
            failedGeneration = generation;
            return;
        }
        for (var index = failed.Count - 1; index >= 0; index--)
        {
            if (!wantedBlocks.Contains(failed[index]))
                failed.RemoveAt(index);
        }
    }
}
