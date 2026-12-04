// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.ColorMath
{
    // Hue 0 to 360, saturation and value 0 to 1.
    internal readonly record struct Hsv(double? H, double? S, double V);
}
