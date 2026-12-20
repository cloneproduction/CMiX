// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;
using CMiX.Hap.Codec;

namespace CMiX.Hap.Tests.Support;

// Builds HAP samples in code, also for the types that ffmpeg cannot write: Hap Q Alpha, Hap R, Hap HDR, Alpha-Only.
// A chunked section compresses the chunks with an even index with Snappy and stores the others as they are.
internal static class HapFrameBuilder
{
    private const int ShortSizeLimit = 0x1000000;

    // Block bytes with a pattern that is not the same in two chunks.
    public static byte[] Blocks(int byteCount, int seed)
    {
        var blocks = new byte[byteCount];
        for (var index = 0; index < byteCount; index++)
            blocks[index] = (byte)((index * 7 + index / 64 + seed) % 251);
        return blocks;
    }

    public static byte[] Section(byte type, byte[] body)
    {
        if (body.Length == 0 || body.Length >= ShortSizeLimit)
            return SectionWithLongHeader(type, body);
        var header = new byte[] { (byte)body.Length, (byte)(body.Length >> 8), (byte)(body.Length >> 16), type };
        return [.. header, .. body];
    }

    public static byte[] SectionWithLongHeader(byte type, byte[] body)
    {
        var header = new byte[8];
        header[3] = type;
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), (uint)body.Length);
        return [.. header, .. body];
    }

    public static byte[] Plain(byte textureCode, byte[] blocks) =>
        Section(HapSectionType.Texture(HapSectionType.CompressorNone, textureCode), blocks);

    public static byte[] Snappy(byte textureCode, byte[] blocks) =>
        Section(HapSectionType.Texture(HapSectionType.CompressorSnappy, textureCode), Compress(blocks));

    // The chunks follow each other in the frame data, and there is no offset table.
    public static byte[] Chunked(byte textureCode, byte[] blocks, int chunkCount)
    {
        var chunks = Chunks(blocks, chunkCount);
        var data = Concat(chunks);
        var instructions = Instructions(chunks, []);
        return ChunkedSection(textureCode, instructions, data);
    }

    // The frame data holds the chunks in the reverse order, so only the offset table finds them.
    public static byte[] ChunkedWithOffsets(byte textureCode, byte[] blocks, int chunkCount)
    {
        var chunks = Chunks(blocks, chunkCount);
        var offsets = new int[chunks.Length];
        var position = 0;
        for (var index = chunks.Length - 1; index >= 0; index--)
        {
            offsets[index] = position;
            position += chunks[index].Length;
        }
        var data = Concat(chunks.Reverse().ToArray());
        var instructions = Instructions(chunks, offsets);
        return ChunkedSection(textureCode, instructions, data);
    }

    public static byte[] MultipleImages(params byte[][] sections) => Section(HapSectionType.MultipleImages, Concat(sections));

    // A chunked section with the decode instructions and the frame data as given.
    public static byte[] ChunkedSection(byte textureCode, byte[] instructions, byte[] data) =>
        Section(HapSectionType.Texture(HapSectionType.CompressorChunked, textureCode), [.. instructions, .. data]);

    // The decode instructions of chunks. An empty offsets array writes no offset table.
    public static byte[] Instructions(byte[][] chunks, int[] offsets)
    {
        var compressors = new byte[chunks.Length];
        var sizes = new byte[chunks.Length * 4];
        for (var index = 0; index < chunks.Length; index++)
        {
            compressors[index] = ChunkCompressor(index);
            BinaryPrimitives.WriteInt32LittleEndian(sizes.AsSpan(index * 4), chunks[index].Length);
        }
        var body = Concat([
            Section(HapSectionType.ChunkCompressorTable, compressors),
            Section(HapSectionType.ChunkSizeTable, sizes),
        ]);
        if (offsets.Length > 0)
            body = [.. body, .. Section(HapSectionType.ChunkOffsetTable, Integers(offsets))];
        return Section(HapSectionType.DecodeInstructions, body);
    }

    // The stored bytes of each chunk: Snappy for an even index, as they are for an odd index.
    public static byte[][] Chunks(byte[] blocks, int chunkCount)
    {
        var chunks = new byte[chunkCount][];
        var start = 0;
        for (var index = 0; index < chunkCount; index++)
        {
            var end = blocks.Length * (index + 1) / chunkCount;
            chunks[index] = blocks[start..end];
            if (ChunkCompressor(index) == HapSectionType.CompressorSnappy)
                chunks[index] = Compress(chunks[index]);
            start = end;
        }
        return chunks;
    }

    public static byte[] Integers(int[] values)
    {
        var bytes = new byte[values.Length * 4];
        for (var index = 0; index < values.Length; index++)
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(index * 4), values[index]);
        return bytes;
    }

    public static byte[] Concat(byte[][] parts) => parts.SelectMany(part => part).ToArray();

    private static byte ChunkCompressor(int index)
    {
        if (index % 2 == 0)
            return HapSectionType.CompressorSnappy;
        return HapSectionType.CompressorNone;
    }

    private static byte[] Compress(byte[] bytes) => global::Snappier.Snappy.CompressToArray(bytes);
}
