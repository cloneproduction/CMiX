// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NCalc;
using NCalc.Exceptions;
using NCalc.Handlers;

namespace CMiX.UI.Values;

// The value of a typed expression, such as 1920/3 or 0.25*pi, in any case. False and an error when the text is not a valid expression.
internal static class ValueExpression
{
    private const string EmptyError = "The expression is empty.";
    private const string NotValidError = "The expression is not valid.";
    private const string NotANumberError = "The result is not a number.";
    private const string NotFiniteError = "The result is not a finite number.";
    private const string TooLargeError = "The result is too large.";
    private const string XorOfNotWholeNumberError = "^ needs whole numbers.";
    private const string XorOfNegativeNumberError = "^ needs whole numbers that are not negative.";
    private const string NotMathError = "Only numbers, operators and math functions are allowed.";

    private static readonly HashSet<string> LogicFunctions = new(StringComparer.OrdinalIgnoreCase) { "if", "ifs", "in" };

    public static bool TryEvaluate(string? text, out double value, out string error)
    {
        value = 0;
        error = "";
        if (string.IsNullOrWhiteSpace(text))
        {
            error = EmptyError;
            return false;
        }

        var configuration = ExpressionConfiguration.FromOptions(
            ExpressionOptions.NoCache | ExpressionOptions.IgnoreCaseAtBuiltInFunctions | ExpressionOptions.OverflowProtection);
        var context = new ExpressionContext
        {
            Parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["pi"] = Math.PI,
                ["tau"] = Math.Tau,
                ["e"] = Math.E,
            },
        };
        object? result;
        try
        {
            var expression = new Expression(text, configuration, context, CultureInfo.InvariantCulture);
            if (expression.HasErrors())
            {
                error = expression.Error?.Message ?? NotValidError;
                return false;
            }

            if (HasLogicOrText(expression.LogicalExpression))
            {
                error = NotMathError;
                return false;
            }

            expression.EvaluateBinary += RejectXorOfNotWholeNumber;
            result = expression.Evaluate();
        }
        catch (OverflowException)
        {
            error = TooLargeError;
            return false;
        }
        // The text is typed by the user, and NCalc throws many exception types: every failure gives an error and never stops the Studio.
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            error = exception.Message;
            return false;
        }

        if (!TryToDouble(result, out value))
        {
            error = NotANumberError;
            return false;
        }

        if (!double.IsFinite(value))
        {
            value = 0;
            error = NotFiniteError;
            return false;
        }

        return true;
    }

    // True when a node of the parsed expression is a logic function or a text in quotes.
    private static bool HasLogicOrText(LogicalExpression? node)
    {
        switch (node)
        {
            case Function function:
                if (LogicFunctions.Contains(function.Identifier.Name))
                    return true;
                return function.Parameters.Any(HasLogicOrText);
            case NCalc.ValueExpression literal:
                return literal.Type == NCalc.ValueType.String;
            case BinaryExpression binary:
                return HasLogicOrText(binary.LeftExpression) || HasLogicOrText(binary.RightExpression);
            case UnaryExpression unary:
                return HasLogicOrText(unary.Expression);
            case TernaryExpression ternary:
                return HasLogicOrText(ternary.LeftExpression) || HasLogicOrText(ternary.MiddleExpression)
                    || HasLogicOrText(ternary.RightExpression);
            case LogicalExpressionList list:
                return list.Any(HasLogicOrText);
            default:
                return false;
        }
    }

    // ^ is the XOR of two whole numbers that are not negative. Another operand fails, as in Blender.
    private static void RejectXorOfNotWholeNumber(BinaryEventArgs args)
    {
        if (args.BinaryExpression.Type != BinaryExpressionType.BitwiseXOr)
            return;

        var left = args.LeftValue();
        var right = args.RightValue();
        if (!IsWholeNumber(left) || !IsWholeNumber(right))
            throw new NCalcEvaluationException(XorOfNotWholeNumberError);

        if (IsNegative(left) || IsNegative(right))
            throw new NCalcEvaluationException(XorOfNegativeNumberError);
    }

    private static bool IsWholeNumber(object? operand) => operand is int or long or ulong;

    private static bool IsNegative(object? operand) => operand is (int and < 0) or (long and < 0L);

    // A number result gives its value. A bool, a string or null gives false.
    private static bool TryToDouble(object? result, out double value)
    {
        value = 0;
        if (result is not (int or long or ulong or double or decimal or float))
            return false;

        value = Convert.ToDouble(result, CultureInfo.InvariantCulture);
        return true;
    }
}
