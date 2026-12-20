// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

// TryDecodeParallel gives the same bytes as TryDecode. The builder stores even chunks with Snappy and odd chunks raw.
public class HapDecoderParallelTests
{
    private const int Size = 64;
    private const byte YCoCg = HapSectionType.TextureYCoCgBC3;

    private static HapFrameLayout HapQ => HapFrameLayout.For(HapType.HapQ, Size, Size);

    [Fact]
    public void TryDecodeParallel_ChunksFixture_GivesTheBytesOfTryDecode()
    {
        var sample = Fixtures.ReadFirstVideoSample("hapq-chunks4");

        Assert.Equal(HapDecodeError.None, HapDecoderComparison.AssertSameResult(sample, HapQ));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(16)]
    [InlineData(64)]
    public void TryDecodeParallel_ChunksWithoutOffsetTable_GivesTheBlocks(int chunkCount)
    {
        var blocks = HapFrameBuilder.Blocks(HapQ.TotalByteCount, chunkCount);
        var sample = HapFrameBuilder.Chunked(YCoCg, blocks, chunkCount);

        Assert.Equal(HapDecodeError.None, HapDecoderComparison.AssertSameResult(sample, HapQ));
        Assert.Equal(blocks, DecodeParallel(sample, HapQ));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(16)]
    [InlineData(64)]
    public void TryDecodeParallel_ChunksWithOffsetTable_GivesTheBlocks(int chunkCount)
    {
        var blocks = HapFrameBuilder.Blocks(HapQ.TotalByteCount, chunkCount + 100);
        var sample = HapFrameBuilder.ChunkedWithOffsets(YCoCg, blocks, chunkCount);

        Assert.Equal(HapDecodeError.None, HapDecoderComparison.AssertSameResult(sample, HapQ));
        Assert.Equal(blocks, DecodeParallel(sample, HapQ));
    }

    [Fact]
    public void TryDecodeParallel_HapQAlphaWithChunkedPlanes_GivesColorThenAlpha()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, Size, Size);
        var color = HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 21);
        var alpha = HapFrameBuilder.Blocks(layout.PlaneByteCount(1), 22);
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.ChunkedWithOffsets(HapSectionType.TextureBC4, alpha, 4),
            HapFrameBuilder.Chunked(YCoCg, color, 16));

        Assert.Equal(HapDecodeError.None, HapDecoderComparison.AssertSameResult(sample, layout));
        Assert.Equal([.. color, .. alpha], DecodeParallel(sample, layout));
    }

    [Theory]
    [InlineData(HapSectionForm.Plain)]
    [InlineData(HapSectionForm.Snappy)]
    [InlineData(HapSectionForm.InMultipleImages)]
    public void TryDecodeParallel_SectionWithoutChunks_GivesTheBlocks(HapSectionForm form)
    {
        var blocks = HapFrameBuilder.Blocks(HapQ.TotalByteCount, 23);
        var sample = Build(form, blocks);

        Assert.Equal(HapDecodeError.None, HapDecoderComparison.AssertSameResult(sample, HapQ));
        Assert.Equal(blocks, DecodeParallel(sample, HapQ));
    }

    private static byte[] Build(HapSectionForm form, byte[] blocks)
    {
        if (form == HapSectionForm.Plain)
            return HapFrameBuilder.Plain(YCoCg, blocks);
        if (form == HapSectionForm.Snappy)
            return HapFrameBuilder.Snappy(YCoCg, blocks);
        return HapFrameBuilder.MultipleImages(HapFrameBuilder.Snappy(YCoCg, blocks));
    }

    private static byte[] DecodeParallel(byte[] sample, HapFrameLayout layout)
    {
        var output = new byte[layout.TotalByteCount];
        Assert.True(HapDecoder.TryDecodeParallel(sample, layout, output, out var error), error.ToString());
        return output;
    }
}
