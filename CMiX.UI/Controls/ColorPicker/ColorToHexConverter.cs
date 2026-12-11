// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using CMiX.UI.Values;


namespace CMiX.UI.Controls.ColorPicker
{
    // A Color to its hex text, for a text box. A text that is not a color leaves the source as it is.
    internal class ColorToHexConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is Color color)
                return ValueText.Format(color);

            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is string text && Color.TryParse(text, out var color))
                return color;

            return BindingOperations.DoNothing;
        }
    }
}
