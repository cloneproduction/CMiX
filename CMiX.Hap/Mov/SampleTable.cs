// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// Where each sample of a track is in the file, from the stsz, stsc and stco or co64 atoms.
// A track with one fixed sample size keeps no array per sample: the offsets come from the chunks.
// A PCM track has one sample per audio frame, so a run of samples inside one chunk is one byte range.
internal sealed class SampleTable
{
    private readonly int fixedSize;
    private readonly int[] sizes;
    private readonly long[] sampleOffsets;
    private readonly long[] chunkOffsets;
    private readonly ChunkRun[] runs;
    private readonly long[] runFirstSamples;

    private SampleTable(
        int fixedSize, int[] sizes, long[] sampleOffsets, long[] chunkOffsets, ChunkRun[] runs, long[] runFirstSamples,
        long sampleCount)
    {
        this.fixedSize = fixedSize;
        this.sizes = sizes;
        this.sampleOffsets = sampleOffsets;
        this.chunkOffsets = chunkOffsets;
        this.runs = runs;
        this.runFirstSamples = runFirstSamples;
        SampleCount = sampleCount;
    }

    public long SampleCount { get; }

    // The size of every sample, or 0 when the stsz atom holds one size per sample.
    public int FixedSampleSize => fixedSize;

    public int ChunkCount => chunkOffsets.Length;

    public static SampleTable Read(ReadOnlySpan<byte> stsz, ReadOnlySpan<byte> stsc, long[] chunkOffsets, long fileLength)
    {
        var sizeReader = new AtomBodyReader(stsz, "stsz");
        sizeReader.ReadVersionAndFlags();
        var fixedSize = SizeOrError(sizeReader.ReadUInt32());
        var sizes = Array.Empty<int>();
        long sampleCount;
        if (fixedSize == 0)
        {
            sizes = new int[sizeReader.ReadEntryCount(4)];
            for (var index = 0; index < sizes.Length; index++)
                sizes[index] = SizeOrError(sizeReader.ReadUInt32());
            sampleCount = sizes.Length;
        }
        else
        {
            sampleCount = sizeReader.ReadUInt32();
        }
        var runs = ChunkRun.Read(stsc, chunkOffsets.Length, sampleCount);
        var runFirstSamples = runs.Select(run => run.FirstSample).ToArray();
        var table = new SampleTable(
            fixedSize, sizes, new long[sizes.Length], chunkOffsets, runs, runFirstSamples, sampleCount);
        table.FillSampleOffsets();
        table.CheckInsideFile(fileLength);
        return table;
    }

    public static long[] ReadChunkOffsets32(ReadOnlySpan<byte> stco)
    {
        var reader = new AtomBodyReader(stco, "stco");
        reader.ReadVersionAndFlags();
        var offsets = new long[reader.ReadEntryCount(4)];
        for (var index = 0; index < offsets.Length; index++)
            offsets[index] = reader.ReadUInt32();
        return offsets;
    }

    public static long[] ReadChunkOffsets64(ReadOnlySpan<byte> co64)
    {
        var reader = new AtomBodyReader(co64, "co64");
        reader.ReadVersionAndFlags();
        var offsets = new long[reader.ReadEntryCount(8)];
        for (var index = 0; index < offsets.Length; index++)
            offsets[index] = OffsetOrError(reader.ReadUInt64());
        return offsets;
    }

    public long OffsetOf(long sample)
    {
        CheckRange(sample);
        if (fixedSize == 0)
            return sampleOffsets[sample];
        var chunk = ChunkOf(sample);
        return chunk.Offset + (sample - chunk.FirstSample) * fixedSize;
    }

    public int SizeOf(long sample)
    {
        CheckRange(sample);
        if (fixedSize == 0)
            return sizes[sample];
        return fixedSize;
    }

    public ByteRange RangeOf(long sample) => new(OffsetOf(sample), SizeOf(sample));

    // The bytes of count samples from first. The samples must be in one chunk.
    public ByteRange RangeOfRun(long first, int count)
    {
        var chunk = ChunkOf(first);
        if (count < 1 || first + count > chunk.FirstSample + chunk.SampleCount)
            throw new ArgumentOutOfRangeException(nameof(count), "The run must be inside one chunk.");
        var start = OffsetOf(first);
        var last = first + count - 1;
        return new ByteRange(start, OffsetOf(last) + SizeOf(last) - start);
    }

    public SampleChunk ChunkOf(long sample)
    {
        CheckRange(sample);
        var run = runs[SortedSearch.LastIndexAtOrBefore(runFirstSamples, sample)];
        var chunkInRun = (sample - run.FirstSample) / run.SamplesPerChunk;
        var firstSample = run.FirstSample + chunkInRun * run.SamplesPerChunk;
        var count = (int)Math.Min(run.SamplesPerChunk, SampleCount - firstSample);
        return new SampleChunk(chunkOffsets[run.FirstChunk + chunkInRun], firstSample, count);
    }

    // The chunks that hold the samples, in sample order.
    public IEnumerable<SampleChunk> Chunks()
    {
        long sample = 0;
        foreach (var run in runs)
        {
            for (var chunk = run.FirstChunk; chunk < run.EndChunk && sample < SampleCount; chunk++)
            {
                var count = (int)Math.Min(run.SamplesPerChunk, SampleCount - sample);
                yield return new SampleChunk(chunkOffsets[chunk], sample, count);
                sample += count;
            }
        }
    }

    private void FillSampleOffsets()
    {
        if (fixedSize != 0)
            return;
        foreach (var chunk in Chunks())
        {
            var offset = chunk.Offset;
            for (var sample = chunk.FirstSample; sample < chunk.FirstSample + chunk.SampleCount; sample++)
            {
                sampleOffsets[sample] = offset;
                offset += sizes[sample];
            }
        }
    }

    private void CheckInsideFile(long fileLength)
    {
        foreach (var chunk in Chunks())
        {
            var last = chunk.FirstSample + chunk.SampleCount - 1;
            if (OffsetOf(last) + SizeOf(last) > fileLength)
                throw new MovFormatException($"The sample {last} ends past the end of the file.");
        }
    }

    private void CheckRange(long sample)
    {
        if (sample < 0 || sample >= SampleCount)
            throw new ArgumentOutOfRangeException(nameof(sample));
    }

    private static int SizeOrError(uint size)
    {
        if (size > int.MaxValue)
            throw new MovFormatException("A sample size in the stsz atom is too large.");
        return (int)size;
    }

    private static long OffsetOrError(ulong offset)
    {
        if (offset > long.MaxValue)
            throw new MovFormatException("A chunk offset in the co64 atom is too large.");
        return (long)offset;
    }
}
