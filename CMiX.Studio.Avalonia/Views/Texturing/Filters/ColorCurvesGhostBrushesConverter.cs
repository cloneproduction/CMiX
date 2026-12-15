// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Studio.Avalonia.Views.Texturing.Filters
{
    // Gives the brushes of the ghosts in the order of ColorCurvesGhostsConverter.GhostsOf. The binding value is the Channel.
    // Red, Green and Blue get their brush. Master and Alpha get null, so the editor draws them gray.
    public sealed class ColorCurvesGhostBrushesConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not ColorCurvesChannel channel)
                return AvaloniaProperty.UnsetValue;

            return BrushesOf(channel);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        public static IReadOnlyList<IBrush?> BrushesOf(ColorCurvesChannel channel) =>
            Enum.GetValues<ColorCurvesChannel>()
                .Where(other => other != channel)
                .Select(GhostBrushOf)
                .ToList();

        private static IBrush? GhostBrushOf(ColorCurvesChannel channel)
        {
            if (channel == ColorCurvesChannel.Master || channel == ColorCurvesChannel.Alpha)
                return null;

            return ColorCurvesChannelToBrushConverter.BrushOf(channel);
        }
    }
}
