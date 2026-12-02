// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The space a color step runs in, or converts from and to. The order matches the switch of CMiXColorSpaceMath.sdsl.
public enum ColorSpace
{
    RGB,
    HSV,
    HSL,
    CMYK,
    Oklab
}
