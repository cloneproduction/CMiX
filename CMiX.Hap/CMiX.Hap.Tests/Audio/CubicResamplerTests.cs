// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Audio;

public class CubicResamplerTests
{
    [Fact]
    public void Interpolate_FractionZero_GivesTheSampleBitForBit()
    {
        Assert.Equal(0.123456789f, CubicResampler.Interpolate(-0.9f, 0.123456789f, 0.7f, 0.2f, 0));
    }

    [Theory]
    [InlineData(0.25f)]
    [InlineData(0.5f)]
    [InlineData(0.75f)]
    public void Interpolate_Line_GivesThePointOnTheLine(float fraction)
    {
        Assert.Equal(1 + fraction, CubicResampler.Interpolate(0, 1, 2, 3, fraction), 6);
    }

    [Fact]
    public void Interpolate_FractionOne_GivesTheNextSample()
    {
        Assert.Equal(0.7f, CubicResampler.Interpolate(-0.9f, 0.1f, 0.7f, 0.2f, 1), 6);
    }
}
