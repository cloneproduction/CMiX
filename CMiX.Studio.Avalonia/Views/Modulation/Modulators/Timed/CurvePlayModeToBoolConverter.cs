// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.Core.Modulation.Modulators;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // Turns the play mode of a Curve modulator into the state of the Once toggle: Once is on, Loop is off.
    public class CurvePlayModeToBoolConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not CurvePlayMode mode)
                return BindingOperations.DoNothing;
            return mode == CurvePlayMode.Once;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not bool isOnce)
                return BindingOperations.DoNothing;
            if (isOnce)
                return CurvePlayMode.Once;
            return CurvePlayMode.Loop;
        }
    }
}
