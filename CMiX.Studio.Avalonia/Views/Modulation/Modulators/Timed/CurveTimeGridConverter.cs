// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using CMiX.Core.Tempo;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Graphs;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // Gives the grid of the graph of a Curve modulator from its Timebase, its BeatIndex and its Seconds.
    // In Beats the length is one beat at BeatIndex 0, doubled by each step up.
    public class CurveTimeGridConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count < 3 || values[0] is not Timebase timebase || values[1] is not int beatIndex || values[2] is not float seconds)
                return AvaloniaProperty.UnsetValue;

            if (timebase == Timebase.Seconds)
                return TimeGrid.Seconds(seconds);
            return TimeGrid.Beats(Math.Pow(2, beatIndex));
        }
    }
}
