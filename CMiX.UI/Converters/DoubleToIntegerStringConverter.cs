// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.UI.Values;

namespace CMiX.UI.Converters
{
    // The display text of an integer value. DoubleToStringConverter gives the text of a decimal value.
    internal class DoubleToIntegerStringConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not double number)
                return AvaloniaProperty.UnsetValue;

            return ValueText.FormatDisplayInteger(number);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            AvaloniaProperty.UnsetValue;
    }
}
