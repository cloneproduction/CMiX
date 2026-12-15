// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace CMiX.Studio.Avalonia.Tempo
{
    // Gives the length in beats of the BeatIndex of a beat modulator: one beat at 0, doubled by each step up.
    public class BeatIndexToBeatsConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not int beatIndex)
                return AvaloniaProperty.UnsetValue;

            return Math.Pow(2, beatIndex);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
