// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        private Task MarkStoreOlderAsync(SyncRun run) => DispatchCurrentAsync(run, _state.MarkStoreOlder);

        private Task LeaveOlderStoreAsync(SyncRun run, CancellationTokenSource followerCts)
        {
            Cancel(followerCts);
            return MarkStoreOlderAsync(run);
        }

        // The engine joins when the store holds a snapshot of this version. The Studio checks the start.
        private Task JoinOrCheckAsync(SyncRun run)
        {
            if (run.AutoJoin) return AutoJoinAsync(run);

            return RunStartCheckAsync(run);
        }
    }
}
