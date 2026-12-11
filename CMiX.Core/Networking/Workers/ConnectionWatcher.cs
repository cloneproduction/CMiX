// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // Waits for the first connection of a run, and reacts when the connection goes and comes back. One run has one watcher.
    internal sealed class ConnectionWatcher
    {
        private readonly SyncRun _run;
        private readonly SyncState _state;
        private readonly SyncDispatcher _dispatcher;
        private readonly PushPull _pushPull;

        public ConnectionWatcher(SyncRun run, SyncState state, SyncDispatcher dispatcher, PushPull pushPull)
        {
            _run = run;
            _state = state;
            _dispatcher = dispatcher;
            _pushPull = pushPull;
        }

        public void Subscribe() => _run.Store.ConnectionChanged += OnConnectionChanged;

        public void Unsubscribe() => _run.Store.ConnectionChanged -= OnConnectionChanged;

        // Returns when the store is connected.
        public async Task ConnectAsync()
        {
            var store = _run.Store;
            var ct = _run.Cts.Token;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                await store.ConnectAsync(ct).ConfigureAwait(false);
                if (store.IsConnected) return;

                // A store can miss the connect event, so the wait is a short poll.
                await ConnectionEvent.WaitAsync(store, wake => wake.WaitAsync(_run.Timings.StoreCheckInterval, ct)).ConfigureAwait(false);
                if (store.IsConnected) return;
            }
        }

        // The handler of an ended run can stay on its store. It does nothing.
        private void OnConnectionChanged(ISyncStore sender, bool connected)
        {
            if (_run.HasEnded) return;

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
                var compactor = _run.Compactor;
                if (connected && compactor != null && compactor.HasFailed)
                    compactor.Request();
            });

            // Wake the follower out of a long backoff.
            if (connected)
                _run.Follower.Wake();

            // A reconnect while not joined: the engine joins again, the Studio checks the start.
            if (connected && _state.IsAfterFirstConnect && !_state.IsJoined)
            {
                _ = Task.Run(() => _pushPull.JoinOrCheckAsync(_run), _run.Cts.Token);
            }
        }
    }
}
