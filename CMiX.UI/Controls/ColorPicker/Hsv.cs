// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorPicker
{
    // Hue 0 to 360, saturation and value 0 to 1.
    public readonly record struct Hsv(double? H, double? S, double V);
}
