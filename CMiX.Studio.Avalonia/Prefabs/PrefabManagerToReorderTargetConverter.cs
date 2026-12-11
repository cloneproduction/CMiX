// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.Prefabs
{
    // Each view of a list gets its own reorder target. A value that is not a list gives none.
    public sealed class PrefabManagerToReorderTargetConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is PrefabManager list)
                return new ManagerReorder(list.ManagerData, list.MoveItem);

            return null;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return BindingOperations.DoNothing;
        }
    }
}
