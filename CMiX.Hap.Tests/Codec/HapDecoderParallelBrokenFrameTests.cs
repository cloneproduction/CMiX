// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

// A broken chunked frame gives the same false and the same error with TryDecodeParallel as with TryDecode.
public class HapDecoderParallelBrokenFrameTests
{
    private const int Size = 64;
    private const byte YCoCg = HapSectionType.TextureYCoCgBC3;

    private static HapFrameLayout HapQ => HapFrameLayout.For(HapType.HapQ, Size, Size);

    private static byte[] Blocks => HapFrameBuilder.Blocks(HapQ.TotalByteCount, 31);

    [Fact]
    public void TryDecodeParallel_ChunkOffsetOutside_GivesBadChunkTable()
    {
        var chunks = HapFrameBuilder.Chunks(Blocks, 4);
        var instructions = HapFrameBuilder.Instructions(chunks, [0, 100000, 0, 0]);
        var sample = HapFrameBuilder.ChunkedSection(YCoCg, instructions, HapFrameBuilder.Concat(chunks));

        Assert.Equal(HapDecodeError.BadChunkTable, HapDecoderComparison.AssertSameResult(sample, HapQ));
    }

    [Fact]
    public void TryDecodeParallel_ChunksOfTheWrongPlaneSize_GivesWrongPlaneSize()
    {
        var sample = HapFrameBuilder.Chunked(YCoCg, HapFrameBuilder.Blocks(HapQ.TotalByteCount - 16, 32), 8);

        Assert.Equal(HapDecodeError.WrongPlaneSize, HapDecoderComparison.AssertSameResult(sample, HapQ));
    }

    [Fact]
    public void TryDecodeParallel_OutputSmallerThanTheFrame_GivesOutputTooSmall()
    {
        var output = new byte[HapQ.TotalByteCount - 1];

        Assert.False(HapDecoder.TryDecodeParallel(HapFrameBuilder.Chunked(YCoCg, Blocks, 4), HapQ, output, out var error));
        Assert.Equal(HapDecodeError.OutputTooSmall, error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(14)]
    public void TryDecodeParallel_OneBadSnappyChunk_GivesBadSnappyData(int badChunk)
    {
        var sample = WithBadChunks(16, badChunk);

        Assert.Equal(HapDecodeError.BadSnappyData, HapDecoderComparison.AssertSameResult(sample, HapQ));
    }

    [Fact]
    public void TryDecodeParallel_SeveralBadSnappyChunks_GivesBadSnappyData()
    {
        var sample = WithBadChunks(64, 2, 30, 62);

        Assert.Equal(HapDecodeError.BadSnappyData, HapDecoderComparison.AssertSameResult(sample, HapQ));
    }

    [Fact]
    public void TryDecodeParallel_HapQAlphaWithABadChunkInTheSecondImage_GivesBadSnappyData()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, Size, Size);
        var color = HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 33);
        var alpha = HapFrameBuilder.Chunks(HapFrameBuilder.Blocks(layout.PlaneByteCount(1), 34), 4);
        alpha[2] = alpha[2][..^4];
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.Chunked(YCoCg, color, 8),
            HapFrameBuilder.ChunkedSection(HapSectionType.TextureBC4, HapFrameBuilder.Instructions(alpha, []), HapFrameBuilder.Concat(alpha)));

        Assert.Equal(HapDecodeError.BadSnappyData, HapDecoderComparison.AssertSameResult(sample, layout));
    }

    [Theory]
    [InlineData(4, HapSectionForm.Chunked)]
    [InlineData(16, HapSectionForm.ChunkedWithOffsets)]
    public void TryDecodeParallel_RandomBytesChanged_GivesTheResultOfTryDecode(int chunkCount, HapSectionForm form)
    {
        var random = new Random(chunkCount);
        var original = Build(chunkCount, form);
        for (var round = 0; round < 100; round++)
        {
            var sample = (byte[])original.Clone();
            for (var change = 0; change < 3; change++)
                sample[random.Next(sample.Length)] = (byte)random.Next(256);
            HapDecoderComparison.AssertSameResult(sample, HapQ);
        }
    }

    private static byte[] Build(int chunkCount, HapSectionForm form)
    {
        if (form == HapSectionForm.ChunkedWithOffsets)
            return HapFrameBuilder.ChunkedWithOffsets(YCoCg, Blocks, chunkCount);
        return HapFrameBuilder.Chunked(YCoCg, Blocks, chunkCount);
    }

    // Cuts the end of each named chunk. The chunks with an even index are Snappy chunks.
    private static byte[] WithBadChunks(int chunkCount, params int[] badChunks)
    {
        var chunks = HapFrameBuilder.Chunks(Blocks, chunkCount);
        foreach (var index in badChunks)
            chunks[index] = chunks[index][..^4];
        var instructions = HapFrameBuilder.Instructions(chunks, []);
        return HapFrameBuilder.ChunkedSection(YCoCg, instructions, HapFrameBuilder.Concat(chunks));
    }
}
