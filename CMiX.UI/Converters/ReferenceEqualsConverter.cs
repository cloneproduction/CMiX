// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace CMiX.UI.Converters
{
    // True when the two values are the same object, for example an item and the selected item of its list.
    public sealed class ReferenceEqualsConverter : IMultiValueConverter
    {
        public static ReferenceEqualsConverter Instance { get; } = new ReferenceEqualsConverter();

        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count != 2 || values[0] == null)
                return false;

            return ReferenceEquals(values[0], values[1]);
        }
    }
}
