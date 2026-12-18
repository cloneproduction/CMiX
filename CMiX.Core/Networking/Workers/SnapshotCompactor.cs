// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // The Studio writes a snapshot and trims the stream: at once after a structural message, after the delay after a value or a selection.
    internal sealed class SnapshotCompactor : IDisposable
    {
        private readonly ISyncTarget _target;
        private readonly SyncState _state;
        private readonly SnapshotWriter _writer;
        private readonly SyncDispatcher _dispatcher;
        private readonly SyncTimings _timings;
        private readonly Timer _timer;
        private readonly object _gate = new();

        private bool _running;
        private Task _runTask = Task.CompletedTask;
        private bool _dirty;
        private bool _pending;
        private bool _deferred;
        private bool _failed;
        private bool _disposed;

        public SnapshotCompactor(ISyncTarget target, SyncState state, SnapshotWriter writer, SyncDispatcher dispatcher, SyncTimings timings)
        {
            _target = target;
            _state = state;
            _writer = writer;
            _dispatcher = dispatcher;
            _timings = timings;
            _timer = new Timer(_ => OnTimer(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

            _state.PropertyChanged += OnStateChanged;
        }

        // The compaction that runs now, or a completed task. The stop work of the peer waits for it,
        // so no write reaches a store that closes.
        public Task Running
        {
            get
            {
                lock (_gate)
                    return _runTask;
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                _disposed = true;
                _pending = false;
                _dirty = false;
                _deferred = false;
            }

            _state.PropertyChanged -= OnStateChanged;
            _timer.Dispose();
        }

        // Captures the model and the positions on the dispatcher thread, then writes and trims.
        public async Task CompactAsync()
        {
            ProjectModel model = null;
            var lastAppliedId = StreamPosition.Zero;
            var tailId = StreamPosition.Zero;

            // A plain dispatch, because the last compaction ends after the stop of its run.
            await _dispatcher.DispatchAsync(() =>
            {
                if (!_state.IsJoined)
                    return;

                // The model already holds the own edits. The snapshot must not take a position
                // below the entries of those edits, or a late peer replays them on top.
                if (!IsCaughtUp())
                {
                    lock (_gate)
                        _deferred = true;

                    return;
                }

                model = _target.Capture();
                lastAppliedId = _state.LastAppliedId;
                tailId = _state.TailId;
            }).ConfigureAwait(false);

            if (model == null)
                return;

            await _writer.WriteAsync(model, lastAppliedId).ConfigureAwait(false);
            var minId = TrimPosition(lastAppliedId, tailId, _timings.Retention);
            await _writer.TrimAsync(minId, lastAppliedId).ConfigureAwait(false);
        }

        // Keeps the last retention of entries, so a peer that lags a little does not lose them, and
        // never drops an entry the own state does not have yet.
        internal static StreamPosition TrimPosition(StreamPosition lastAppliedId, StreamPosition tailId, TimeSpan retention)
        {
            var oldest = tailId.Milliseconds - (long)retention.TotalMilliseconds;
            var byRetention = oldest <= 0 ? StreamPosition.Zero : new StreamPosition(oldest, 0);
            return byRetention < lastAppliedId ? byRetention : lastAppliedId;
        }

        // True when every own entry is in the store and back in the own state.
        private bool IsCaughtUp() => _state.PendingMessages == 0 && _state.LastAppliedId >= _state.LastSentId;

        // Runs on the dispatcher thread. It only releases a deferred capture.
        private void OnStateChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SyncState.LastAppliedId) && e.PropertyName != nameof(SyncState.PendingMessages))
                return;

            lock (_gate)
            {
                if (_disposed || !_deferred || !IsCaughtUp())
                    return;

                _deferred = false;
            }

            Request();
        }

        // The peer calls it for each message that it sent or applied.
        public void OnMessage(IMessage message)
        {
            if (message == null)
                return;

            if (IsStructural(message))
            {
                StopTimer();
                Request();
                return;
            }

            StartTimer();
        }

        // A transaction is structural when one of its parts is.
        private static bool IsStructural(IMessage message)
        {
            if (message is MessageTransaction transaction)
                return transaction.Messages.Any(IsStructural);

            return message is IStructuralMessage;
        }

        private void StartTimer()
        {
            lock (_gate)
            {
                if (_disposed || _pending)
                    return;

                _pending = true;
                _timer.Change(_timings.CompactionDelay, Timeout.InfiniteTimeSpan);
            }
        }

        private void StopTimer()
        {
            lock (_gate)
            {
                if (_disposed || !_pending)
                    return;

                _pending = false;
                _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            }
        }

        private void OnTimer()
        {
            lock (_gate)
                _pending = false;

            Request();
        }

        // One compaction at a time. A request during a run makes the loop run once more.
        public void Request()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                if (_running)
                {
                    _dirty = true;
                    return;
                }

                _running = true;
                _runTask = Task.Run(RunAsync);
            }
        }

        // A compaction that threw while the store was down is not retried by itself.
        public void RetryIfFailed()
        {
            lock (_gate)
            {
                if (!_failed)
                    return;
            }

            Request();
        }

        private async Task RunAsync()
        {
            while (true)
            {
                try
                {
                    await CompactAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // The store is down. The peer asks again when it is back.
                    Debug.WriteLine(ex);
                    lock (_gate)
                    {
                        _failed = true;
                        _dirty = false;
                        _running = false;
                    }

                    return;
                }

                lock (_gate)
                {
                    _failed = false;

                    if (!_dirty || _disposed)
                    {
                        _running = false;
                        return;
                    }

                    _dirty = false;
                }
            }
        }
    }
}
