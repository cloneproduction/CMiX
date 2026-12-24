// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Hap.Playback;

public enum PlayMode
{
    Loop,
    PingPong,
    [Description("Once Then Eject")]
    PlayOnceAndEject,
    [Description("Once Then Hold")]
    PlayOnceAndHold,
}
