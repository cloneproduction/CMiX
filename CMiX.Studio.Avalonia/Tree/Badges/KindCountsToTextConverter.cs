// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Data.Converters;

namespace CMiX.Studio.Avalonia.Tree.Badges;

// The first value is one KindCount or a list of them, and gives one line for each.
// The second value is the table of words of the application, so the text changes with the language.
public sealed class KindCountsToTextConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        return values[0] switch
        {
            KindCount count => count.Description,
            IEnumerable<KindCount> counts => string.Join(Environment.NewLine, counts.Select(count => count.Description)),
            _ => null
        };
    }
}
