// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// How the bits of one PCM sample hold its value.
internal enum PcmSampleKind
{
    SignedInteger,
    UnsignedInteger,
    Float,
    // G.711 A-law, 8 bits.
    ALaw,
    // G.711 mu-law, 8 bits.
    MuLaw,
}
