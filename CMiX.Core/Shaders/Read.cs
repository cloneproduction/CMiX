// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Shaders;

public enum Read
{
    Luma,
    Red,
    Green,
    Blue,
    Alpha,
    Hue,
    Saturation,
    Value,
    Lightness,
    Cyan,
    Magenta,
    Yellow,
    Black,
    [Description("Oklab Lightness")]
    OklabL,
    Max,
    Average,
    Length
}
