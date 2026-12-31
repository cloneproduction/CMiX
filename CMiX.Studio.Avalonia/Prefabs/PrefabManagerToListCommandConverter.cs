// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.Prefabs;

// All the views of a list get the same commands. A value that is not a list gives none.
public sealed class PrefabManagerToListCommandConverter : IValueConverter
{
    private readonly ConditionalWeakTable<PrefabManager, ListCommands> commands = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is PrefabManager list && parameter is ListAction action)
            return commands.GetValue(list, key => new ListCommands(key)).Of(action);

        return null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return BindingOperations.DoNothing;
    }
}
