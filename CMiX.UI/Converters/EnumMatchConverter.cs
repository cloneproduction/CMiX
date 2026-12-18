// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace CMiX.UI.Converters
{
    public sealed class EnumMatchConverter : IValueConverter
    {
        public static EnumMatchConverter Instance { get; } = new EnumMatchConverter();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Equals(value, parameter);
        }

        // A toggle that turns on gives its value. A toggle that turns off changes nothing, so a group of toggles keeps one value.
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is true && parameter is not null)
                return parameter;
            return BindingOperations.DoNothing;
        }
    }
}
