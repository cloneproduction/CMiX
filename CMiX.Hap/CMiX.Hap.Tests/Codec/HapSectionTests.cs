// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

public class HapSectionTests
{
    [Fact]
    public void TryRead_ShortHeader_GivesTypeAndBody()
    {
        byte[] data = [0xFF, .. HapFrameBuilder.Section(0xAB, [1, 2, 3])];

        Assert.True(HapSection.TryRead(data, 1, out var section));
        Assert.Equal(0xAB, section.Type);
        Assert.Equal(5, section.BodyOffset);
        Assert.Equal(3, section.BodySize);
        Assert.Equal(8, section.End);
        Assert.Equal([1, 2, 3], section.BodyOf(data).ToArray());
    }

    [Fact]
    public void TryRead_LongHeader_ReadsTheFourByteSize()
    {
        var data = HapFrameBuilder.SectionWithLongHeader(0xBF, [9, 8]);

        Assert.True(HapSection.TryRead(data, 0, out var section));
        Assert.Equal(0xBF, section.Type);
        Assert.Equal(8, section.BodyOffset);
        Assert.Equal(2, section.BodySize);
    }

    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 1, 0, 0 })]
    [InlineData(new byte[] { 0, 0, 0, 0xAB, 1, 0 })]
    public void TryRead_TruncatedHeader_GivesFalse(byte[] data)
    {
        Assert.False(HapSection.TryRead(data, 0, out _));
    }

    [Theory]
    [InlineData(new byte[] { 3, 0, 0, 0xAB, 1, 2 })]
    [InlineData(new byte[] { 0, 0, 0, 0xAB, 0xFF, 0xFF, 0xFF, 0xFF, 1 })]
    public void TryRead_SizeLargerThanTheData_GivesFalse(byte[] data)
    {
        Assert.False(HapSection.TryRead(data, 0, out _));
    }

    [Fact]
    public void TryRead_StartOutsideTheData_GivesFalse()
    {
        var data = HapFrameBuilder.Section(0xAB, [1]);

        Assert.False(HapSection.TryRead(data, data.Length, out _));
        Assert.False(HapSection.TryRead(data, -1, out _));
    }
}
