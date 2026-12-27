// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Media;
using CMiX.UI.Controls.Number;

namespace CMiX.UI.Values;

// The text of a number: Format for Copy and Paste, FormatDisplay for the editor, TryParse for both.
internal static class ValueText
{
    public static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    // The decimal separator of the user, three decimals and no group separator.
    public static string FormatDisplay(double value) => value.ToString("0.000", CultureInfo.CurrentCulture);

    // The whole number of the user, for an integer field.
    public static string FormatDisplayInteger(double value) => NumberRules.ToInteger(value).ToString("0", CultureInfo.CurrentCulture);

    // The color as #AARRGGBB, made from the bytes. Color.ToString() gives the name of a known color, such as White.
    public static string Format(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    // The invariant format first, then the format of the user.
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var style = NumberStyles.Float;
        return (double.TryParse(text, style, CultureInfo.InvariantCulture, out value)
                || double.TryParse(text, style, CultureInfo.CurrentCulture, out value))
               && double.IsFinite(value);
    }

    // A number of a pasted text, in the invariant format. NaN and a value outside the limits give false.
    public static bool TryParseNumber(string text, float minimum, float maximum, out float value)
    {
        if (!float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return false;

        return value >= minimum && value <= maximum;
    }
}
