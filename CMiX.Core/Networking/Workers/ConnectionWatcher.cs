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
        private readonly PushPull _pushPull;
        // True after the first wait for the connection.
        private volatile bool _isAfterFirstConnect;

        public ConnectionWatcher(SyncRun run, SyncState state, PushPull pushPull)
        {
            _run = run;
            _state = state;
            _pushPull = pushPull;
        }

        public void Subscribe() => _run.Store.ConnectionChanged += OnConnectionChanged;

        public void Unsubscribe() => _run.Store.ConnectionChanged -= OnConnectionChanged;

        // Returns when the store is connected and the state shows it.
        public async Task ConnectAsync()
        {
            await _run.Step(WaitForConnectionAsync()).ConfigureAwait(false);

            _isAfterFirstConnect = true;
            await _run.DispatchAsync(() =>
            {
                _state.WasConnected = true;
                _state.IsConnected = true;
            }).ConfigureAwait(false);
        }

        // Returns when the store is connected.
        private async Task WaitForConnectionAsync()
        {
            var store = _run.Store;
            var ct = _run.Cts.Token;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                await store.ConnectAsync(ct).ConfigureAwait(false);
                if (store.IsConnected)
                    return;

                // A store can miss the connect event, so the wait is a short poll.
                await ConnectionEvent.WaitAsync(store, wake => wake.WaitAsync(_run.Timings.StoreCheckInterval, ct)).ConfigureAwait(false);
                if (store.IsConnected)
                    return;
            }
        }

        // The handler of an ended run can stay on its store. It does nothing.
        private void OnConnectionChanged(ISyncStore sender, bool connected)
        {
            if (_run.HasEnded)
                return;

            if (connected)
                OnConnected();
            else
                OnLost(sender.LastError ?? string.Empty);
        }

        private void OnConnected()
        {
            // Wake the follower out of a long backoff.
            _run.Follower.Wake();

            // A joined Studio shows the connection after the store check, so no edit goes into older data.
            if (_isAfterFirstConnect && _state.IsWriter && _state.IsJoined && !_run.IsPushPending)
            {
                _run.StoreCheckWake.Set();
                return;
            }

            _ = _run.DispatchAsync(_state.ShowConnected);

            if (!_isAfterFirstConnect)
                return;

            // An engine that shows a project joins or waits after the store check.
            if (IsReaderWithProject())
            {
                _run.StoreCheckWake.Set();
                return;
            }

            // A reconnect while not joined: the engine joins again, the Studio checks the start.
            if (!_state.IsJoined)
                _ = Task.Run(() => _pushPull.JoinOrCheckAsync(_run), _run.Cts.Token);
            // A reconnect after a push that failed: the Studio pushes again.
            else if (_run.IsPushPending)
                _ = Task.Run(() => _pushPull.PushPendingAsync(_run), _run.Cts.Token);
        }

        private bool IsReaderWithProject() => !_state.IsWriter && _state.LastAppliedId > StreamPosition.Zero;

        private void OnLost(string reason)
        {
            _ = _run.DispatchAsync(() =>
            {
                _state.IsConnected = false;
                _state.ShowStoreError(reason);
                _state.NotifyPhase();
            });
        }
    }
}
