// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Studio.Avalonia.Views.Texturing.Filters
{
    // Gives the brush of the curve of a channel: TextBrush for Master, RedBrush, GreenBrush, BlueBrush, and TextMutedBrush for Alpha.
    public sealed class ColorCurvesChannelToBrushConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not ColorCurvesChannel channel)
                return AvaloniaProperty.UnsetValue;

            var application = Application.Current;
            if (application != null && application.TryGetResource(KeyOf(channel), application.ActualThemeVariant, out var brush))
                return brush;

            return AvaloniaProperty.UnsetValue;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        public static string KeyOf(ColorCurvesChannel channel)
        {
            switch (channel)
            {
                case ColorCurvesChannel.Red:
                    return "RedBrush";
                case ColorCurvesChannel.Green:
                    return "GreenBrush";
                case ColorCurvesChannel.Blue:
                    return "BlueBrush";
                case ColorCurvesChannel.Alpha:
                    return "TextMutedBrush";
                default:
                    return "TextBrush";
            }
        }
    }
}
