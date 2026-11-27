// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorPicker
{
    /// <summary>A color in hue 0 to 360, saturation and value 0 to 1. A null H or S means a grey.</summary>
    public readonly record struct Hsv(double? H, double? S, double V);
}
