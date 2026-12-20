// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Audio;

public class DriftCorrectionTests
{
    private const double Rate = 48000;

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(-90)]
    public void FactorOf_ErrorInsideTheDeadBand_GivesOne(double error)
    {
        Assert.Equal(1, DriftCorrection.FactorOf(error, Rate));
    }

    [Theory]
    [InlineData(4000, 1 + DriftCorrection.MaxCorrection)]
    [InlineData(-4000, 1 - DriftCorrection.MaxCorrection)]
    [InlineData(96 + 48, 1.001)]
    [InlineData(-96 - 48, 0.999)]
    public void FactorOf_Error_IsProportionalAndClamped(double error, double expected)
    {
        Assert.Equal(expected, DriftCorrection.FactorOf(error, Rate), 9);
    }

    [Theory]
    [InlineData(4800, false)]
    [InlineData(4801, true)]
    [InlineData(-4801, true)]
    public void IsJump_ErrorAbove100Milliseconds_AsksForAJump(double error, bool expected)
    {
        Assert.Equal(expected, DriftCorrection.IsJump(error, Rate));
    }
}
