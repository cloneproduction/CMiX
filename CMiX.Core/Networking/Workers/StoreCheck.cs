// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // Writes the key of this peer and reads the stream tail, the snapshot position and, when asked,
    // the peer list, once per interval. Then it reacts to what it found.
    internal sealed class StoreCheck
    {
        private readonly SyncRun _run;
        private readonly SyncState _state;
        private readonly PushPull _pushPull;
        private readonly string _peerId;
        private readonly Func<IReadOnlyDictionary<string, string>> _fields;

        // The reaction to the last check. A re-join can take longer than the peer key lives.
        private Task _reaction = Task.CompletedTask;

        public StoreCheck(SyncRun run, SyncState state, PushPull pushPull, string peerId, Func<IReadOnlyDictionary<string, string>> fields)
        {
            _run = run;
            _state = state;
            _pushPull = pushPull;
            _peerId = peerId;
            _fields = fields;
        }

        // Ends when the loop and its last reaction have ended. A cancel of the run is the normal end.
        public async Task RunAsync()
        {
            try
            {
                await CheckAsync().ConfigureAwait(false);
            }
            finally
            {
                await SyncRun.WaitForAsync(_reaction).ConfigureAwait(false);
            }
        }

        private async Task CheckAsync()
        {
            var ct = _run.Cts.Token;
            var store = _run.Store;
            var timings = _run.Timings;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await store.WritePeerAsync(_peerId, _fields(), timings.PeerTimeToLive).ConfigureAwait(false);
                    // One reaction at a time. Until it ends, the loop only keeps the peer key alive.
                    if (_reaction.IsCompleted)
                        await ReadAndReactAsync(store).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Debug.WriteLine(ex);
                }

                await _run.StoreCheckWake.WaitAsync(timings.StoreCheckInterval, ct).ConfigureAwait(false);
            }
        }

        private async Task ReadAndReactAsync(ISyncStore store)
        {
            var positions = await StorePositions.ReadAsync(store, _state).ConfigureAwait(false);
            var peers = _state.ListPeersEnabled ? await store.ListPeersAsync().ConfigureAwait(false) : null;
            _reaction = Task.Run(() => ReactAsync(positions, peers));
        }

        private async Task ReactAsync(StorePositions positions, IReadOnlyList<PeerInfo> peers)
        {
            var gap = false;
            var behindTail = false;
            await _run.DispatchAsync(() =>
            {
                behindTail = _state.IsJoined && positions.IsBehindTail(_state.LastAppliedId);
                // The tail of another store is the true one. Every other result only moves it up.
                if (positions.Tail > _state.TailId || behindTail) _state.TailId = positions.Tail;
                if (peers != null) _state.ReplacePeers(peers);
                var isDifferent = _state.IsJoined && positions.IsDifferentFrom(_state.LastAppliedId);
                // The recovery sees the same gap, so the check skips while it runs.
                gap = isDifferent && !_run.IsRecovering;
                if (!isDifferent) ShowConnection();

                // The store lost the snapshot, for example after a restart. The writer makes a new one.
                if (_state.IsJoined && !isDifferent && positions.SnapshotID == StreamPosition.Zero)
                    _run.Compactor?.Request();
            }).ConfigureAwait(false);

            // A writer can have pushed since the last store check.
            if (_state.IsStoreOlder || _state.IsUpdateNeeded)
            {
                await JoinAfterVersionChangeAsync().ConfigureAwait(false);
                return;
            }

            // After the store check: a writer keeps its project and leaves. A reader joins again, with the full join when it is behind the tail.
            if (!gap) return;

            if (_state.IsWriter)
                await LeaveJoinedAsync().ConfigureAwait(false);
            else if (behindTail)
                await _pushPull.PullAsync(_run).ConfigureAwait(false);
            else
                await _pushPull.RejoinAfterGapAsync(_run).ConfigureAwait(false);
        }

        private async Task LeaveJoinedAsync()
        {
            await _pushPull.LeaveJoinedAsync(_run).ConfigureAwait(false);
            await _run.DispatchAsync(() =>
            {
                if (!_state.IsJoined) ShowConnection();
            }).ConfigureAwait(false);
        }

        // Runs on the dispatcher thread.
        private void ShowConnection()
        {
            if (_state.IsConnected || !_run.Store.IsConnected) return;

            _state.ShowConnected();
            _run.Compactor?.RetryIfFailed();
        }

        // The store held the data of another version. The peer joins or checks when that changed.
        private async Task JoinAfterVersionChangeAsync()
        {
            var protocol = await _run.Step(_run.Store.ReadSnapshotProtocolAsync()).ConfigureAwait(false);
            var data = SyncRules.DataOf(protocol);

            if (_state.IsStoreOlder && data == StoreData.Older) return;

            if (_state.IsUpdateNeeded)
            {
                if (data == StoreData.Newer) return;

                // A writer that needs an update never fills an empty store.
                if (data == StoreData.Empty && _state.IsWriter) return;

                // A reader keeps the flag until it joins, so the next check tries again.
                if (_state.IsWriter)
                    await _run.DispatchAsync(_state.ClearUpdateNeeded).ConfigureAwait(false);
            }

            await _pushPull.JoinOrCheckAsync(_run).ConfigureAwait(false);
        }
    }
}
