// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        // Pull: adopt the store state, then follow the stream.
        public Task JoinAsync()
        {
            var run = Volatile.Read(ref _run);
            if (run == null) return Task.CompletedTask;

            return JoinAsync(run);
        }

        // Push: publish the local state as the new store state, then follow the stream.
        public Task PushAsync() => PushAsync(Volatile.Read(ref _run));

        private async Task OnConnectedAsync(SyncRun run)
        {
            if (!run.AutoJoin)
            {
                await RunStartCheckAsync(run).ConfigureAwait(false);
                return;
            }

            var store = run.Store;
            var ct = run.Cts.Token;

            // An engine has no user who repeats a failed join, so it tries again with a growing backoff.
            var backoff = new Backoff(run.Timings);
            while (!ct.IsCancellationRequested && !_state.IsJoined)
            {
                run.ThrowIfEnded();

                if (store.IsConnected)
                {
                    // The store check watches an older store.
                    if (!_state.IsStoreOlder)
                        await run.Step(AutoJoinAsync(run)).ConfigureAwait(false);
                    if (_state.IsJoined) return;

                    await backoff.WaitAsync(ct).ConfigureAwait(false);
                }
                else
                {
                    await WaitForConnectionEventAsync(store, wake => backoff.WaitAsync(wake, ct)).ConfigureAwait(false);
                }

                // The loop checks the run after every wait.
            }
        }

        private Task JoinAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => AdoptStoreAsync(run));

        // The engine joins by itself. Under the lock, a peer that is joined already does nothing.
        private Task AutoJoinAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => _state.IsJoined ? Task.CompletedTask : AdoptStoreAsync(run));

        // The re-join after a trim. The follower stop and the activity come before the shortcut.
        private Task RejoinAfterGapAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => RejoinLockedAsync(run));

        private async Task RejoinLockedAsync(SyncRun run)
        {
            await StopFollowerAsync(run).ConfigureAwait(false);
            await SetActivityAsync(SyncPhase.Joining).ConfigureAwait(false);

            var snapshotId = await run.Step(run.Store.ReadSnapshotIdAsync()).ConfigureAwait(false);

            // The follower recovery applied the snapshot already, so only replay from the position.
            if (snapshotId != StreamPosition.Zero && snapshotId <= _state.LastAppliedId)
            {
                await run.Step(ReplayAsync(run, _state.LastAppliedId)).ConfigureAwait(false);

                await FinishJoinAsync(run).ConfigureAwait(false);
                return;
            }

            await ApplyStoreStateAsync(run).ConfigureAwait(false);
        }

        // The caller holds the join lock.
        private async Task AdoptStoreAsync(SyncRun run)
        {
            await StopFollowerAsync(run).ConfigureAwait(false);
            await SetActivityAsync(SyncPhase.Joining).ConfigureAwait(false);
            await ApplyStoreStateAsync(run).ConfigureAwait(false);
        }

        // The caller holds the join lock and has stopped the follower.
        private async Task ApplyStoreStateAsync(SyncRun run)
        {
            var store = run.Store;
            var ct = run.Cts.Token;

            // The store state replaces the local one: discard the queue and wait for an append in flight.
            _outgoing.Discard();
            await run.Step(_outgoing.IdleAsync(ct)).ConfigureAwait(false);

            // Read the snapshot, then the tail.
            var snapshot = await run.Step(store.ReadSnapshotAsync()).ConfigureAwait(false);

            switch (SyncRules.DataOf(snapshot?.Protocol))
            {
                case StoreData.Newer:
                    await MarkUpdateNeededAsync(run).ConfigureAwait(false);
                    return;
                case StoreData.Older:
                    await MarkStoreOlderAsync(run).ConfigureAwait(false);
                    return;
            }

            var tail = await run.Step(store.ReadTailAsync()).ConfigureAwait(false);

            // Nothing to adopt: a writer pushes its state, a non-writer follows the stream from the start.
            if (snapshot == null && tail == StreamPosition.Zero)
            {
                if (_state.IsWriter && _state.IsUpdateNeeded) return;

                if (_state.IsWriter)
                    await run.Step(PushCoreAsync(run)).ConfigureAwait(false);
                else
                    await run.Step(DispatchCurrentAsync(run, () =>
                    {
                        _state.LastAppliedId = StreamPosition.Zero;
                        _state.TailId = StreamPosition.Zero;
                    })).ConfigureAwait(false);
            }
            else
            {
                var position = StreamPosition.Zero;
                if (snapshot != null)
                {
                    var model = DecodeModel(snapshot);
                    position = snapshot.StreamId;
                    await run.Step(DispatchCurrentAsync(run, () => ApplySnapshotOnDispatcher(model, position))).ConfigureAwait(false);
                }
                else
                {
                    await run.Step(DispatchCurrentAsync(run, () => _state.LastAppliedId = StreamPosition.Zero)).ConfigureAwait(false);
                }

                await run.Step(ReplayAsync(run, position)).ConfigureAwait(false);
            }

            await FinishJoinAsync(run).ConfigureAwait(false);
        }

        private async Task PushAsync(SyncRun run)
        {
            if (!_state.IsWriter)
            {
                await _dispatcher.DispatchAsync(() => _state.ErrorMessage = "This peer does not write.").ConfigureAwait(false);
                return;
            }

            if (run == null) return;

            await RunUnderJoinLockAsync(run, () => PushLockedAsync(run)).ConfigureAwait(false);
        }

        private async Task RunUnderJoinLockAsync(SyncRun run, Func<Task> body)
        {
            // Take the lock, check the run, then run the body.
            if (!await WaitJoinLockAsync(run.Cts.Token).ConfigureAwait(false)) return;
            try
            {
                run.ThrowIfEnded();

                await body().ConfigureAwait(false);
            }
            // A cancel ends in silence. Any other error goes to ErrorMessage.
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                await DispatchCurrentAsync(run, () => _state.ErrorMessage = ex.Message).ConfigureAwait(false);
            }
            finally
            {
                // The activity clears first, then the lock releases.
                await SetActivityAsync(null).ConfigureAwait(false);
                _joinLock.Release();
            }
        }

        // The caller holds the join lock.
        private async Task PushLockedAsync(SyncRun run)
        {
            if (_state.IsUpdateNeeded) return;

            await StopFollowerAsync(run).ConfigureAwait(false);
            await SetActivityAsync(SyncPhase.Pushing).ConfigureAwait(false);
            await run.Step(PushCoreAsync(run)).ConfigureAwait(false);

            await FinishJoinAsync(run).ConfigureAwait(false);
        }

        private Task FinishJoinAsync(SyncRun run) => DispatchCurrentAsync(run, () => MarkJoined(run));

        // Ends a join or a push: ErrorMessage clears, IsJoined is true, then the follower starts.
        private void MarkJoined(SyncRun run)
        {
            _state.ErrorMessage = string.Empty;
            _state.ClearStoreOlder();
            _state.IsJoined = true;
            StartFollower(run);
        }

        // Push order: discard and idle the queue, the full model as one entry, the snapshot, the trim.
        private async Task PushCoreAsync(SyncRun run)
        {
            var store = run.Store;

            // The model holds every queued edit. An append in flight must land before the snapshot entry.
            _outgoing.Discard();
            await run.Step(_outgoing.IdleAsync(run.Cts.Token)).ConfigureAwait(false);

            var model = await run.Step(_dispatcher.DispatchAsync(() => _target.Capture())).ConfigureAwait(false);

            var envelope = NewEnvelope(new MessageProjectSnapshot(Guid.NewGuid(), model));
            var id = await run.Step(store.AppendAsync(MessagePackSerialization.Serialize(envelope))).ConfigureAwait(false);

            var snapshot = new Snapshot(MessagePackSerialization.Serialize(model), id, _peerId, DateTime.UtcNow, SyncProtocol.Version);
            await run.Step(store.WriteSnapshotAsync(snapshot)).ConfigureAwait(false);

            // The trim comes after the snapshot, so a late engine finds it.
            await run.Step(store.TrimAsync(id)).ConfigureAwait(false);

            // The four state values change in one dispatched write.
            await DispatchCurrentAsync(run, () =>
            {
                _state.LastSentId = id;
                _state.LastAppliedId = id;
                _state.TailId = id;
                _state.SentMessages++;
            }).ConfigureAwait(false);
        }

        // Returns false when the peer stopped while the caller waited for the lock.
        private async Task<bool> WaitJoinLockAsync(CancellationToken ct)
        {
            try
            {
                await _joinLock.WaitAsync(ct).ConfigureAwait(false);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}
