// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Shaders;

// The transfer curve of Convert Color Space. The order matches the switch of CMiXConvertColorSpace_TextureFX.sdsl.
public enum TransferCurve
{
    Gamma,
    [Description("sRGB")]
    SRgb
}
