// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Shaders;

public enum SampleMode
{
    NearestNeighbor,
    Linear,
    [Description("Cubic B-Spline")]
    CubicBSpline,
    [Description("Cubic Catmull-Rom")]
    CubicCatmullRom
}
