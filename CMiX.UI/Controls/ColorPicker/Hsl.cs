// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorPicker
{
    /// <summary>A color in hue 0 to 360, saturation and lightness 0 to 1. A null H or S means a grey.</summary>
    public readonly record struct Hsl(double? H, double? S, double L);
}
