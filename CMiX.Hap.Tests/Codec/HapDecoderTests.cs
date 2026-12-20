// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

// Decodes frames built in code, for every HAP type and every section form.
public class HapDecoderTests
{
    private const int Width = 20;
    private const int Height = 12;

    public static TheoryData<HapType, HapSectionForm> OnePlaneTypesAndForms()
    {
        var data = new TheoryData<HapType, HapSectionForm>();
        HapType[] types = [HapType.Hap, HapType.HapAlpha, HapType.HapQ, HapType.HapAlphaOnly, HapType.HapR, HapType.HapHdr];
        foreach (var type in types)
        {
            foreach (var form in Enum.GetValues<HapSectionForm>())
                data.Add(type, form);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(OnePlaneTypesAndForms))]
    public void TryDecode_OnePlaneType_WritesTheBlocksOfThePlane(HapType type, HapSectionForm form)
    {
        var layout = HapFrameLayout.For(type, Width, Height);
        var blocks = HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 5);
        var sample = Build(form, layout.PlaneTextureCode(0), blocks);

        var output = Decode(sample, layout);

        Assert.Equal(blocks, output);
    }

    [Fact]
    public void TryDecode_SignedHdr_WritesTheBlocksOfThePlane()
    {
        var layout = HapFrameLayout.ForSignedHdr(Width, Height);
        var blocks = HapFrameBuilder.Blocks(layout.TotalByteCount, 6);
        var sample = HapFrameBuilder.Snappy(HapSectionType.TextureBC6HSigned, blocks);

        Assert.Equal(blocks, Decode(sample, layout));
    }

    [Fact]
    public void TryDecode_HapQAlphaColorFirst_WritesColorThenAlpha()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, Width, Height);
        var color = HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 7);
        var alpha = HapFrameBuilder.Blocks(layout.PlaneByteCount(1), 8);
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.Snappy(HapSectionType.TextureYCoCgBC3, color),
            HapFrameBuilder.Chunked(HapSectionType.TextureBC4, alpha, 3));

        Assert.Equal([.. color, .. alpha], Decode(sample, layout));
    }

    [Fact]
    public void TryDecode_HapQAlphaAlphaFirst_WritesColorThenAlpha()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, Width, Height);
        var color = HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 9);
        var alpha = HapFrameBuilder.Blocks(layout.PlaneByteCount(1), 10);
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.Plain(HapSectionType.TextureBC4, alpha),
            HapFrameBuilder.ChunkedWithOffsets(HapSectionType.TextureYCoCgBC3, color, 4));

        Assert.Equal([.. color, .. alpha], Decode(sample, layout));
    }

    [Fact]
    public void TryDecode_UnknownSectionInMultipleImages_SkipsIt()
    {
        var layout = HapFrameLayout.For(HapType.HapQ, Width, Height);
        var blocks = HapFrameBuilder.Blocks(layout.TotalByteCount, 11);
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.Section(0x55, [1, 2, 3]),
            HapFrameBuilder.Plain(HapSectionType.TextureYCoCgBC3, blocks));

        Assert.Equal(blocks, Decode(sample, layout));
    }

    [Fact]
    public void TryDecode_LongHeaderAndBytesAfterTheSection_DecodesTheSection()
    {
        var layout = HapFrameLayout.For(HapType.Hap, Width, Height);
        var blocks = HapFrameBuilder.Blocks(layout.TotalByteCount, 12);
        var section = HapFrameBuilder.SectionWithLongHeader(
            HapSectionType.Texture(HapSectionType.CompressorNone, HapSectionType.TextureBC1), blocks);

        Assert.Equal(blocks, Decode([.. section, 0, 0, 0, 0], layout));
    }

    [Fact]
    public void TryDecode_OutputLargerThanTheFrame_WritesOnlyTheFrame()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, Width, Height);
        var color = HapFrameBuilder.Blocks(layout.PlaneByteCount(0), 13);
        var alpha = HapFrameBuilder.Blocks(layout.PlaneByteCount(1), 14);
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.Plain(HapSectionType.TextureYCoCgBC3, color),
            HapFrameBuilder.Plain(HapSectionType.TextureBC4, alpha));
        var output = Enumerable.Repeat((byte)0xEE, layout.TotalByteCount + 64).ToArray();

        Assert.True(HapDecoder.TryDecode(sample, layout, output, out _));
        Assert.All(output[layout.TotalByteCount..], value => Assert.Equal(0xEE, value));
    }

    private static byte[] Build(HapSectionForm form, byte textureCode, byte[] blocks)
    {
        switch (form)
        {
            case HapSectionForm.Plain:
                return HapFrameBuilder.Plain(textureCode, blocks);
            case HapSectionForm.Snappy:
                return HapFrameBuilder.Snappy(textureCode, blocks);
            case HapSectionForm.Chunked:
                return HapFrameBuilder.Chunked(textureCode, blocks, 3);
            case HapSectionForm.ChunkedWithOffsets:
                return HapFrameBuilder.ChunkedWithOffsets(textureCode, blocks, 3);
        }
        return HapFrameBuilder.MultipleImages(HapFrameBuilder.Snappy(textureCode, blocks));
    }

    private static byte[] Decode(byte[] sample, HapFrameLayout layout)
    {
        var output = new byte[layout.TotalByteCount];
        var decoded = HapDecoder.TryDecode(sample, layout, output, out var error);
        Assert.True(decoded, error.ToString());
        return output;
    }
}
