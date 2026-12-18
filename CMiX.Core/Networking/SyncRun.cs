// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    // The resources of one Start.
    internal sealed class SyncRun
    {
        private readonly SyncDispatcher _dispatcher;
        private volatile bool _ended;
        private volatile bool _isRecovering;
        private volatile bool _isPushPending;

        private SyncRun(ISyncStore store, SyncTimings timings, SyncDispatcher dispatcher)
        {
            Store = store;
            Timings = timings;
            _dispatcher = dispatcher;
        }

        // The studio: the user joins after the start check.
        public static SyncRun AsWriter(ISyncStore store, SyncTimings timings, SyncDispatcher dispatcher)
            => new(store, timings, dispatcher);

        // The engine: it joins by itself.
        public static SyncRun AsReader(ISyncStore store, SyncTimings timings, SyncDispatcher dispatcher)
            => new(store, timings, dispatcher) { AutoJoin = true };

        public ISyncStore Store { get; }
        public SyncTimings Timings { get; }
        public CancellationTokenSource Cts { get; } = new();
        public bool AutoJoin { get; private init; }

        // Set before the run starts.
        public StreamFollower Follower { get; set; }

        // Set before the run starts.
        public ConnectionWatcher Watcher { get; set; }

        // Starts the next store check at once.
        public WakeSignal StoreCheckWake { get; } = new();

        // Null while the compaction is off. It can come and go during the run.
        public SnapshotCompactor Compactor { get; set; }

        // True while the follower repairs a gap.
        public bool IsRecovering
        {
            get => _isRecovering;
            set => _isRecovering = value;
        }

        // True from the start of a push until a join or a push ends well.
        public bool IsPushPending
        {
            get => _isPushPending;
            set => _isPushPending = value;
        }

        // Stop calls it before it cancels Cts.
        public void End() => _ended = true;

        public bool HasEnded => _ended;

        public void ThrowIfEnded()
        {
            if (_ended)
                throw new OperationCanceledException(Cts.Token);
        }

        // Checks the run inside the dispatched action, on the dispatcher thread. Returns false when it did nothing.
        public Task<bool> DispatchAsync(Action action) => _dispatcher.DispatchAsync(() =>
        {
            if (_ended)
                return false;

            action();
            return true;
        });

        // Awaits the task, then throws OperationCanceledException when the run has ended.
        public async Task Step(Task task)
        {
            await task.ConfigureAwait(false);
            ThrowIfEnded();
        }

        public async Task<T> Step<T>(Task<T> task)
        {
            var result = await task.ConfigureAwait(false);
            ThrowIfEnded();
            return result;
        }

        // Waits for the tasks of a run. A cancelled task is the normal end here.
        public static async Task WaitForAsync(params Task[] tasks)
        {
            foreach (var task in tasks)
            {
                if (task == null)
                    continue;

                try
                {
                    await task.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }
        }
    }
}
