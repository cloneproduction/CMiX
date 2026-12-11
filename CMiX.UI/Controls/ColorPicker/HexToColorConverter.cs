// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using CMiX.UI.Values;


namespace CMiX.UI.Controls.ColorPicker
{
    internal class HexToColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var hexCode = System.Convert.ToString(value);
            if (hexCode == null)
                return null;

            try
            {
                return Color.Parse(hexCode);
            }
            catch
            {
                return null;
            }
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            // Always hex: Color.ToString gives a name such as "White", and the changed text records an edit.
            if (value is Color color)
                return ValueText.Format(color);

            return System.Convert.ToString(value);
        }
    }
}
