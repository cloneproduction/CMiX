// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Curves
{
    // One point of a curve: X and Y from 0 to 1. Bend from -1 to 1 bends the segment after a Corner point in time; 0 is linear.
    public sealed record CurvePoint(float X, float Y, CurvePointShape Shape, float Bend);
}
