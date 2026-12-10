// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Status
{
    public enum SyncPhase
    {
        NotStarted,
        Connecting,
        Reconnecting,
        Checking,
        Joining,
        Pushing,
        NotInSync,
        Connected,
        UpdateNeeded,
        OlderStore
    }
}
