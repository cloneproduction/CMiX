// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;
using CMiX.Core.Persistence;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Networking
{
    // Pushes the local state, pulls the store state and checks the start. It lives as long as the peer.
    internal sealed class PushPull
    {
        private readonly ISyncTarget _target;
        private readonly string _peerId;
        private readonly OutgoingQueue _outgoing;
        private readonly MessageApplier _applier;
        private readonly SyncDispatcher _dispatcher;
        private readonly SyncState _state;
        // One push, pull or check at a time, also over a restart.
        private readonly SemaphoreSlim _joinLock = new(1, 1);

        public PushPull(ISyncTarget target, string peerId, OutgoingQueue outgoing, MessageApplier applier, SyncDispatcher dispatcher, SyncState state)
        {
            _target = target;
            _peerId = peerId;
            _outgoing = outgoing;
            _applier = applier;
            _dispatcher = dispatcher;
            _state = state;
        }

        // The engine joins and tries again. The Studio checks the start one time.
        public async Task JoinOnFirstConnectAsync(SyncRun run)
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
                    // The store check watches a store of another version.
                    if (!_state.IsStoreOlder && !_state.IsUpdateNeeded)
                        await run.Step(AutoJoinAsync(run)).ConfigureAwait(false);
                    if (_state.IsJoined)
                        return;

                    await backoff.WaitAsync(ct).ConfigureAwait(false);
                }
                else
                {
                    await ConnectionEvent.WaitAsync(store, wake => backoff.WaitAsync(wake, ct)).ConfigureAwait(false);
                }
            }
        }

        // The engine joins when the store holds a snapshot of this version. The Studio checks the start.
        public Task JoinOrCheckAsync(SyncRun run)
        {
            if (run.AutoJoin)
                return AutoJoinAsync(run);

            return RunStartCheckAsync(run);
        }

        // Pull: adopt the store state, then follow the stream.
        public Task PullAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => AdoptStoreAsync(run));

        // Push: publish the local state as the new store state, then follow the stream.
        public async Task PushAsync(SyncRun run)
        {
            if (!_state.IsWriter)
            {
                await _dispatcher.DispatchAsync(() => _state.ErrorMessage = "This peer does not write.").ConfigureAwait(false);
                return;
            }

            if (run is null)
                return;

            await RunUnderJoinLockAsync(run, () => PushLockedAsync(run)).ConfigureAwait(false);
        }

        // Pushes again after a push that failed. Under the lock, a push that ended well in the meantime is not repeated.
        public Task PushPendingAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => IsRetryNeeded(run) ? PushLockedAsync(run) : Task.CompletedTask);

        // Under the lock, the join or the push that runs ends first.
        public Task PushWhenJoinedAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => IsJoinedWriter() ? PushLockedAsync(run) : Task.CompletedTask);

        private bool IsJoinedWriter() => _state.IsJoined && _state.IsWriter;

        private bool IsRetryNeeded(SyncRun run) => run.IsPushPending && IsJoinedWriter();

        // The re-join after a trim. The follower stop and the activity come before the shortcut.
        public Task RejoinAfterGapAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => RejoinLockedAsync(run));

        // The store no longer holds the state of this peer. It keeps its project, and the user pushes or pulls.
        public Task LeaveJoinedAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => LeaveJoinedLockedAsync(run));

        // Position is the stream position the peer keeps when it is already in sync.
        public async Task<StartEvaluation> EvaluateStartAsync(ISyncStore store)
        {
            var snapshot = await store.ReadSnapshotAsync().ConfigureAwait(false);
            var tail = await store.ReadTailAsync().ConfigureAwait(false);

            switch (SyncRules.DataOf(snapshot?.Protocol))
            {
                case StoreData.Empty:
                    return new StartEvaluation(tail == StreamPosition.Zero ? StartCheck.PushSilently : StartCheck.NotInSync, tail);
                case StoreData.Newer:
                    return new StartEvaluation(StartCheck.UpdateNeeded, tail);
                case StoreData.Older:
                    return new StartEvaluation(StartCheck.OlderStore, tail);
            }

            // Entries after the snapshot are edits the local state does not have.
            if (tail > snapshot.StreamId)
                return new StartEvaluation(StartCheck.NotInSync, tail);

            var local = await _dispatcher.DispatchAsync(() => _target.Capture()).ConfigureAwait(false);
            var stored = MessageApplier.DecodeModel(snapshot);
            var same = ProjectStateHash.Compute(local) == ProjectStateHash.Compute(stored);
            return new StartEvaluation(same ? StartCheck.AlreadyInSync : StartCheck.NotInSync, snapshot.StreamId);
        }

        // The engine joins by itself. Under the lock, a peer that is joined already does nothing.
        private Task AutoJoinAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => _state.IsJoined ? Task.CompletedTask : AdoptStoreAsync(run));

        private async Task LeaveJoinedLockedAsync(SyncRun run)
        {
            if (!_state.IsJoined)
                return;

            // The retry of the push replaces the store.
            if (run.IsPushPending)
                return;

            // A push can have ended since the store check.
            if (!await IsStoreDifferentAsync(run).ConfigureAwait(false))
                return;

            // The reads come before the stop, so a read that fails leaves the follower running.
            var protocol = await run.Step(run.Store.ReadSnapshotProtocolAsync()).ConfigureAwait(false);
            await run.Follower.StopAsync().ConfigureAwait(false);

            switch (SyncRules.DataOf(protocol))
            {
                case StoreData.Newer:
                    await run.DispatchAsync(_state.MarkUpdateNeeded).ConfigureAwait(false);
                    break;
                case StoreData.Older:
                    await run.DispatchAsync(_state.MarkStoreOlder).ConfigureAwait(false);
                    break;
                default:
                    await run.DispatchAsync(_state.MarkNotInSync).ConfigureAwait(false);
                    break;
            }
        }

        private async Task<bool> IsStoreDifferentAsync(SyncRun run)
        {
            var positions = await run.Step(StorePositions.ReadAsync(run.Store, _state)).ConfigureAwait(false);
            return positions.IsDifferentFrom(_state.LastAppliedId);
        }

        private async Task RejoinLockedAsync(SyncRun run)
        {
            await run.Follower.StopAsync().ConfigureAwait(false);
            await SetActivityAsync(SyncPhase.Joining).ConfigureAwait(false);

            var snapshotId = await run.Step(run.Store.ReadSnapshotIdAsync()).ConfigureAwait(false);

            // The follower recovery applied the snapshot already, so only replay from the position.
            if (snapshotId != StreamPosition.Zero && snapshotId <= _state.LastAppliedId)
            {
                await run.Step(_applier.ReplayAsync(run, _state.LastAppliedId)).ConfigureAwait(false);

                await FinishJoinAsync(run).ConfigureAwait(false);
                return;
            }

            await ApplyStoreStateAsync(run).ConfigureAwait(false);
        }

        // The caller holds the join lock.
        private async Task AdoptStoreAsync(SyncRun run)
        {
            await run.Follower.StopAsync().ConfigureAwait(false);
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
                    await run.DispatchAsync(_state.MarkUpdateNeeded).ConfigureAwait(false);
                    return;
                case StoreData.Older:
                    await run.DispatchAsync(_state.MarkStoreOlder).ConfigureAwait(false);
                    return;
            }

            var tail = await run.Step(store.ReadTailAsync()).ConfigureAwait(false);

            var isOlderData = IsOlderData(tail);

            if (snapshot is not null && isOlderData)
            {
                await LoadAndPushAsync(run, snapshot).ConfigureAwait(false);
            }
            else if (snapshot is not null)
            {
                await LoadAsync(run, snapshot).ConfigureAwait(false);
            }
            else if (tail != StreamPosition.Zero)
            {
                await run.Step(run.DispatchAsync(() => _state.LastAppliedId = StreamPosition.Zero)).ConfigureAwait(false);
                await run.Step(_applier.ReplayAsync(run, StreamPosition.Zero)).ConfigureAwait(false);
            }
            // The store is empty: a writer pushes its state.
            else if (_state.IsWriter)
            {
                if (_state.IsUpdateNeeded)
                    return;

                await SetActivityAsync(SyncPhase.Pushing).ConfigureAwait(false);
                await run.Step(PushCoreAsync(run)).ConfigureAwait(false);
            }
            // The store is empty: a non-writer follows the stream from the start.
            else
            {
                await run.Step(run.DispatchAsync(() =>
                {
                    _state.LastAppliedId = StreamPosition.Zero;
                    _state.TailId = StreamPosition.Zero;
                })).ConfigureAwait(false);
            }

            await FinishJoinAsync(run).ConfigureAwait(false);
        }

        // The store went back below the position of a writer, so an engine can hold a newer project.
        private bool IsOlderData(StreamPosition tail)
            => _state.IsWriter && SyncRules.IsBehindTail(tail, _state.LastAppliedId, _state.LastAppliedId);

        private async Task LoadAsync(SyncRun run, Snapshot snapshot)
        {
            var model = MessageApplier.DecodeModel(snapshot);
            await run.Step(run.DispatchAsync(() => _applier.ApplySnapshot(model, snapshot.StreamId))).ConfigureAwait(false);
            await run.Step(_applier.ReplayAfterSnapshotAsync(run, snapshot.StreamId)).ConfigureAwait(false);
        }

        // The push comes before any edit, so it reaches an engine that holds a newer project.
        private async Task LoadAndPushAsync(SyncRun run, Snapshot snapshot)
        {
            var position = _state.LastAppliedId;
            try
            {
                await LoadAsync(run, snapshot).ConfigureAwait(false);
                await SetActivityAsync(SyncPhase.Pushing).ConfigureAwait(false);
                await run.Step(PushCoreAsync(run)).ConfigureAwait(false);
            }
            // The position goes back, so the next pull or start check pushes again.
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await run.DispatchAsync(() =>
                {
                    _state.LastAppliedId = position;
                    _state.MarkNotInSync();
                }).ConfigureAwait(false);
                throw;
            }
        }

        // The caller holds the join lock.
        private async Task PushLockedAsync(SyncRun run)
        {
            if (_state.IsUpdateNeeded)
                return;

            run.IsPushPending = true;
            await run.Follower.StopAsync().ConfigureAwait(false);
            await SetActivityAsync(SyncPhase.Pushing).ConfigureAwait(false);
            try
            {
                await run.Step(PushCoreAsync(run)).ConfigureAwait(false);
            }
            // Connected, so no reconnect repeats the push. The user decides.
            catch (Exception ex) when (ex is not OperationCanceledException && _state.IsJoined && run.Store.IsConnected)
            {
                await run.DispatchAsync(_state.MarkNotInSync).ConfigureAwait(false);
                throw;
            }

            await FinishJoinAsync(run).ConfigureAwait(false);
        }

        // Push order: discard and idle the queue, the full model as one entry, the snapshot, the trim.
        private async Task PushCoreAsync(SyncRun run)
        {
            var store = run.Store;

            // The model holds every queued edit. An append in flight must land before the snapshot entry.
            _outgoing.Discard();
            await run.Step(_outgoing.IdleAsync(run.Cts.Token)).ConfigureAwait(false);

            var model = await run.Step(_dispatcher.DispatchAsync(() =>
            {
                // One action, so an edit is in the model or in the queue, never in both.
                _outgoing.Discard();
                return _target.Capture();
            })).ConfigureAwait(false);

            var envelope = MessageEnvelope.Of(_peerId, new MessageProjectSnapshot(Guid.NewGuid(), model));
            var id = await run.Step(store.AppendAsync(MessagePackSerialization.Serialize(envelope))).ConfigureAwait(false);

            var writer = new SnapshotWriter(store, _peerId);
            await run.Step(writer.WriteAsync(model, id)).ConfigureAwait(false);

            // The trim comes after the snapshot, so a late engine finds it.
            await run.Step(writer.TrimAsync(id, id)).ConfigureAwait(false);

            await run.DispatchAsync(() =>
            {
                _state.LastSentId = id;
                _state.LastAppliedId = id;
                _state.TailId = id;
                _state.SentMessages++;
            }).ConfigureAwait(false);
        }

        // Runs under the join lock. NotInSync leaves the peer blocked until the user pushes or pulls.
        private Task RunStartCheckAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => CheckStartLockedAsync(run));

        private async Task CheckStartLockedAsync(SyncRun run)
        {
            // A check queued after a join does nothing.
            if (_state.IsJoined)
                return;

            await SetActivityAsync(SyncPhase.Checking).ConfigureAwait(false);
            var result = await run.Step(EvaluateStartAsync(run.Store)).ConfigureAwait(false);

            // The activity clears before the check acts, and again in the finally of the lock.
            await SetActivityAsync(null).ConfigureAwait(false);

            switch (result.Check)
            {
                case StartCheck.PushSilently:
                    await PushLockedAsync(run).ConfigureAwait(false);
                    break;
                case StartCheck.NotInSync:
                    await run.DispatchAsync(_state.MarkNotInSync).ConfigureAwait(false);
                    break;
                case StartCheck.UpdateNeeded:
                    await run.DispatchAsync(_state.MarkUpdateNeeded).ConfigureAwait(false);
                    break;
                case StartCheck.OlderStore:
                    await run.DispatchAsync(_state.MarkStoreOlder).ConfigureAwait(false);
                    break;
                // The projects are equal, but an engine can hold a newer one.
                case StartCheck.AlreadyInSync when IsOlderData(result.Position):
                    await PushLockedAsync(run).ConfigureAwait(false);
                    break;
                default:
                    await run.Follower.StopAsync().ConfigureAwait(false);
                    await run.DispatchAsync(() =>
                    {
                        // The projects are equal, so a waiting edit is in both or in neither.
                        _outgoing.Discard();
                        _state.LastAppliedId = result.Position;
                        _state.TailId = result.Position;
                        MarkJoined(run);
                    }).ConfigureAwait(false);
                    break;
            }
        }

        private Task FinishJoinAsync(SyncRun run) => run.DispatchAsync(() => MarkJoined(run));

        // Ends a join or a push: no push is pending, ErrorMessage clears, IsJoined is true, then the follower starts.
        private void MarkJoined(SyncRun run)
        {
            run.IsPushPending = false;
            _state.ErrorMessage = string.Empty;
            _state.ClearStoreOlder();
            _state.ClearUpdateNeeded();
            _state.IsJoined = true;
            run.Follower.Start();
        }

        private async Task RunUnderJoinLockAsync(SyncRun run, Func<Task> body)
        {
            if (!await WaitJoinLockAsync(run.Cts.Token).ConfigureAwait(false))
                return;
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
                await run.DispatchAsync(() => _state.ErrorMessage = ex.Message).ConfigureAwait(false);
            }
            finally
            {
                try
                {
                    // The activity clears first, then the lock releases.
                    await SetActivityAsync(null).ConfigureAwait(false);
                    await run.DispatchAsync(() => ResumeFollower(run)).ConfigureAwait(false);
                }
                finally
                {
                    _joinLock.Release();
                }
            }
        }

        // A join or a push that failed stopped the reading of a joined peer.
        private void ResumeFollower(SyncRun run)
        {
            if (_state.IsJoined)
                run.Follower.Resume();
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

        private Task SetActivityAsync(SyncPhase? activity)
            => _dispatcher.DispatchAsync(() => _state.SetActivity(activity));
    }
}
