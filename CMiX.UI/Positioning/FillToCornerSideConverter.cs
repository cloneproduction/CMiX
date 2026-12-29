// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace CMiX.UI.Positioning;

// Gives the corners of a fill that starts at the left of a surface. The values are the bounds of the fill, the bounds of the surface
// and the corners of the surface. The fill takes every corner of its place when the rest of the surface is narrower than the radius.
internal sealed class FillToCornerSideConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [Rect fill, Rect surface, CornerRadius corners])
            return CornerSide.Start;

        var radius = Math.Max(corners.TopRight, corners.BottomRight);
        return ControlPositionRules.SideNearEnd(CornerSide.Start, surface.Width - fill.Width, radius);
    }
}
