// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        // The stream was trimmed past the own position: the oldest entry is newer and the snapshot is ahead.
        private bool HasGap(StreamPosition snapshotId, StreamPosition? oldest)
            => snapshotId > LastAppliedId && oldest.HasValue && oldest.Value > LastAppliedId;

        private void StartFollower(SyncRun run)
        {
            if (run.Cts.IsCancellationRequested) return;

            var followerCts = CancellationTokenSource.CreateLinkedTokenSource(run.Cts.Token);
            var follower = new StreamFollower(run.Store, () => LastAppliedId, entries => ApplyEntriesAsync(run, entries),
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
            Volatile.Write(ref _recovering, true);
            try
            {
                await run.Step(DispatchCurrentAsync(run, () =>
                {
                    IsConnected = store.IsConnected;
                    OnPropertyChanged(nameof(Phase));
                    OnPropertyChanged(nameof(Status));
                })).ConfigureAwait(false);

                var snapshotId = await run.Step(store.ReadSnapshotIdAsync()).ConfigureAwait(false);
                if (snapshotId <= LastAppliedId) return;

                var oldest = await run.Step(store.ReadOldestAsync()).ConfigureAwait(false);
                if (!HasGap(snapshotId, oldest?.Id)) return;

                var snapshot = await run.Step(store.ReadSnapshotAsync()).ConfigureAwait(false);
                if (snapshot == null || snapshot.StreamId <= LastAppliedId) return;

                if (SyncProtocol.IsNewer(snapshot.Protocol))
                {
                    await LeaveForUpdateAsync(run, followerCts).ConfigureAwait(false);
                    return;
                }

                if (SyncProtocol.IsOlder(snapshot.Protocol))
                {
                    await LeaveOlderStoreAsync(run, followerCts).ConfigureAwait(false);
                    return;
                }

                var model = DecodeModel(snapshot);
                await DispatchCurrentAsync(run, () =>
                {
                    ApplySnapshotOnDispatcher(model, snapshot.StreamId);
                    AppliedMessages++;
                }).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _recovering, false);
            }
        }
    }
}
