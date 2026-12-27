// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Views;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views;

public class EnumToDisplayNameConverterTests
{
    private static object? TextOf(object? value) =>
        new EnumToDisplayNameConverter().Convert(value, typeof(string), null, CultureInfo.InvariantCulture);

    [Fact]
    public void Convert_AnEnumValue_GivesTheEnumAndItsNameWithSpaces()
    {
        Assert.Equal("BlendMode|Color Burn", TextOf(BlendMode.ColorBurn));
    }

    [Fact]
    public void Convert_AnEnumValueWithADescription_GivesTheEnumAndTheDescription()
    {
        Assert.Equal("BlendMode|P-Norm A", TextOf(BlendMode.PNormA));
    }

    [Theory]
    [InlineData("ColorBurn", "ColorBurn")]
    [InlineData(12, "12")]
    [InlineData(null, null)]
    public void Convert_AnyOtherValue_KeepsItsToString(object? value, string? expected)
    {
        Assert.Equal(expected, TextOf(value));
    }
}
