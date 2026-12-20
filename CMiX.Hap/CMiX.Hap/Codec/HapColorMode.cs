// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// The branch of the shader that turns the planes into RGBA.
public enum HapColorMode
{
    // The sRGB format of the texture does the decode. No shader math.
    None,
    // YCoCg to RGB, then sRGB to linear. The alpha is 1.
    YCoCg,
    // As YCoCg, and the alpha comes from the BC4 plane.
    YCoCgWithAlphaPlane,
    // White, and the alpha comes from the BC4 plane.
    AlphaOnly,
    // The BC6H plane is linear already.
    Linear,
}
