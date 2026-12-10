// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Core.Networking.Status
{
    // The text of a phase. The engine patch reads it through SyncPeer.Status.
    public static class SyncPhaseText
    {
        public static string Of(SyncPhase phase) => phase switch
        {
            SyncPhase.NotStarted => "Not started",
            SyncPhase.Connecting => "Connecting",
            SyncPhase.Reconnecting => "Reconnecting",
            SyncPhase.Checking => "Checking",
            SyncPhase.Joining => "Joining",
            SyncPhase.Pushing => "Pushing",
            SyncPhase.NotInSync => "Not in sync",
            SyncPhase.Connected => "Connected",
            SyncPhase.UpdateNeeded => "Update needed",
            SyncPhase.OlderStore => "Older data in Redis",
            _ => throw new ArgumentOutOfRangeException(nameof(phase))
        };
    }
}
