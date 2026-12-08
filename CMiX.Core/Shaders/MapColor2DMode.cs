// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The two values of a pixel that Map Color 2D reads. The order matches the switch of CMiXMapColor2D_TextureFX.sdsl.
public enum MapColor2DMode
{
    HueSaturation,
    HueValue,
    SaturationValue,
    Tone,
    RedBlue
}
