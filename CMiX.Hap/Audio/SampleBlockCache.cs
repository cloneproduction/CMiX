// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The copies of the last ring blocks that the audio thread read. A frame and its neighbours come from these copies,
// so the audio thread copies a block from the ring once, and a fade out can play a block of an old generation.
internal sealed class SampleBlockCache
{
    public const int EntryCount = 4;

    private const long NoBlock = -1;

    private readonly SampleRing ring;
    private readonly float[][] entries;
    private readonly long[] blocks;
    private readonly long[] generations;
    private readonly int[] frameCounts;
    private readonly long[] lastUses;
    private long uses;

    public SampleBlockCache(SampleRing ring)
    {
        this.ring = ring;
        entries = new float[EntryCount][];
        for (var entry = 0; entry < EntryCount; entry++)
            entries[entry] = new float[ring.BlockSampleCount];
        blocks = new long[EntryCount];
        generations = new long[EntryCount];
        frameCounts = new int[EntryCount];
        lastUses = new long[EntryCount];
        Array.Fill(blocks, NoBlock);
    }

    public int ChannelCount => ring.ChannelCount;

    public int BlockFrames => ring.BlockFrames;

    // The interleaved samples of one clip frame. Gives false when the ring does not hold its block of the generation.
    public bool TryGetFrame(long frame, long generation, out ReadOnlySpan<float> samples)
    {
        samples = default;
        if (frame < 0)
            return false;
        var block = frame / ring.BlockFrames;
        var entry = EntryOf(block, generation);
        if (entry < 0)
            entry = Load(block, generation);
        if (entry < 0)
            return false;
        var index = (int)(frame - block * ring.BlockFrames);
        if (index >= frameCounts[entry])
            return false;
        lastUses[entry] = ++uses;
        samples = entries[entry].AsSpan(index * ChannelCount, ChannelCount);
        return true;
    }

    private int EntryOf(long block, long generation)
    {
        for (var entry = 0; entry < EntryCount; entry++)
        {
            if (blocks[entry] == block && generations[entry] == generation)
                return entry;
        }
        return -1;
    }

    // Copies the block into the entry used least recently.
    private int Load(long block, long generation)
    {
        var oldest = 0;
        for (var entry = 1; entry < EntryCount; entry++)
        {
            if (lastUses[entry] < lastUses[oldest])
                oldest = entry;
        }
        blocks[oldest] = NoBlock;
        if (!ring.TryCopy(block, generation, entries[oldest], out var count))
            return -1;
        blocks[oldest] = block;
        generations[oldest] = generation;
        frameCounts[oldest] = count;
        return oldest;
    }
}
