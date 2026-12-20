// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// The HAP clip types. The codec tag of the video track gives the type (HapCodecTag).
public enum HapType
{
    Hap,
    HapAlpha,
    HapQ,
    HapQAlpha,
    HapAlphaOnly,
    HapR,
    HapHdr,
}
