// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using CoreCurveModulator = CMiX.Core.Modulation.Modulators.CurveModulator;
using CoreLFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // Gives the playhead of a Curve or an LFO modulator from the time of the clock of the Studio (the first value) and the modulator (the second).
    // The other values only make the binding read it again when they change.
    public class CurvePlayheadConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count < 2 || values[0] is not double elapsedMilliseconds)
                return double.NaN;

            if (values[1] is CoreCurveModulator curve)
                return curve.PlayheadAt(elapsedMilliseconds);
            if (values[1] is CoreLFOModulator lfo)
                return lfo.PlayheadAt(elapsedMilliseconds);
            return double.NaN;
        }
    }
}
