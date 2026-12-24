// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Factories;
using Xunit;

namespace CMiX.Core.Tests.Factories;

public class TypeDisplayNameTests
{
    [DisplayName("Grid")]
    private class NamedPattern { }

    private class PlainPattern { }

    [Fact]
    public void Of_ATypeWithADisplayName_GivesTheDisplayName()
    {
        Assert.Equal("Grid", TypeDisplayName.Of(typeof(NamedPattern)));
    }

    [Fact]
    public void Of_ATypeWithNoDisplayName_GivesItsNameWithSpaces()
    {
        Assert.Equal("Plain Pattern", TypeDisplayName.Of(typeof(PlainPattern)));
    }

    [Theory]
    [InlineData("BubbleNoise", "Bubble Noise")]
    [InlineData("ColorBurn", "Color Burn")]
    [InlineData("SoftLight", "Soft Light")]
    [InlineData("AdditiveSubtractive", "Additive Subtractive")]
    [InlineData("PNormA", "P Norm A")]
    [InlineData("RGB", "RGB")]
    [InlineData("LinearRGB", "Linear RGB")]
    [InlineData("Texcoord0", "Texcoord 0")]
    public void PascalCaseToDisplay_AName_PutsASpaceBetweenItsWords(string name, string expected)
    {
        Assert.Equal(expected, TypeDisplayName.PascalCaseToDisplay(name));
    }
}
