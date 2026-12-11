// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // Reads the stream after the last applied entry and applies every read batch. After a
    // store error or a long pause it repairs the gap before it reads again. One run has one follower.
    internal sealed class StreamFollower
    {
        // One start of the follower, up to its stop.
        private sealed class Reading
        {
            public Reading(CancellationTokenSource cts) => Cts = cts;

            public CancellationTokenSource Cts { get; }
            public WakeSignal Wake { get; } = new();

            // The gap check comes before the first read.
            public bool IsResumed { get; init; }

            // When the last read returned. A pause without a store error leaves no other trace.
            public long LastRead { get; set; } = Stopwatch.GetTimestamp();
        }

        private readonly SyncRun _run;
        private readonly MessageApplier _applier;
        private readonly SyncState _state;

        private Reading _reading;
        private Task _task;

        public StreamFollower(SyncRun run, MessageApplier applier, SyncState state)
        {
            _run = run;
            _applier = applier;
            _state = state;
        }

        // The loop of the last start. Null after StopAsync.
        public Task Running => _task;

        public void Start() => Start(new Reading(CancellationTokenSource.CreateLinkedTokenSource(_run.Cts.Token)));

        // Starts the reading again when no loop runs.
        public void Resume()
        {
            if (_task is { IsCompleted: false }) return;

            Start(new Reading(CancellationTokenSource.CreateLinkedTokenSource(_run.Cts.Token)) { IsResumed = true });
        }

        private void Start(Reading reading)
        {
            if (_run.Cts.IsCancellationRequested) return;

            _reading = reading;
            _task = Task.Run(() => ReadAsync(reading), reading.Cts.Token);
        }

        public async Task StopAsync()
        {
            var reading = _reading;
            var task = _task;
            _reading = null;
            _task = null;
            if (reading == null) return;

            // The source is not disposed: Stop can still hold it, and a cancelled source costs nearly nothing.
            reading.Cts.Cancel();
            await SyncRun.WaitForAsync(task).ConfigureAwait(false);
        }

        // Ends the loop and does not wait for it.
        public void Cancel() => _reading?.Cts.Cancel();

        // Ends the recovery wait. The peer calls this on a reconnect, so the follower does not sleep
        // out a long backoff while the store is back.
        public void Wake() => _reading?.Wake.Set();

        private async Task ReadAsync(Reading reading)
        {
            var ct = reading.Cts.Token;
            var timings = _run.Timings;

            if (reading.IsResumed && !await RecoverAsync(reading).ConfigureAwait(false)) return;

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    // The process was away, for example suspended. The stream can be trimmed past
                    // the own position, and the next entries would hide the gap.
                    if (Stopwatch.GetElapsedTime(reading.LastRead) > timings.StalePause)
                    {
                        await RepairGapAsync(reading).ConfigureAwait(false);
                        reading.LastRead = Stopwatch.GetTimestamp();
                    }

                    var started = Stopwatch.GetTimestamp();
                    var entries = await _run.Store.ReadBlockingAsync(_state.LastAppliedId, timings.ReadBatch, timings.ReadTimeout, ct).ConfigureAwait(false);
                    reading.LastRead = Stopwatch.GetTimestamp();

                    // The read itself was away that long. Its entries can start after a trim point,
                    // so they are dropped and read again after the check.
                    if (entries.Count > 0 && Stopwatch.GetElapsedTime(started) > timings.StalePause)
                    {
                        await RepairGapAsync(reading).ConfigureAwait(false);
                        continue;
                    }

                    if (entries.Count > 0)
                        await _applier.ApplyEntriesAsync(_run, entries).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    if (!await RecoverAsync(reading).ConfigureAwait(false))
                        break;
                }
            }
        }

        // Reads continue only after the error check has run once without an error, so a trimmed
        // stream is never read past the own position.
        private async Task<bool> RecoverAsync(Reading reading)
        {
            var ct = reading.Cts.Token;
            var backoff = new Backoff(_run.Timings);
            while (true)
            {
                try
                {
                    await backoff.WaitAsync(reading.Wake, ct).ConfigureAwait(false);
                    await RepairGapAsync(reading).ConfigureAwait(false);
                    reading.LastRead = Stopwatch.GetTimestamp();
                    return true;
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }
        }

        // Recovery: a reader applies the snapshot again only when the stream was trimmed past the own position.
        // A writer keeps its project and leaves. A snapshot of another protocol also cancels this reading: the loop ends when the recovery returns.
        private async Task RepairGapAsync(Reading reading)
        {
            var run = _run;
            var store = run.Store;
            // The flag covers the whole recovery.
            run.IsRecovering = true;
            try
            {
                await run.Step(run.DispatchAsync(() =>
                {
                    // The store check shows the connection of a writer.
                    if (!_state.IsWriter || !store.IsConnected)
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
                        await LeaveAsync(reading, _state.MarkUpdateNeeded).ConfigureAwait(false);
                        return;
                    case StoreData.Older:
                        await LeaveAsync(reading, _state.MarkStoreOlder).ConfigureAwait(false);
                        return;
                }

                if (_state.IsWriter)
                {
                    // The retry of the push replaces the store.
                    if (run.IsPushPending) return;

                    await LeaveAsync(reading, _state.MarkNotInSync).ConfigureAwait(false);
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
                run.IsRecovering = false;
            }
        }

        // A joined peer stops its follower and leaves the joined state, so it reads and appends nothing in a stream that does not match.
        private Task LeaveAsync(Reading reading, Action mark)
        {
            reading.Cts.Cancel();
            return _run.DispatchAsync(mark);
        }
    }
}
