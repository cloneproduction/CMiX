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
    // The edges of the outline that a control keeps, from its position, the Stitched flag of its group and, as a third value,
    // its column position. A control outside a stitched group keeps the full outline. Inside one, each control keeps its right
    // and bottom edges, the first of its row keeps its left edge and a control of the first row keeps its top edge.
    public class ControlPositionToBorderThicknessConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count < 2 || values[0] is not ControlPosition position)
                return BindingOperations.DoNothing;

            if (Application.Current?.TryFindResource("OutlineThickness", out var resource) != true || resource is not Thickness outline)
                return BindingOperations.DoNothing;

            var stitched = values[1] is true;
            var column = ControlPosition.All;
            if (values.Count > 2 && values[2] is ControlPosition columnPosition)
                column = columnPosition;

            return ControlPositionRules.EdgesOf(position, stitched, column, outline.Top);
        }
    }
}
