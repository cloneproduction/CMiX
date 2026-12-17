// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Editing;
using CMiX.UI.Controls.Curves;
using CoreEasing = CMiX.Core.Tempo.Easing;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // Gives the graph of an LFO from its Wave Type (the first value) and its Easing (the second).
    // The other values only make the binding read it again when they change.
    // The graph clips a value out of 0 to 1, as an easing such as Back or Elastic gives.
    public class WaveCurveConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count < 2 || values[0] is not WaveType waveType || values[1] is not CoreEasing easing)
                return AvaloniaProperty.UnsetValue;

            var points = CurveEditSync.PointsOf(WaveCurve.Of(waveType, easing))
                .Select(point => point with { Y = Math.Clamp(point.Y, 0f, 1f) })
                .ToList();
            var curve = CurveEdit.Identity();
            curve.Load(points);
            return curve;
        }
    }
}
