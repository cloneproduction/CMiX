// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tempo
{
    // Who has the authority over the tempo and the phase. Each clock source declares one role.
    public enum TempoRole
    {
        Owner,
        Peer,
        Follower
    }
}
