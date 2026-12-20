// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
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
    private const string XorOfDecimalError = "^ needs whole numbers.";

    public static bool TryEvaluate(string? text, out double value, out string error)
    {
        value = 0;
        error = "";
        if (string.IsNullOrWhiteSpace(text))
        {
            error = EmptyError;
            return false;
        }

        var configuration = ExpressionConfiguration.FromOptions(ExpressionOptions.NoCache | ExpressionOptions.IgnoreCaseAtBuiltInFunctions);
        var context = new ExpressionContext
        {
            Parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["pi"] = Math.PI,
                ["tau"] = Math.Tau,
                ["e"] = Math.E,
            },
        };
        var expression = new Expression(text, configuration, context, CultureInfo.InvariantCulture);
        if (expression.HasErrors())
        {
            error = expression.Error?.Message ?? NotValidError;
            return false;
        }

        expression.EvaluateBinary += RejectXorOfDecimal;
        object? result;
        try
        {
            result = expression.Evaluate();
        }
        catch (Exception exception) when (IsEvaluationFailure(exception))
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

    // ^ is the XOR of two whole numbers. A decimal operand fails, as in Blender.
    private static void RejectXorOfDecimal(BinaryEventArgs args)
    {
        if (args.BinaryExpression.Type != BinaryExpressionType.BitwiseXOr)
            return;

        if (IsDecimal(args.LeftValue()) || IsDecimal(args.RightValue()))
            throw new NCalcEvaluationException(XorOfDecimalError);
    }

    private static bool IsDecimal(object? operand) => operand is double or float or decimal;

    // A number result gives its value. A bool, a string or null gives false.
    private static bool TryToDouble(object? result, out double value)
    {
        switch (result)
        {
            case int number:
                value = number;
                return true;
            case long number:
                value = number;
                return true;
            case ulong number:
                value = number;
                return true;
            case double number:
                value = number;
                return true;
            case decimal number:
                value = (double)number;
                return true;
            case float number:
                value = number;
                return true;
            default:
                value = 0;
                return false;
        }
    }

    // NCalcException, and the .NET exceptions that NCalc 7.7.0 does not wrap (NCalcProbeTests).
    private static bool IsEvaluationFailure(Exception exception) =>
        exception is NCalcException or OverflowException or DivideByZeroException or FormatException or InvalidCastException;
}
