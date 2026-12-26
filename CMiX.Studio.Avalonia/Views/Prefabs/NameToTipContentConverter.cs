// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.UI.Popups.Frames;

namespace CMiX.Studio.Avalonia.Views.Prefabs;

// Gives the tooltip of a name that can be trimmed: the title "Name" and the whole name. No name, no tooltip.
public sealed class NameToTipContentConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string name || name.Length == 0)
            return null;

        return new TipContent("Name", Description: name);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
