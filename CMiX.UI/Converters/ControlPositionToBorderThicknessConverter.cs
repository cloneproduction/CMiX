// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.UI.Panels;

namespace CMiX.UI.Converters
{
    // The edges of the outline that a control keeps, from its position and the Stitched flag of its group. A control outside a
    // stitched group keeps the full outline. Inside one, each control keeps its trailing edge, the first keeps its leading edge too.
    public class ControlPositionToBorderThicknessConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count != 2 || values[0] is not ControlPosition position)
                return BindingOperations.DoNothing;

            if (Application.Current?.TryFindResource("OutlineThickness", out var resource) != true || resource is not Thickness outline)
                return BindingOperations.DoNothing;

            if (values[1] is not true)
                return outline;

            var line = outline.Top;
            return position switch
            {
                ControlPosition.None => new Thickness(0, line, line, line),
                ControlPosition.Right => new Thickness(0, line, line, line),
                ControlPosition.Middle => new Thickness(line, 0, line, line),
                ControlPosition.Bottom => new Thickness(line, 0, line, line),
                _ => outline,
            };
        }
    }
}
