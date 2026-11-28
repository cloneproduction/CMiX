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
    // The corners of a control from its position. The multi form also takes the Stitched flag and the column position:
    // in a stitched block only the outer corners of the block are round.
    public class ControlPositionToCornerRadiusConverter : IValueConverter, IMultiValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not ControlPosition position)
                return BindingOperations.DoNothing;

            var key = position switch
            {
                ControlPosition.Top => "CornerRadiusTop",
                ControlPosition.Bottom => "CornerRadiusBottom",
                ControlPosition.Left => "CornerRadiusLeft",
                ControlPosition.Right => "CornerRadiusRight",
                ControlPosition.All => "CornerRadiusAll",
                _ => "CornerRadiusNone",
            };

            return Application.Current?.TryFindResource(key, out var resource) == true ? resource : BindingOperations.DoNothing;
        }

        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count != 3 || values[0] is not ControlPosition position || values[2] is not ControlPosition columnPosition)
                return BindingOperations.DoNothing;

            if (Application.Current?.TryFindResource("CornerRadiusAll", out var resource) != true || resource is not CornerRadius round)
                return BindingOperations.DoNothing;

            var column = ControlPosition.All;
            if (values[1] is true)
                column = columnPosition;

            var top = ControlPositionRules.IsFirstOfColumn(position, column);
            var bottom = ControlPositionRules.IsLastOfColumn(position, column);
            var left = ControlPositionRules.IsFirstOfRow(position);
            var right = ControlPositionRules.IsLastOfRow(position);
            return new CornerRadius(
                top && left ? round.TopLeft : 0,
                top && right ? round.TopRight : 0,
                bottom && right ? round.BottomRight : 0,
                bottom && left ? round.BottomLeft : 0);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
