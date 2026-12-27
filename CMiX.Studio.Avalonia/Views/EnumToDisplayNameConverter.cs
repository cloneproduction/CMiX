// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.Core.Factories;

namespace CMiX.Studio.Avalonia.Views;

// The text of an enum value for the table of words: BlendMode|Color Burn. The part before the line is the context, the name of the enum.
// Use it only inside {ui:Text ...}, which does not show the context. Any other value keeps its ToString.
public class EnumToDisplayNameConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is Enum enumValue)
            return $"{enumValue.GetType().Name}|{TypeDisplayName.OfValue(enumValue)}";

        return value?.ToString();
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
