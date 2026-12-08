// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// How Sharpen combines the detail with the input. The order matches the switch of CMiXSharpen_TextureFX.sdsl.
public enum SharpenCombine
{
    Add,
    Multiply
}
