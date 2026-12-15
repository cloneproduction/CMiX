// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Texturing.Filters;
using CoreColorCurves = CMiX.Core.Texturing.Filters.ColorCurves;

namespace CMiX.Studio.Avalonia.Views.Texturing.Filters
{
    // Gives the curves of the four channels that the editor does not edit. The binding values are the filter and its Channel.
    public sealed class ColorCurvesGhostsConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count < 2 || values[0] is not CoreColorCurves filter || values[1] is not ColorCurvesChannel channel)
                return AvaloniaProperty.UnsetValue;

            return GhostsOf(filter, channel);
        }

        public static IReadOnlyList<GenericValue<Curve>> GhostsOf(CoreColorCurves filter, ColorCurvesChannel channel) =>
            Enum.GetValues<ColorCurvesChannel>()
                .Where(other => other != channel)
                .Select(filter.CurveOf)
                .ToList();
    }
}
