// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorPicker
{
    // Hue 0 to 360, saturation and lightness 0 to 1.
    public readonly record struct Hsl(double? H, double? S, double L);
}
