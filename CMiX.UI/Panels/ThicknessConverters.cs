// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Data.Converters;

namespace CMiX.UI.Panels;

public static class ThicknessConverters
{
    // Turns an inset into a margin that reaches out by the same amount.
    public static readonly IValueConverter Outward =
        new FuncValueConverter<Thickness, Thickness>(inset => new Thickness(-inset.Left, -inset.Top, -inset.Right, -inset.Bottom));

    // Turns a gap into the margin of an entry with the gap below it.
    public static readonly IValueConverter GapBelow =
        new FuncValueConverter<double, Thickness>(gap => new Thickness(0, 0, 0, gap));

    // Turns a gap into the margin of a panel that puts the gap below its last entry outside the panel.
    public static readonly IValueConverter GapBelowOut =
        new FuncValueConverter<double, Thickness>(gap => new Thickness(0, 0, 0, -gap));
}
