// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace CMiX.Hap.Codec;

// The decode instructions of a chunked section: where each chunk is in the sample and where it goes in the plane.
// The body of a chunked section starts with the decode instructions. The frame data follows them.
// An offset of the offset table counts from the start of the frame data.
// Without an offset table, the chunks follow each other in the frame data.
internal sealed class HapChunkTable
{
    private const int EntrySize = 4;

    private readonly HapChunk[] chunks;

    private HapChunkTable(HapChunk[] chunks, int outputSize)
    {
        this.chunks = chunks;
        OutputSize = outputSize;
    }

    public IReadOnlyList<HapChunk> Chunks => chunks;

    public int OutputSize { get; }

    // Decodes the chunks on as many threads as the options allow, and waits for all of them.
    // The first bad chunk in chunk order gives the result: false, or the exception that its decode threw.
    public bool TryDecodeChunks(ReadOnlyMemory<byte> sample, Memory<byte> plane, ParallelOptions options)
    {
        var gate = new object();
        Exception? failure = null;
        long failureIndex = long.MaxValue;
        var result = Parallel.For(0, chunks.Length, options, (index, state) =>
        {
            try
            {
                if (chunks[index].TryDecode(sample.Span, plane.Span))
                    return;
            }
            catch (Exception exception)
            {
                lock (gate)
                {
                    if (index < failureIndex)
                    {
                        failureIndex = index;
                        failure = exception;
                    }
                }
            }
            state.Break();
        });
        if (result.LowestBreakIteration is not long first)
            return true;
        if (first == failureIndex && failure != null)
            ExceptionDispatchInfo.Capture(failure).Throw();
        return false;
    }

    // Reads the decode instructions of section, a chunked section of sample. Every chunk must be inside the section.
    public static bool TryRead(ReadOnlySpan<byte> sample, HapSection section, [NotNullWhen(true)] out HapChunkTable? table)
    {
        table = null;
        var body = sample[..section.End];
        if (!HapSection.TryRead(body, section.BodyOffset, out var instructions))
            return false;
        if (instructions.Type != HapSectionType.DecodeInstructions)
            return false;
        var tables = new Tables();
        if (!tables.TryRead(body[..instructions.End], instructions))
            return false;
        if (!tables.HaveOneEntryPerChunk())
            return false;
        return TryReadChunks(body, tables, instructions.End, out table);
    }

    private static bool TryReadChunks(ReadOnlySpan<byte> body, Tables tables, int dataStart, [NotNullWhen(true)] out HapChunkTable? table)
    {
        table = null;
        var count = tables.Compressors.Length;
        var chunks = new HapChunk[count];
        long next = dataStart;
        long output = 0;
        for (var index = 0; index < count; index++)
        {
            long size = BinaryPrimitives.ReadUInt32LittleEndian(tables.Sizes.Slice(index * EntrySize));
            var offset = next;
            if (tables.HasOffsets)
                offset = dataStart + (long)BinaryPrimitives.ReadUInt32LittleEndian(tables.Offsets.Slice(index * EntrySize));
            if (offset + size > body.Length)
                return false;
            var input = body.Slice((int)offset, (int)size);
            if (!TryGetOutputSize(tables.Compressors[index], input, out var outputSize))
                return false;
            if (output + outputSize > int.MaxValue)
                return false;
            chunks[index] = new HapChunk(tables.Compressors[index], (int)offset, (int)size, (int)output, outputSize);
            next = offset + size;
            output += outputSize;
        }
        table = new HapChunkTable(chunks, (int)output);
        return true;
    }

    private static bool TryGetOutputSize(byte compressor, ReadOnlySpan<byte> input, out int outputSize)
    {
        outputSize = 0;
        if (compressor == HapSectionType.CompressorNone)
        {
            outputSize = input.Length;
            return true;
        }
        if (compressor == HapSectionType.CompressorSnappy)
            return SnappyBlock.TryGetLength(input, out outputSize);
        return false;
    }

    // The three tables of the decode instructions. A section of another type is skipped, as the HAP draft asks.
    private ref struct Tables
    {
        public ReadOnlySpan<byte> Compressors;
        public ReadOnlySpan<byte> Sizes;
        public ReadOnlySpan<byte> Offsets;
        public bool HasCompressors;
        public bool HasSizes;
        public bool HasOffsets;

        public bool TryRead(ReadOnlySpan<byte> data, HapSection instructions)
        {
            var position = instructions.BodyOffset;
            while (position < instructions.End)
            {
                if (!HapSection.TryRead(data, position, out var child))
                    return false;
                Keep(data, child);
                position = child.End;
            }
            return true;
        }

        public readonly bool HaveOneEntryPerChunk()
        {
            if (!HasCompressors || !HasSizes || Compressors.IsEmpty)
                return false;
            var length = Compressors.Length * EntrySize;
            if (Sizes.Length != length)
                return false;
            if (HasOffsets && Offsets.Length != length)
                return false;
            return true;
        }

        private void Keep(ReadOnlySpan<byte> data, HapSection child)
        {
            if (child.Type == HapSectionType.ChunkCompressorTable)
            {
                Compressors = child.BodyOf(data);
                HasCompressors = true;
            }
            else if (child.Type == HapSectionType.ChunkSizeTable)
            {
                Sizes = child.BodyOf(data);
                HasSizes = true;
            }
            else if (child.Type == HapSectionType.ChunkOffsetTable)
            {
                Offsets = child.BodyOf(data);
                HasOffsets = true;
            }
        }
    }
}
