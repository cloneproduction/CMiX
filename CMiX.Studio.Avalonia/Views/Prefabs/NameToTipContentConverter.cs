// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.UI.Language;
using CMiX.UI.Popups.Frames;

namespace CMiX.Studio.Avalonia.Views.Prefabs;

// Gives the tooltip of the name of an item that can be trimmed: the title "Name" and the whole shown name. No name, no tooltip.
// The values are the name, the item and the table of words, which refreshes the tooltip on a change of the language.
public sealed class NameToTipContentConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values[0] is not string name || name.Length == 0)
            return null;

        return new TipContent(UiText.Of("Name"), Description: ItemNames.Of(name, values[1]));
    }
}
