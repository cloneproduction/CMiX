// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace CMiX.UI.Language;

// The first value is a bound value, the second is the table of the application.
// With a sentence as the parameter, the value goes into the sentence. With no parameter, the value is the English text.
internal sealed class ValueAndTextTableToTextConverter : IMultiValueConverter
{
    public static ValueAndTextTableToTextConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        var value = values[0];
        if (value is null or UnsetValueType)
            return null;

        var table = values[1] as TextTable ?? TextTable.English;
        if (parameter is string sentence)
            return string.Format(CultureInfo.CurrentCulture, table.Of(sentence), value);

        if (value is string english)
            return table.Of(english);

        return value;
    }
}
