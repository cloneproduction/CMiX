// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

public class TransportTests
{
    [Fact]
    public void Speed_Default_IsOne()
    {
        Assert.Equal(1, new Transport().Speed);
    }

    [Theory]
    [InlineData(-2, 0)]
    [InlineData(0.5, 0.5)]
    [InlineData(10, 10)]
    [InlineData(12, 10)]
    [InlineData(double.NaN, 0)]
    public void Speed_Value_IsClampedFromZeroToTen(double value, double expected)
    {
        Assert.Equal(expected, new Transport { Speed = value }.Speed);
    }

    [Fact]
    public void Equals_SameValues_IsTrue()
    {
        var first = new Transport { Playing = true, Speed = 2, PlayMode = PlayMode.PingPong };
        var second = new Transport { Playing = true, Speed = 2, PlayMode = PlayMode.PingPong };

        Assert.Equal(first, second);
    }
}
