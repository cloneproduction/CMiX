// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The copies of the last ring blocks that the audio thread read. A frame and its neighbours come from these copies,
// so the audio thread copies a block from the ring once, and a fade out can play a block that the ring does not hold any more.
internal sealed class SampleBlockCache
{
    public const int EntryCount = 4;

    private readonly SampleRing ring;
    private readonly float[][] entries;
    private readonly long[] blocks;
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
        frameCounts = new int[EntryCount];
        lastUses = new long[EntryCount];
        Array.Fill(blocks, SampleRing.NoBlock);
    }

    public int ChannelCount => ring.ChannelCount;

    public int BlockFrames => ring.BlockFrames;

    // The interleaved samples of one clip frame. Gives false when the ring does not hold its block.
    public bool TryGetFrame(long frame, out ReadOnlySpan<float> samples)
    {
        samples = default;
        if (frame < 0)
            return false;
        var block = frame / ring.BlockFrames;
        var entry = Array.IndexOf(blocks, block);
        if (entry < 0)
            entry = Load(block);
        if (entry < 0)
            return false;
        var index = (int)(frame - block * ring.BlockFrames);
        if (index >= frameCounts[entry])
            return false;
        lastUses[entry] = ++uses;
        samples = entries[entry].AsSpan(index * ChannelCount, ChannelCount);
        return true;
    }

    // Copies the block into the entry used least recently.
    private int Load(long block)
    {
        var oldest = 0;
        for (var entry = 1; entry < EntryCount; entry++)
        {
            if (lastUses[entry] < lastUses[oldest])
                oldest = entry;
        }
        blocks[oldest] = SampleRing.NoBlock;
        if (!ring.TryCopy(block, entries[oldest], out var count))
            return -1;
        blocks[oldest] = block;
        frameCounts[oldest] = count;
        return oldest;
    }
}
