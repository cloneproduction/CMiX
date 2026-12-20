// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

// The texture code of the first frame tells a signed Hap HDR clip from an unsigned one.
public class HapDecoderTextureCodeTests
{
    private const int Bc6HByteCount = 4096;

    [Theory]
    [InlineData(HapSectionType.TextureBC6HSigned)]
    [InlineData(HapSectionType.TextureBC6HUnsigned)]
    public void TryReadTextureCode_PlainAndSnappyFrames_GivesTheCode(byte textureCode)
    {
        var blocks = HapFrameBuilder.Blocks(Bc6HByteCount, 1);

        Assert.True(HapDecoder.TryReadTextureCode(HapFrameBuilder.Plain(textureCode, blocks), out var plain));
        Assert.True(HapDecoder.TryReadTextureCode(HapFrameBuilder.Snappy(textureCode, blocks), out var snappy));

        Assert.Equal(textureCode, plain);
        Assert.Equal(textureCode, snappy);
    }

    [Theory]
    [InlineData(HapSectionType.TextureBC6HSigned)]
    [InlineData(HapSectionType.TextureBC6HUnsigned)]
    public void TryReadTextureCode_ChunkedFrame_GivesTheCode(byte textureCode)
    {
        var sample = HapFrameBuilder.Chunked(textureCode, HapFrameBuilder.Blocks(Bc6HByteCount, 2), 4);

        Assert.True(HapDecoder.TryReadTextureCode(sample, out var code));

        Assert.Equal(textureCode, code);
    }

    [Fact]
    public void TryReadTextureCode_MultipleImages_GivesTheCodeOfTheFirstTexture()
    {
        var sample = HapFrameBuilder.MultipleImages(
            HapFrameBuilder.Plain(HapSectionType.TextureBC4, HapFrameBuilder.Blocks(64, 1)),
            HapFrameBuilder.Plain(HapSectionType.TextureYCoCgBC3, HapFrameBuilder.Blocks(128, 2)));

        Assert.True(HapDecoder.TryReadTextureCode(sample, out var code));

        Assert.Equal(HapSectionType.TextureBC4, code);
    }

    [Fact]
    public void TryReadTextureCode_SectionThatIsNotATexture_GivesFalse()
    {
        var sample = HapFrameBuilder.Section(0x55, [1, 2, 3, 4]);

        Assert.False(HapDecoder.TryReadTextureCode(sample, out _));
    }

    [Fact]
    public void TryReadTextureCode_TruncatedHeader_GivesFalse()
    {
        Assert.False(HapDecoder.TryReadTextureCode([4, 0], out _));
    }
}
