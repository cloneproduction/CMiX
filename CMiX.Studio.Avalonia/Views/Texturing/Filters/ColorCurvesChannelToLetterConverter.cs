// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Studio.Avalonia.Views.Texturing.Filters
{
    // Gives the letter of a channel on its button: M, R, G, B or A. The tooltip shows the full name.
    public sealed class ColorCurvesChannelToLetterConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not ColorCurvesChannel channel)
                return AvaloniaProperty.UnsetValue;

            return LetterOf(channel);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        public static string LetterOf(ColorCurvesChannel channel)
        {
            switch (channel)
            {
                case ColorCurvesChannel.Red:
                    return "R";
                case ColorCurvesChannel.Green:
                    return "G";
                case ColorCurvesChannel.Blue:
                    return "B";
                case ColorCurvesChannel.Alpha:
                    return "A";
                default:
                    return "M";
            }
        }
    }
}
