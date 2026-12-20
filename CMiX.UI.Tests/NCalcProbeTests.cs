// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.UI.Tests.Support;
using NCalc;
using NCalc.Exceptions;
using Xunit;

namespace CMiX.UI.Tests;

// These tests pin what the NCalc package does with the text that an operator can type in the edit box of a value.
// An update of NCalc that changes a result, a result type or an exception type fails a test here.
public class NCalcProbeTests
{
    private static Expression Create(string text)
    {
        var expression = new Expression(text, ExpressionOptions.NoCache, cultureInfo: CultureInfo.InvariantCulture);
        expression.Parameters["pi"] = Math.PI;
        expression.Parameters["tau"] = Math.Tau;
        expression.Parameters["e"] = Math.E;
        return expression;
    }

    private static object Evaluate(string text) => Create(text).Evaluate()!;

    private static void WithFrenchCulture(Action action) => CultureScope.Run("fr-FR", action);

    [Fact]
    public void Evaluate_IntegerProduct_GivesInt32()
    {
        Assert.Equal(6, Assert.IsType<int>(Evaluate("2*3")));
    }

    [Theory]
    [InlineData("1920/3", 640.0)]
    [InlineData("7/2", 3.5)]
    public void Evaluate_IntegerDivision_GivesDouble(string text, double expected)
    {
        Assert.Equal(expected, Assert.IsType<double>(Evaluate(text)));
    }

    [Fact]
    public void Evaluate_DecimalNumber_GivesDouble()
    {
        Assert.Equal(0.5, Assert.IsType<double>(Evaluate("0.5")));
    }

    [Fact]
    public void Evaluate_Comparison_GivesBoolean()
    {
        Assert.True(Assert.IsType<bool>(Evaluate("1 > 0")));
    }

    [Fact]
    public void Evaluate_StringLiteral_GivesString()
    {
        Assert.Equal("a", Assert.IsType<string>(Evaluate("'a'")));
    }

    [Theory]
    [InlineData("if(1, 2, 3)", "if")]
    [InlineData("IF(1, 2, 3)", "IF")]
    [InlineData("ifs(1, 2, 3)", "ifs")]
    [InlineData("in(1, 2, 3)", "in")]
    public void LogicalExpression_LogicFunction_IsAFunctionWithTheTypedName(string text, string name)
    {
        var expression = Create(text);

        Assert.False(expression.HasErrors());
        Assert.Equal(name, Assert.IsType<Function>(expression.LogicalExpression).Identifier.Name);
    }

    [Fact]
    public void LogicalExpression_StringLiteral_IsAValueExpressionOfTypeString()
    {
        var expression = Create("'1.5' * 2");

        Assert.False(expression.HasErrors());
        var product = Assert.IsType<BinaryExpression>(expression.LogicalExpression);
        Assert.Equal(NCalc.ValueType.String, Assert.IsType<ValueExpression>(product.LeftExpression).Type);
    }

    [Fact]
    public void LogicalExpression_FunctionArguments_AreItsParameters()
    {
        var expression = Create("Max('1,5', 2)");

        Assert.False(expression.HasErrors());
        var max = Assert.IsType<Function>(expression.LogicalExpression);
        Assert.Equal(2, max.Parameters.Count);
        Assert.Equal(NCalc.ValueType.String, Assert.IsType<ValueExpression>(max.Parameters[0]).Type);
    }

    [Fact]
    public void Evaluate_DoubleStar_GivesThePowerAsDouble()
    {
        Assert.Equal(8.0, Assert.IsType<double>(Evaluate("2**3")));
    }

    [Fact]
    public void Evaluate_Caret_GivesTheXorAsUInt64()
    {
        Assert.Equal(1UL, Assert.IsType<ulong>(Evaluate("2^3")));
    }

    // The caret rounds a decimal number to the nearest integer, a half to the even integer, then gives the XOR.
    [Theory]
    [InlineData("2.5^1", 3UL)]
    [InlineData("3.5^1", 5UL)]
    [InlineData("2.7^0", 3UL)]
    public void Evaluate_CaretOnADecimalNumber_GivesTheXorOfTheRoundedNumber(string text, ulong expected)
    {
        Assert.Equal(expected, Assert.IsType<ulong>(Evaluate(text)));
    }

    [Fact]
    public void EvaluateBinary_Caret_GivesTheOperandsBeforeTheXor()
    {
        var expression = Create("2.5^1");
        object? left = null;
        object? right = null;
        expression.EvaluateBinary += args =>
        {
            if (args.BinaryExpression.Type == BinaryExpressionType.BitwiseXOr)
            {
                left = args.LeftValue();
                right = args.RightValue();
            }
        };

        expression.Evaluate();

        Assert.Equal(2.5, Assert.IsType<double>(left));
        Assert.Equal(1, Assert.IsType<int>(right));
    }

    [Fact]
    public void EvaluateBinary_HandlerThrows_ThrowsTheSameExceptionOutOfEvaluate()
    {
        var expression = Create("2^3");
        expression.EvaluateBinary += _ => throw new NCalcEvaluationException("probe");

        var exception = Assert.Throws<NCalcEvaluationException>(() => expression.Evaluate());
        Assert.Equal("probe", exception.Message);
    }

    [Fact]
    public void Evaluate_CaretOnANegativeNumber_ThrowsOverflowException()
    {
        Assert.Throws<OverflowException>(() => Evaluate("-1^0"));
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("9**9999")]
    public void Evaluate_DivisionByZeroOrOverflow_GivesInfinity(string text)
    {
        Assert.Equal(double.PositiveInfinity, Assert.IsType<double>(Evaluate(text)));
    }

    [Theory]
    [InlineData("Sqrt(-1)")]
    [InlineData("0/0")]
    [InlineData("1.5%0")]
    public void Evaluate_UndefinedResult_GivesNaN(string text)
    {
        Assert.True(double.IsNaN(Assert.IsType<double>(Evaluate(text))));
    }

    [Fact]
    public void Evaluate_IntegerModuloByZero_ThrowsDivideByZeroException()
    {
        Assert.Throws<DivideByZeroException>(() => Evaluate("1%0"));
    }

    [Theory]
    [InlineData("2147483647+1", -2147483648)]
    [InlineData("100000*100000", 1410065408)]
    public void Evaluate_IntegerOverflow_Wraps(string text, int expected)
    {
        Assert.Equal(expected, Assert.IsType<int>(Evaluate(text)));
    }

    private static Expression CreateWithOverflowProtection(string text) =>
        new(text, ExpressionOptions.NoCache | ExpressionOptions.OverflowProtection, cultureInfo: CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2147483647+1")]
    [InlineData("100000*100000")]
    public void Evaluate_IntegerOverflowWithOverflowProtection_ThrowsOverflowException(string text)
    {
        Assert.Throws<OverflowException>(() => CreateWithOverflowProtection(text).Evaluate());
    }

    [Fact]
    public void Evaluate_ProductWithOverflowProtection_GivesInt32()
    {
        Assert.Equal(6, Assert.IsType<int>(CreateWithOverflowProtection("2*3").Evaluate()));
    }

    [Theory]
    [InlineData("Round(1.5, 99)")]
    [InlineData("Round(1.5, -1)")]
    public void Evaluate_RoundWithDigitsOutOfRange_ThrowsArgumentOutOfRangeException(string text)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(text));
    }

    [Theory]
    [InlineData("1 + true")]
    [InlineData("true + true")]
    public void Evaluate_SumWithABoolean_ThrowsInvalidOperationException(string text)
    {
        Assert.Throws<InvalidOperationException>(() => Evaluate(text));
    }

    [Fact]
    public void Evaluate_CaretOnABoolean_GivesZero()
    {
        Assert.Equal(0UL, Assert.IsType<ulong>(Evaluate("true^1")));
    }

    public static TheoryData<string> BadSyntax() => new() { "2*", "(3", "   ", new string('(', 2000) };

    [Theory]
    [MemberData(nameof(BadSyntax))]
    public void HasErrors_BadSyntax_IsTrue(string text)
    {
        var expression = Create(text);

        Assert.True(expression.HasErrors());
        Assert.IsType<NCalcParserException>(expression.Error);
    }

    [Theory]
    [MemberData(nameof(BadSyntax))]
    public void Evaluate_BadSyntax_ThrowsNCalcParserException(string text)
    {
        Assert.Throws<NCalcParserException>(() => Evaluate(text));
    }

    [Fact]
    public void HasErrors_EmptyText_IsTrue()
    {
        Assert.True(Create("").HasErrors());
    }

    [Fact]
    public void Evaluate_EmptyText_ThrowsNCalcException()
    {
        Assert.Throws<NCalcException>(() => Evaluate(""));
    }

    [Theory]
    [InlineData("foo")]
    [InlineData("Foo(1)")]
    [InlineData("Max(1)")]
    [InlineData("'a'*2")]
    [InlineData("1%0")]
    [InlineData("-1^0")]
    [InlineData("sqrt(4)")]
    [InlineData("PI")]
    public void HasErrors_TextThatFailsInEvaluate_IsFalse(string text)
    {
        Assert.False(Create(text).HasErrors());
    }

    [Theory]
    [InlineData("foo")]
    [InlineData("PI")]
    [InlineData("E")]
    public void Evaluate_UnknownParameter_ThrowsNCalcParameterNotDefinedException(string text)
    {
        Assert.Throws<NCalcParameterNotDefinedException>(() => Evaluate(text));
    }

    [Fact]
    public void Evaluate_UnknownFunction_ThrowsNCalcFunctionNotFoundException()
    {
        Assert.Throws<NCalcFunctionNotFoundException>(() => Evaluate("Foo(1)"));
    }

    [Fact]
    public void Evaluate_WrongArgumentCount_ThrowsNCalcEvaluationException()
    {
        Assert.Throws<NCalcEvaluationException>(() => Evaluate("Max(1)"));
    }

    [Fact]
    public void Evaluate_StringTimesNumber_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => Evaluate("'a'*2"));
    }

    [Fact]
    public void Evaluate_FunctionInTheCaseOfNCalc_GivesTheResult()
    {
        Assert.Equal(2.0, Assert.IsType<double>(Evaluate("Sqrt(4)")));
    }

    [Fact]
    public void Evaluate_LowerCaseFunction_ThrowsNCalcFunctionNotFoundException()
    {
        Assert.Throws<NCalcFunctionNotFoundException>(() => Evaluate("sqrt(4)"));
    }

    private static Expression CreateIgnoringCase(string text)
    {
        var context = new ExpressionContext
        {
            Parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["pi"] = Math.PI,
                ["tau"] = Math.Tau,
                ["e"] = Math.E,
            },
        };
        var configuration = ExpressionConfiguration.FromOptions(ExpressionOptions.NoCache | ExpressionOptions.IgnoreCaseAtBuiltInFunctions);
        return new Expression(text, configuration, context, CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("sqrt(4)")]
    [InlineData("SQRT(4)")]
    public void Evaluate_IgnoreCaseAtBuiltInFunctions_GivesTheResultOfAFunctionInAnyCase(string text)
    {
        var expression = new Expression(text, ExpressionOptions.NoCache | ExpressionOptions.IgnoreCaseAtBuiltInFunctions,
            cultureInfo: CultureInfo.InvariantCulture);

        Assert.Equal(2.0, Assert.IsType<double>(expression.Evaluate()));
    }

    [Fact]
    public void Evaluate_IgnoreCaseAtBuiltInFunctions_KeepsTheCaseOfAParameter()
    {
        var expression = new Expression("PI", ExpressionOptions.NoCache | ExpressionOptions.IgnoreCaseAtBuiltInFunctions,
            cultureInfo: CultureInfo.InvariantCulture);
        expression.Parameters["pi"] = Math.PI;

        Assert.Throws<NCalcParameterNotDefinedException>(() => expression.Evaluate());
    }

    [Theory]
    [InlineData("PI", Math.PI)]
    [InlineData("Tau", Math.Tau)]
    [InlineData("E", Math.E)]
    public void Evaluate_ParametersWithAnIgnoreCaseComparer_GivesTheValueInAnyCase(string text, double expected)
    {
        Assert.Equal(expected, Assert.IsType<double>(CreateIgnoringCase(text).Evaluate()));
    }

    [Fact]
    public void Evaluate_ExponentWithAnIgnoreCaseParameterE_GivesTheNumber()
    {
        Assert.Equal(1000.0, Assert.IsType<double>(CreateIgnoringCase("1E3").Evaluate()));
    }

    [Theory]
    [InlineData("pi", Math.PI)]
    [InlineData("tau", Math.Tau)]
    [InlineData("e", Math.E)]
    public void Evaluate_Constant_GivesTheValueOfItsParameter(string text, double expected)
    {
        Assert.Equal(expected, Assert.IsType<double>(Evaluate(text)));
    }

    [Theory]
    [InlineData("1e3", 1000.0)]
    [InlineData("2.5e-1", 0.25)]
    public void Evaluate_ExponentWithTheParameterE_GivesTheNumber(string text, double expected)
    {
        Assert.Equal(expected, Assert.IsType<double>(Evaluate(text)));
    }

    [Fact]
    public void Evaluate_DotDecimalInAFrenchCulture_GivesTheValue()
    {
        WithFrenchCulture(() => Assert.Equal(1.0, Assert.IsType<double>(Evaluate("0.5*2"))));
    }

    [Fact]
    public void HasErrors_CommaDecimalInAFrenchCulture_IsTrue()
    {
        WithFrenchCulture(() => Assert.True(Create("0,5*2").HasErrors()));
    }

    [Fact]
    public void Evaluate_CommaDecimalInAFrenchCulture_ThrowsNCalcParserException()
    {
        WithFrenchCulture(() => Assert.Throws<NCalcParserException>(() => Evaluate("0,5*2")));
    }

    [Fact]
    public void Evaluate_CommaBetweenArgumentsInAFrenchCulture_GivesTheValue()
    {
        WithFrenchCulture(() => Assert.Equal(2, Assert.IsType<int>(Evaluate("Max(1, 2)"))));
    }

    [Fact]
    public void Constructor_NoCacheOption_TurnsTheCacheOff()
    {
        Assert.False(Create("1").Configuration.CacheEnabled);
    }

    [Fact]
    public void FromOptions_NoOption_KeepsTheCacheOn()
    {
        Assert.True(ExpressionConfiguration.FromOptions(ExpressionOptions.None).CacheEnabled);
    }
}
