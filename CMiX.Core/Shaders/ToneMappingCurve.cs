// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The curve of Tone Mapping on the luminance. The order matches the switch of CMiXToneMapping_TextureFX.sdsl.
public enum ToneMappingCurve
{
    Reinhard,
    ReinhardModified,
    Exponential,
    Logarithmic
}
