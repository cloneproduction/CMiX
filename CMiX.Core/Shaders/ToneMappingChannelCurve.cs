// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Shaders;

// The curve of Tone Mapping Channel on each channel. The order matches the switch of CMiXToneMappingChannel_TextureFX.sdsl.
public enum ToneMappingChannelCurve
{
    Linear,
    [Description("Filmic ALU")]
    FilmicAlu
}
