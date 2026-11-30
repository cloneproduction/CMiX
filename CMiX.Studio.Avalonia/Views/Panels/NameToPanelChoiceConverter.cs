// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views
{
    // The key of an area is the Name of a PanelChoice. A name that no choice has gives the Tree.
    public sealed class NameToPanelChoiceConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return PanelChoice.NamedOr(value as string, PanelChoice.Tree);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is PanelChoice choice)
                return choice.Name;

            return BindingOperations.DoNothing;
        }
    }
}
