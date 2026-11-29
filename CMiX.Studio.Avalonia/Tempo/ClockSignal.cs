// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tempo
{
    // The state of the input that a follower reads. On Lost the last tempo stays and the beat keeps running.
    public enum ClockSignal
    {
        Locked,
        Lost
    }
}
