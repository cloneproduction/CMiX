// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        private async Task WaitForConnectionAsync(ISyncStore store, SyncTimings timings, CancellationToken ct)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                await store.ConnectAsync(ct).ConfigureAwait(false);
                if (store.IsConnected) return;

                // A store can miss the connect event, so the wait is a short poll.
                await ConnectionEvent.WaitAsync(store, wake => wake.WaitAsync(timings.StoreCheckInterval, ct)).ConfigureAwait(false);
                if (store.IsConnected) return;
            }
        }

        // A stale run can leave a handler on its store. The handler ignores a store that is not the current one.
        private void OnConnectionChanged(ISyncStore sender, bool connected)
        {
            var run = Volatile.Read(ref _run);
            if (run == null || !ReferenceEquals(sender, run.Store)) return;

            var reason = sender.LastError ?? string.Empty;

            _dispatcher.Dispatch(() =>
            {
                if (connected) _state.WasConnected = true;
                _state.IsConnected = connected;
                if (connected)
                    _state.ClearStoreError();
                else
                    _state.ShowStoreError(reason);
                _state.NotifyPhase();

                // A compaction that threw while the store was down is not retried by itself.
                var compactor = run.Compactor;
                if (connected && compactor != null && compactor.HasFailed)
                    compactor.Request();
            });

            // Wake the follower of the current run out of a long backoff.
            if (connected)
                run.Follower.Wake();

            // A reconnect while not joined: the engine joins again, the Studio checks the start.
            if (connected && _state.IsAfterFirstConnect && !_state.IsJoined)
            {
                _ = Task.Run(() => _pushPull.JoinOrCheckAsync(run), run.Cts.Token);
            }
        }
    }
}
