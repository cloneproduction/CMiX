// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        private void StartFollower(SyncRun run)
        {
            if (run.Cts.IsCancellationRequested) return;

            var followerCts = CancellationTokenSource.CreateLinkedTokenSource(run.Cts.Token);
            var follower = new StreamFollower(run.Store, () => _state.LastAppliedId, entries => _applier.ApplyEntriesAsync(run, entries),
                () => OnFollowerErrorAsync(run, followerCts), run.Timings);
            run.FollowerCts = followerCts;
            run.Follower = follower;
            run.FollowerTask = Task.Run(() => follower.RunAsync(followerCts.Token), followerCts.Token);
        }

        private async Task StopFollowerAsync(SyncRun run)
        {
            var cts = run.FollowerCts;
            var task = run.FollowerTask;
            run.FollowerCts = null;
            run.Follower = null;
            run.FollowerTask = null;
            if (cts == null) return;

            // The source is not disposed: Stop can still hold it, and a cancelled source costs nearly nothing.
            Cancel(cts);
            await WaitForAsync(task).ConfigureAwait(false);
        }

        // Recovery: apply the snapshot again only when the stream was trimmed past the own position.
        // A snapshot of another protocol cancels this follower: the loop ends when the recovery returns.
        private async Task OnFollowerErrorAsync(SyncRun run, CancellationTokenSource followerCts)
        {
            var store = run.Store;
            // The flag covers the whole recovery.
            _state.IsRecovering = true;
            try
            {
                await run.Step(run.DispatchAsync(() =>
                {
                    _state.IsConnected = store.IsConnected;
                    _state.NotifyPhase();
                })).ConfigureAwait(false);

                var snapshotId = await run.Step(store.ReadSnapshotIdAsync()).ConfigureAwait(false);
                if (snapshotId <= _state.LastAppliedId) return;

                var oldest = await run.Step(store.ReadOldestAsync()).ConfigureAwait(false);
                if (!SyncRules.HasGap(snapshotId, oldest?.Id, _state.LastAppliedId)) return;

                var snapshot = await run.Step(store.ReadSnapshotAsync()).ConfigureAwait(false);
                if (snapshot == null || snapshot.StreamId <= _state.LastAppliedId) return;

                switch (SyncRules.DataOf(snapshot.Protocol))
                {
                    case StoreData.Newer:
                        await LeaveForUpdateAsync(run, followerCts).ConfigureAwait(false);
                        return;
                    case StoreData.Older:
                        await LeaveOlderStoreAsync(run, followerCts).ConfigureAwait(false);
                        return;
                }

                var model = MessageApplier.DecodeModel(snapshot);
                await run.DispatchAsync(() =>
                {
                    _applier.ApplySnapshot(model, snapshot.StreamId);
                    _state.AppliedMessages++;
                }).ConfigureAwait(false);
            }
            finally
            {
                _state.IsRecovering = false;
            }
        }
    }
}
