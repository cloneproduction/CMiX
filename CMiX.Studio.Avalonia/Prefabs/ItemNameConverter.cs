// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace CMiX.Studio.Avalonia.Prefabs;

// The values are the name, the item and the table of the application. The table only starts a new conversion:
// ItemNames reads the same table.
internal sealed class ItemNameConverter : IMultiValueConverter
{
    public static ItemNameConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values[0] is null or UnsetValueType)
            return null;

        return ItemNames.Of(values[0] as string, values[1]);
    }
}
