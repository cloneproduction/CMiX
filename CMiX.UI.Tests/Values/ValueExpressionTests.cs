// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.UI.Tests.Support;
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

    [Fact]
    public void TryEvaluate_ValidExpression_GivesNoError()
    {
        Assert.True(ValueExpression.TryEvaluate("2*3", out _, out string error));
        Assert.Empty(error);
    }

    [Theory]
    [InlineData("1 > 0", "The result is not a number.")]
    [InlineData("1/0", "The result is too large.")]
    [InlineData("0/0", "The result is not a finite number.")]
    [InlineData("   ", "The expression is empty.")]
    public void TryEvaluate_EmptyTextOrNoFiniteNumber_GivesTheTextOfCMiX(string text, string expected)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal(expected, error);
    }

    [AvaloniaTheory]
    [InlineData("1/0", "The result is too large.")]
    [InlineData("2.5^1", "^ needs whole numbers.")]
    [InlineData("'a'", "Only numbers, operators and math functions are allowed.")]
    public void TryEvaluate_InAnotherLanguage_GivesTheErrorInTheLanguage(string text, string english)
    {
        LanguageScope.Run(new() { [english] = "错误" }, () =>
        {
            Assert.False(ValueExpression.TryEvaluate(text, out _, out string translated));
            Assert.Equal("错误", translated);
        });

        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal(english, error);
    }

    [Theory]
    [InlineData("if(1, 2, 3)")]
    [InlineData("IF(1, 2, 3)")]
    [InlineData("ifs(1, 2, 3)")]
    [InlineData("in(1, 2, 3)")]
    [InlineData("'1.5' * 2")]
    [InlineData("Max('1,5', 2)")]
    [InlineData("'a'")]
    [InlineData("'a'*2")]
    [InlineData("1^'a'")]
    [InlineData("2 * if(1, 2, 3)")]
    [InlineData("-Max(1, in(1, 2))")]
    [InlineData("1 > 0 ? 2 : 3")]
    [InlineData("2 * (1 > 0 ? 2 : 3)")]
    public void TryEvaluate_LogicOrText_ReturnsFalseWithTheCommonError(string text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.Equal("Only numbers, operators and math functions are allowed.", error);
    }

    [Theory]
    [InlineData("sqrt(4)", 2.0)]
    [InlineData("SQRT(4)", 2.0)]
    [InlineData("pow(2, 2)", 4.0)]
    [InlineData("Max(1, 2)", 2.0)]
    [InlineData("Min(1, 2)", 1.0)]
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
    public void TryEvaluate_InvalidText_ReturnsFalseWithAnError(string? text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("1%0")]
    [InlineData("Sqrt(-1)")]
    [InlineData("9**9999")]
    [InlineData("0/0")]
    public void TryEvaluate_NotFinite_ReturnsFalseWithAnError(string text)
    {
        Assert.False(ValueExpression.TryEvaluate(text, out _, out string error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void TryEvaluate_CommaDecimalInAFrenchCulture_ReturnsFalse()
    {
        CultureScope.Run("fr-FR", () => Assert.False(ValueExpression.TryEvaluate("0,5*2", out _, out _)));
    }
}
