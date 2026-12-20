// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using NCalc;
using NCalc.Exceptions;

namespace CMiX.UI.Values;

// The value of a typed expression, such as 1920/3 or 0.25*pi, in any case. False when the text is not a valid expression.
internal static class ValueExpression
{
    public static bool TryEvaluate(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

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
            return false;

        try
        {
            return TryToDouble(expression.Evaluate(), out value) && double.IsFinite(value);
        }
        catch (Exception exception) when (IsEvaluationFailure(exception))
        {
            value = 0;
            return false;
        }
    }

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
