// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace CMiX.UI.Converters
{
    // Values: the item, then its list. A third value, the item count, makes the number update when the list changes.
    public class ItemToNumberConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count < 2 || values[1] is not IList list)
                return string.Empty;

            var index = list.IndexOf(values[0]);
            if (index < 0)
                return string.Empty;

            return (index + 1).ToString(culture);
        }
    }
}
