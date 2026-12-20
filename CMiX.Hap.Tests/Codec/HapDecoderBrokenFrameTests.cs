// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

// A broken sample gives false and the reason, never an exception, and no write outside the frame.
public class HapDecoderBrokenFrameTests
{
    private const int Size = 16;
    private const int Guard = 64;
    private const byte Bc1 = HapSectionType.TextureBC1;

    private static HapFrameLayout Hap => HapFrameLayout.For(HapType.Hap, Size, Size);

    private static byte[] HapBlocks => HapFrameBuilder.Blocks(Hap.TotalByteCount, 3);

    [Fact]
    public void TryDecode_EmptySample_GivesTruncated()
    {
        Assert.Equal(HapDecodeError.Truncated, Decode([], Hap));
    }

    [Fact]
    public void TryDecode_TruncatedHeader_GivesTruncated()
    {
        Assert.Equal(HapDecodeError.Truncated, Decode([0, 0, 0, 0xAB, 0x10], Hap));
    }

    [Fact]
    public void TryDecode_SizeLargerThanTheData_GivesTruncated()
    {
        var sample = HapFrameBuilder.Plain(Bc1, HapBlocks);

        Assert.Equal(HapDecodeError.Truncated, Decode(sample[..^1], Hap));
    }

    [Fact]
    public void TryDecode_ChunkOffsetOutside_GivesBadChunkTable()
    {
        var chunks = HapFrameBuilder.Chunks(HapBlocks, 2);
        var instructions = HapFrameBuilder.Instructions(chunks, [0, 100000]);
        var sample = HapFrameBuilder.ChunkedSection(Bc1, instructions, HapFrameBuilder.Concat(chunks));

        Assert.Equal(HapDecodeError.BadChunkTable, Decode(sample, Hap));
    }

    [Theory]
    [InlineData(HapSectionType.CompressorNone)]
    [InlineData(HapSectionType.CompressorSnappy)]
    [InlineData(HapSectionType.CompressorChunked)]
    public void TryDecode_PlaneOfTheWrongSize_GivesWrongPlaneSize(byte compressor)
    {
        var blocks = HapFrameBuilder.Blocks(Hap.TotalByteCount - 8, 4);
        var sample = Build(compressor, blocks);

        Assert.Equal(HapDecodeError.WrongPlaneSize, Decode(sample, Hap));
    }

    [Fact]
    public void TryDecode_PlaneLargerThanTheLayout_GivesWrongPlaneSize()
    {
        var blocks = HapFrameBuilder.Blocks(Hap.TotalByteCount * 2, 4);

        Assert.Equal(HapDecodeError.WrongPlaneSize, Decode(HapFrameBuilder.Snappy(Bc1, blocks), Hap));
    }

    [Theory]
    [InlineData(HapSectionType.TextureBC3)]
    [InlineData(HapSectionType.TextureYCoCgBC3)]
    [InlineData(HapSectionType.TextureBC6HSigned)]
    public void TryDecode_WrongTextureTypeForTheLayout_GivesWrongTextureType(byte textureCode)
    {
        Assert.Equal(HapDecodeError.WrongTextureType, Decode(HapFrameBuilder.Plain(textureCode, HapBlocks), Hap));
    }

    [Theory]
    [InlineData(0x0E)]
    [InlineData(0xAD)]
    [InlineData(0xDB)]
    [InlineData(0x01)]
    public void TryDecode_UnknownSectionType_GivesUnknownSectionType(byte type)
    {
        Assert.Equal(HapDecodeError.UnknownSectionType, Decode(HapFrameBuilder.Section(type, HapBlocks), Hap));
    }

    [Fact]
    public void TryDecode_HapQAlphaWithOneImage_GivesMissingPlane()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, Size, Size);
        var color = HapFrameBuilder.Plain(HapSectionType.TextureYCoCgBC3, HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 1));

        Assert.Equal(HapDecodeError.MissingPlane, Decode(HapFrameBuilder.MultipleImages(color), layout));
        Assert.Equal(HapDecodeError.MissingPlane, Decode(color, layout));
    }

    [Fact]
    public void TryDecode_SamePlaneTwice_GivesWrongTextureType()
    {
        var image = HapFrameBuilder.Plain(Bc1, HapBlocks);

        Assert.Equal(HapDecodeError.WrongTextureType, Decode(HapFrameBuilder.MultipleImages(image, image), Hap));
    }

    [Fact]
    public void TryDecode_BadSnappyData_GivesBadSnappyData()
    {
        var sample = HapFrameBuilder.Snappy(Bc1, HapBlocks);
        sample[^1] ^= 0xFF;
        sample[^2] ^= 0xFF;
        Array.Resize(ref sample, sample.Length - 3);
        sample[0] = (byte)(sample.Length - 4);
        sample[1] = (byte)((sample.Length - 4) >> 8);

        Assert.Equal(HapDecodeError.BadSnappyData, Decode(sample, Hap));
    }

    [Fact]
    public void TryDecode_OutputSmallerThanTheFrame_GivesOutputTooSmall()
    {
        var output = new byte[Hap.TotalByteCount - 1];

        Assert.False(HapDecoder.TryDecode(HapFrameBuilder.Plain(Bc1, HapBlocks), Hap, output, out var error));
        Assert.Equal(HapDecodeError.OutputTooSmall, error);
    }

    [Theory]
    [InlineData(HapSectionType.CompressorSnappy)]
    [InlineData(HapSectionType.CompressorChunked)]
    public void TryDecode_RandomBytesChanged_ReturnsWithNoExceptionAndNoWriteOutside(byte compressor)
    {
        var random = new Random(compressor);
        var original = Build(compressor, HapBlocks);
        for (var round = 0; round < 300; round++)
        {
            var sample = (byte[])original.Clone();
            for (var change = 0; change < 3; change++)
                sample[random.Next(sample.Length)] = (byte)random.Next(256);
            Decode(sample, Hap);
        }
    }

    // Decodes into an output with guard bytes after the frame, and checks that the guard bytes stay.
    private static HapDecodeError Decode(byte[] sample, HapFrameLayout layout)
    {
        var output = Enumerable.Repeat((byte)0xEE, layout.TotalByteCount + Guard).ToArray();
        var decoded = HapDecoder.TryDecode(sample, layout, output, out var error);
        Assert.Equal(error == HapDecodeError.None, decoded);
        Assert.All(output[layout.TotalByteCount..], value => Assert.Equal(0xEE, value));
        return error;
    }

    private static byte[] Build(byte compressor, byte[] blocks)
    {
        if (compressor == HapSectionType.CompressorNone)
            return HapFrameBuilder.Plain(Bc1, blocks);
        if (compressor == HapSectionType.CompressorSnappy)
            return HapFrameBuilder.Snappy(Bc1, blocks);
        return HapFrameBuilder.Chunked(Bc1, blocks, 3);
    }
}
