// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// One entry of the stsc atom: the chunks from FirstChunk to EndChunk, each with SamplesPerChunk samples.
// FirstChunk counts from 0, and FirstSample is the first sample of the first chunk.
internal readonly record struct ChunkRun(long FirstChunk, long EndChunk, long FirstSample, int SamplesPerChunk)
{
    private const int EntrySize = 12;

    // Reads the stsc atom. The runs must hold at least sampleCount samples.
    public static ChunkRun[] Read(ReadOnlySpan<byte> stsc, int chunkCount, long sampleCount)
    {
        var reader = new AtomBodyReader(stsc, "stsc");
        reader.ReadVersionAndFlags();
        var count = reader.ReadEntryCount(EntrySize);
        var firstChunks = new long[count];
        var samplesPerChunk = new uint[count];
        for (var index = 0; index < count; index++)
        {
            firstChunks[index] = (long)reader.ReadUInt32() - 1;
            samplesPerChunk[index] = reader.ReadUInt32();
            reader.Skip(4);
        }
        var runs = new List<ChunkRun>();
        long firstSample = 0;
        for (var index = 0; index < count; index++)
        {
            var endChunk = EndChunkOf(firstChunks, index, chunkCount);
            if (firstChunks[index] < 0 || firstChunks[index] > endChunk)
                throw new MovFormatException("The stsc atom has a chunk number out of order or past the last chunk.");
            if (firstChunks[index] == endChunk)
                continue;
            if (samplesPerChunk[index] == 0 || samplesPerChunk[index] > int.MaxValue)
                throw new MovFormatException("The stsc atom has a chunk with no sample.");
            var run = new ChunkRun(firstChunks[index], endChunk, firstSample, (int)samplesPerChunk[index]);
            runs.Add(run);
            firstSample += (endChunk - run.FirstChunk) * run.SamplesPerChunk;
        }
        if (firstSample < sampleCount)
            throw new MovFormatException("The chunks hold fewer samples than the sample size table.");
        return runs.ToArray();
    }

    private static long EndChunkOf(long[] firstChunks, int index, int chunkCount)
    {
        if (index + 1 < firstChunks.Length)
            return firstChunks[index + 1];
        return chunkCount;
    }
}
