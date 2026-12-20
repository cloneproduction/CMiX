// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values;

public class ValueExpressionTests
{
    private const double Tolerance = 1e-12;

    [Theory]
    [InlineData("2*3", 6.0)]
    [InlineData("1920/3", 640.0)]
    [InlineData("(1+2)*4", 12.0)]
    [InlineData("0.25*pi", 0.25 * Math.PI)]
    [InlineData("tau/4", Math.Tau / 4)]
    [InlineData("2*e", 2 * Math.E)]
    [InlineData("1e3", 1000.0)]
    [InlineData("2**3", 8.0)]
    [InlineData("Max(1, 2)", 2.0)]
    public void TryEvaluate_Arithmetic_GivesTheResult(string text, double expected)
    {
        Assert.True(ValueExpression.TryEvaluate(text, out double value, out _));
        Assert.Equal(expected, value, Tolerance);
    }

    [Fact]
    public void TryEvaluate_Caret_IsXor()
    {
        Assert.True(ValueExpression.TryEvaluate("2^3", out double value, out _));
        Assert.Equal(1.0, value);
    }

    [Fact]
    public void TryEvaluate_ChainedCaret_IsXor()
    {
        Assert.True(ValueExpression.TryEvaluate("2^3^4", out double value, out _));
        Assert.Equal(5.0, value);
    }

    [Theory]
    [InlineData("2.5^1")]
    [InlineData("1^0.5")]
    [InlineData("(1/2)^1")]
    [InlineData("true^1")]
    [InlineData("1^'a'")]
    public void TryEvaluate_CaretOnANumberThatIsNotWhole_ReturnsFalseWithTheError(string text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal("^ needs whole numbers.", error);
    }

    [Theory]
    [InlineData("-1^0")]
    [InlineData("1^-1")]
    public void TryEvaluate_CaretOnANegativeNumber_ReturnsFalseWithTheError(string text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal("^ needs whole numbers that are not negative.", error);
    }

    [Theory]
    [InlineData("2147483647+1")]
    [InlineData("100000*100000")]
    public void TryEvaluate_IntegerOverflow_ReturnsFalseWithTheError(string text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal("The result is too large.", error);
    }

    [Theory]
    [InlineData("1%0")]
    [InlineData("2*")]
    [InlineData("2.5^1")]
    [InlineData("abc")]
    [InlineData("'a'")]
    [InlineData("-1^0")]
    [InlineData("1/0")]
    [InlineData("")]
    [InlineData(null)]
    public void TryEvaluate_FailedExpression_GivesAnError(string? text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void TryEvaluate_ValidExpression_GivesNoError()
    {
        Assert.True(ValueExpression.TryEvaluate("2*3", out _, out string error));
        Assert.Empty(error);
    }

    [Theory]
    [InlineData("'a'", "The result is not a number.")]
    [InlineData("1/0", "The result is too large.")]
    [InlineData("0/0", "The result is not a finite number.")]
    [InlineData("   ", "The expression is empty.")]
    public void TryEvaluate_EmptyTextOrNoFiniteNumber_GivesTheTextOfCMiX(string text, string expected)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal(expected, error);
    }

    [Theory]
    [InlineData("sqrt(4)", 2.0)]
    [InlineData("SQRT(4)", 2.0)]
    [InlineData("pow(2, 2)", 4.0)]
    [InlineData("Max(1, 2)", 2.0)]
    public void TryEvaluate_AnyCaseFunction_GivesTheResult(string text, double expected)
    {
        Assert.True(ValueExpression.TryEvaluate(text, out double value, out _));
        Assert.Equal(expected, value, Tolerance);
    }

    [Theory]
    [InlineData("PI", Math.PI)]
    [InlineData("Pi", Math.PI)]
    [InlineData("Tau", Math.Tau)]
    [InlineData("TAU", Math.Tau)]
    [InlineData("E", Math.E)]
    public void TryEvaluate_AnyCaseConstant_GivesTheResult(string text, double expected)
    {
        Assert.True(ValueExpression.TryEvaluate(text, out double value, out _));
        Assert.Equal(expected, value, Tolerance);
    }

    [Fact]
    public void TryEvaluate_UpperCaseExponent_GivesTheNumber()
    {
        Assert.True(ValueExpression.TryEvaluate("1E3", out double value, out _));
        Assert.Equal(1000.0, value);
    }

    public static TheoryData<string?> InvalidTexts() => new()
    {
        "2*", "(3", "", "   ", null, "foo", "Foo(1)", "Max(1)", "'a'*2", "'a'", "1 > 0", "-1^0", new string('(', 2000),
        "Round(1.5, 99)", "Round(1.5, -1)", "1 + true", "true + true",
    };

    [Theory]
    [MemberData(nameof(InvalidTexts))]
    public void TryEvaluate_InvalidText_ReturnsFalse(string? text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out _));
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("1%0")]
    [InlineData("Sqrt(-1)")]
    [InlineData("9**9999")]
    [InlineData("0/0")]
    public void TryEvaluate_NotFinite_ReturnsFalse(string text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out _));
    }

    [Fact]
    public void TryEvaluate_CommaDecimalInAFrenchCulture_ReturnsFalse()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
        try
        {
            Assert.False(ValueExpression.TryEvaluate("0,5*2", out _, out _));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
