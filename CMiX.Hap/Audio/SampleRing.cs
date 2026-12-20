// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The decoded audio of a clip around the play position, in blocks of BlockFrames frames.
// Block b holds the clip frames from b x BlockFrames, interleaved, stamped with the generation of the playhead anchor.
// One producer (the reader thread) writes and one consumer (the audio thread) copies. No lock, no allocation.
// A slot has a version: odd while the producer writes it. The consumer keeps a copy only when the version did not move.
internal sealed class SampleRing
{
    public const int DefaultBlockFrames = 1024;
    public const int MinBlockCount = 8;

    private const long NoBlock = -1;

    private readonly float[] samples;
    private readonly long[] slotBlocks;
    private readonly long[] slotGenerations;
    private readonly int[] slotFrameCounts;
    private readonly int[] slotVersions;

    public SampleRing(int channelCount, int blockFrames, int blockCount)
    {
        ChannelCount = channelCount;
        BlockFrames = blockFrames;
        BlockCount = blockCount;
        samples = new float[(long)blockFrames * channelCount * blockCount];
        slotBlocks = new long[blockCount];
        slotGenerations = new long[blockCount];
        slotFrameCounts = new int[blockCount];
        slotVersions = new int[blockCount];
        Array.Fill(slotBlocks, NoBlock);
    }

    public int ChannelCount { get; }

    public int BlockFrames { get; }

    public int BlockCount { get; }

    public int BlockSampleCount => BlockFrames * ChannelCount;

    // A ring that holds about one second of the clip audio.
    public static SampleRing ForOneSecond(int channelCount, double sampleRate)
    {
        var blocks = (int)Math.Ceiling(sampleRate / DefaultBlockFrames);
        return new SampleRing(channelCount, DefaultBlockFrames, Math.Max(MinBlockCount, blocks));
    }

    // Producer: true when a slot holds the block of this generation.
    public bool Holds(long block, long generation) => SlotOf(block, generation) >= 0;

    // Producer: writes frameCount interleaved frames of the block into a slot that holds no block of keep.
    // Gives false when every slot holds a block of keep.
    public bool Write(long block, long generation, ReadOnlySpan<float> frames, int frameCount, ReadOnlySpan<long> keep)
    {
        if (frameCount < 1 || frameCount > BlockFrames)
            throw new ArgumentOutOfRangeException(nameof(frameCount));
        var slot = FreeSlot(generation, keep);
        if (slot < 0)
            return false;
        Interlocked.Increment(ref slotVersions[slot]);
        slotBlocks[slot] = block;
        slotGenerations[slot] = generation;
        slotFrameCounts[slot] = frameCount;
        frames[..(frameCount * ChannelCount)].CopyTo(samples.AsSpan(slot * BlockSampleCount, BlockSampleCount));
        Interlocked.Increment(ref slotVersions[slot]);
        return true;
    }

    // Consumer: copies the frames of the block of this generation into destination and gives their count.
    // Gives false when no slot holds it, or when the producer writes the slot during the copy.
    public bool TryCopy(long block, long generation, Span<float> destination, out int frameCount)
    {
        frameCount = 0;
        for (var slot = 0; slot < BlockCount; slot++)
        {
            var version = Volatile.Read(ref slotVersions[slot]);
            if ((version & 1) != 0)
                continue;
            if (Volatile.Read(ref slotBlocks[slot]) != block || Volatile.Read(ref slotGenerations[slot]) != generation)
                continue;
            var count = Volatile.Read(ref slotFrameCounts[slot]);
            samples.AsSpan(slot * BlockSampleCount, count * ChannelCount).CopyTo(destination);
            Interlocked.MemoryBarrier();
            if (Volatile.Read(ref slotVersions[slot]) != version)
                return false;
            frameCount = count;
            return true;
        }
        return false;
    }

    private int SlotOf(long block, long generation)
    {
        for (var slot = 0; slot < BlockCount; slot++)
        {
            if (slotBlocks[slot] == block && slotGenerations[slot] == generation)
                return slot;
        }
        return -1;
    }

    // An empty slot first, then a slot of another generation, then a slot whose block is not in keep.
    private int FreeSlot(long generation, ReadOnlySpan<long> keep)
    {
        for (var slot = 0; slot < BlockCount; slot++)
        {
            if (slotBlocks[slot] == NoBlock)
                return slot;
        }
        for (var slot = 0; slot < BlockCount; slot++)
        {
            if (slotGenerations[slot] != generation)
                return slot;
        }
        for (var slot = 0; slot < BlockCount; slot++)
        {
            if (!keep.Contains(slotBlocks[slot]))
                return slot;
        }
        return -1;
    }
}
