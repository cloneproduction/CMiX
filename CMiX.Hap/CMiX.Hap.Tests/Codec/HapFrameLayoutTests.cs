// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Tests.Codec;

public class HapFrameLayoutTests
{
    [Fact]
    public void For_64x64_KeepsTheSizeAndCropsNothing()
    {
        var layout = HapFrameLayout.For(HapType.Hap, 64, 64);

        Assert.Equal(64, layout.PaddedWidth);
        Assert.Equal(64, layout.PaddedHeight);
        Assert.Equal(1f, layout.CropScaleX);
        Assert.Equal(1f, layout.CropScaleY);
    }

    [Fact]
    public void For_1918x1078_PadsTo1920x1080AndCrops()
    {
        var layout = HapFrameLayout.For(HapType.Hap, 1918, 1078);

        Assert.Equal(1918, layout.Width);
        Assert.Equal(1078, layout.Height);
        Assert.Equal(1920, layout.PaddedWidth);
        Assert.Equal(1080, layout.PaddedHeight);
        Assert.Equal(1918f / 1920f, layout.CropScaleX);
        Assert.Equal(1078f / 1080f, layout.CropScaleY);
        Assert.Equal(480 * 270 * 8, layout.TotalByteCount);
    }

    [Theory]
    [InlineData(HapType.Hap, HapTextureFormat.BC1, 2048)]
    [InlineData(HapType.HapAlpha, HapTextureFormat.BC3, 4096)]
    [InlineData(HapType.HapQ, HapTextureFormat.BC3, 4096)]
    [InlineData(HapType.HapAlphaOnly, HapTextureFormat.BC4, 2048)]
    [InlineData(HapType.HapR, HapTextureFormat.BC7, 4096)]
    [InlineData(HapType.HapHdr, HapTextureFormat.BC6HUnsigned, 4096)]
    public void For_OnePlaneTypeAt64x64_GivesTheFormatAndTheByteCount(HapType type, HapTextureFormat format, int byteCount)
    {
        var layout = HapFrameLayout.For(type, 64, 64);

        Assert.Equal(1, layout.PlaneCount);
        Assert.Equal(format, layout.PlaneFormat(0));
        Assert.Equal(0, layout.PlaneOffset(0));
        Assert.Equal(byteCount, layout.PlaneByteCount(0));
        Assert.Equal(byteCount, layout.TotalByteCount);
    }

    [Fact]
    public void For_HapQAlphaAt64x64_GivesTheYCoCgPlaneThenTheAlphaPlane()
    {
        var layout = HapFrameLayout.For(HapType.HapQAlpha, 64, 64);

        Assert.Equal(2, layout.PlaneCount);
        Assert.Equal(HapTextureFormat.BC3, layout.PlaneFormat(0));
        Assert.Equal(0, layout.PlaneOffset(0));
        Assert.Equal(4096, layout.PlaneByteCount(0));
        Assert.Equal(HapTextureFormat.BC4, layout.PlaneFormat(1));
        Assert.Equal(4096, layout.PlaneOffset(1));
        Assert.Equal(2048, layout.PlaneByteCount(1));
        Assert.Equal(6144, layout.TotalByteCount);
    }

    [Theory]
    [InlineData(HapType.Hap, HapColorMode.None)]
    [InlineData(HapType.HapAlpha, HapColorMode.None)]
    [InlineData(HapType.HapR, HapColorMode.None)]
    [InlineData(HapType.HapQ, HapColorMode.YCoCg)]
    [InlineData(HapType.HapQAlpha, HapColorMode.YCoCgWithAlphaPlane)]
    [InlineData(HapType.HapAlphaOnly, HapColorMode.AlphaOnly)]
    [InlineData(HapType.HapHdr, HapColorMode.Linear)]
    public void For_EachType_GivesTheColorModeOfTheColorTable(HapType type, HapColorMode colorMode)
    {
        var layout = HapFrameLayout.For(type, 8, 8);

        Assert.Equal(type, layout.Type);
        Assert.Equal(colorMode, layout.ColorMode);
    }

    [Fact]
    public void ForSignedHdr_AnySize_GivesTheSignedBC6HPlane()
    {
        var layout = HapFrameLayout.ForSignedHdr(6, 6);

        Assert.Equal(HapType.HapHdr, layout.Type);
        Assert.Equal(HapColorMode.Linear, layout.ColorMode);
        Assert.Equal(HapTextureFormat.BC6HSigned, layout.PlaneFormat(0));
        Assert.Equal(4 * 16, layout.TotalByteCount);
    }

    [Theory]
    [InlineData(0, 64)]
    [InlineData(64, -4)]
    [InlineData(65536, 65536)]
    public void For_SizeOutOfRange_Throws(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HapFrameLayout.For(HapType.HapAlpha, width, height));
    }

    [Theory]
    [InlineData(HapTextureFormat.BC1, 8)]
    [InlineData(HapTextureFormat.BC4, 8)]
    [InlineData(HapTextureFormat.BC3, 16)]
    [InlineData(HapTextureFormat.BC6HUnsigned, 16)]
    [InlineData(HapTextureFormat.BC6HSigned, 16)]
    [InlineData(HapTextureFormat.BC7, 16)]
    public void BytesPerBlock_EachFormat_GivesTheBlockSize(HapTextureFormat format, int bytes)
    {
        Assert.Equal(bytes, HapFrameLayout.BytesPerBlock(format));
    }
}
