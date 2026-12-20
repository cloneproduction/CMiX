// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

public class HapChunkTableTests
{
    private const byte Code = HapSectionType.TextureBC1;

    [Fact]
    public void TryRead_NoOffsetTable_PutsTheChunksOneAfterTheOther()
    {
        var blocks = HapFrameBuilder.Blocks(2048, 1);
        var sample = HapFrameBuilder.Chunked(Code, blocks, 4);

        var table = Read(sample);

        Assert.Equal(4, table.Chunks.Count);
        Assert.Equal(2048, table.OutputSize);
        for (var index = 1; index < 4; index++)
        {
            var previous = table.Chunks[index - 1];
            Assert.Equal(previous.InputOffset + previous.InputSize, table.Chunks[index].InputOffset);
            Assert.Equal(previous.OutputOffset + previous.OutputSize, table.Chunks[index].OutputOffset);
        }
        Assert.Equal(HapSectionType.CompressorSnappy, table.Chunks[0].Compressor);
        Assert.Equal(HapSectionType.CompressorNone, table.Chunks[1].Compressor);
        Assert.Equal(512, table.Chunks[1].InputSize);
    }

    [Fact]
    public void TryRead_OffsetTable_TakesTheOffsetsFromTheTable()
    {
        var blocks = HapFrameBuilder.Blocks(2048, 2);
        var sample = HapFrameBuilder.ChunkedWithOffsets(Code, blocks, 3);

        var table = Read(sample);

        Assert.Equal(3, table.Chunks.Count);
        Assert.True(table.Chunks[2].InputOffset < table.Chunks[1].InputOffset);
        Assert.True(table.Chunks[1].InputOffset < table.Chunks[0].InputOffset);
        Assert.Equal(0, table.Chunks[0].OutputOffset);
        Assert.Equal(2048, table.OutputSize);
    }

    [Fact]
    public void TryRead_ChunkOffsetOutsideTheSection_GivesFalse()
    {
        var chunks = HapFrameBuilder.Chunks(HapFrameBuilder.Blocks(64, 3), 2);
        var instructions = HapFrameBuilder.Instructions(chunks, [0, 1000]);
        var sample = HapFrameBuilder.ChunkedSection(Code, instructions, HapFrameBuilder.Concat(chunks));

        Assert.False(TryRead(sample));
    }

    [Fact]
    public void TryRead_ChunkSizeLargerThanTheData_GivesFalse()
    {
        var chunks = HapFrameBuilder.Chunks(HapFrameBuilder.Blocks(64, 3), 2);
        var instructions = HapFrameBuilder.Instructions(chunks, []);
        var data = HapFrameBuilder.Concat(chunks);
        var sample = HapFrameBuilder.ChunkedSection(Code, instructions, data[..^1]);

        Assert.False(TryRead(sample));
    }

    [Fact]
    public void TryRead_SizeTableWithAnotherCount_GivesFalse()
    {
        var body = HapFrameBuilder.Concat([
            HapFrameBuilder.Section(HapSectionType.ChunkCompressorTable, [HapSectionType.CompressorNone, HapSectionType.CompressorNone]),
            HapFrameBuilder.Section(HapSectionType.ChunkSizeTable, HapFrameBuilder.Integers([4])),
        ]);
        var instructions = HapFrameBuilder.Section(HapSectionType.DecodeInstructions, body);

        Assert.False(TryRead(HapFrameBuilder.ChunkedSection(Code, instructions, new byte[8])));
    }

    [Fact]
    public void TryRead_NoSizeTable_GivesFalse()
    {
        var body = HapFrameBuilder.Section(HapSectionType.ChunkCompressorTable, [HapSectionType.CompressorNone]);
        var instructions = HapFrameBuilder.Section(HapSectionType.DecodeInstructions, body);

        Assert.False(TryRead(HapFrameBuilder.ChunkedSection(Code, instructions, new byte[4])));
    }

    [Fact]
    public void TryRead_UnknownChunkCompressor_GivesFalse()
    {
        var body = HapFrameBuilder.Concat([
            HapFrameBuilder.Section(HapSectionType.ChunkCompressorTable, [0x0C]),
            HapFrameBuilder.Section(HapSectionType.ChunkSizeTable, HapFrameBuilder.Integers([4])),
        ]);
        var instructions = HapFrameBuilder.Section(HapSectionType.DecodeInstructions, body);

        Assert.False(TryRead(HapFrameBuilder.ChunkedSection(Code, instructions, new byte[4])));
    }

    [Fact]
    public void TryRead_NoDecodeInstructions_GivesFalse()
    {
        var sample = HapFrameBuilder.ChunkedSection(Code, HapFrameBuilder.Section(0x05, [1, 2]), new byte[4]);

        Assert.False(TryRead(sample));
    }

    [Fact]
    public void TryRead_UnknownSectionInTheInstructions_SkipsIt()
    {
        var blocks = new byte[] { 1, 2, 3, 4 };
        var body = HapFrameBuilder.Concat([
            HapFrameBuilder.Section(0x07, [9, 9]),
            HapFrameBuilder.Section(HapSectionType.ChunkCompressorTable, [HapSectionType.CompressorNone]),
            HapFrameBuilder.Section(HapSectionType.ChunkSizeTable, HapFrameBuilder.Integers([4])),
        ]);
        var instructions = HapFrameBuilder.Section(HapSectionType.DecodeInstructions, body);

        var table = Read(HapFrameBuilder.ChunkedSection(Code, instructions, blocks));

        Assert.Equal(4, table.OutputSize);
    }

    private static HapChunkTable Read(byte[] sample)
    {
        Assert.True(HapSection.TryRead(sample, 0, out var section));
        Assert.True(HapChunkTable.TryRead(sample, section, out var table));
        return table;
    }

    private static bool TryRead(byte[] sample)
    {
        Assert.True(HapSection.TryRead(sample, 0, out var section));
        return HapChunkTable.TryRead(sample, section, out _);
    }
}
