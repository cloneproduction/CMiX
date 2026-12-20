// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Tests.Codec;

public class HapCodecTagTests
{
    [Theory]
    [InlineData("Hap1", HapType.Hap)]
    [InlineData("Hap5", HapType.HapAlpha)]
    [InlineData("HapY", HapType.HapQ)]
    [InlineData("HapM", HapType.HapQAlpha)]
    [InlineData("HapA", HapType.HapAlphaOnly)]
    [InlineData("Hap7", HapType.HapR)]
    [InlineData("HapH", HapType.HapHdr)]
    public void TryParse_HapTag_GivesTheType(string tag, HapType type)
    {
        Assert.True(HapCodecTag.TryParse(tag, out var parsed));
        Assert.Equal(type, parsed);
    }

    [Theory]
    [InlineData("avc1")]
    [InlineData("hap1")]
    [InlineData("")]
    public void TryParse_OtherTag_GivesFalse(string tag)
    {
        Assert.False(HapCodecTag.TryParse(tag, out _));
    }
}
