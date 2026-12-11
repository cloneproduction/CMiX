// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    // The resources of one Start. The follower starts after the join, so its trio is set later.
    internal sealed class SyncRun
    {
        private readonly SyncDispatcher _dispatcher;
        private volatile bool _ended;

        private SyncRun(ISyncStore store, SyncTimings timings, CancellationTokenSource cts, SyncDispatcher dispatcher)
        {
            Store = store;
            Timings = timings;
            Cts = cts;
            _dispatcher = dispatcher;
        }

        // The studio: the user joins after the start check.
        public static SyncRun AsWriter(ISyncStore store, SyncTimings timings, CancellationTokenSource cts, SyncDispatcher dispatcher)
            => new(store, timings, cts, dispatcher);

        // The engine: it joins by itself.
        public static SyncRun AsReader(ISyncStore store, SyncTimings timings, CancellationTokenSource cts, SyncDispatcher dispatcher)
            => new(store, timings, cts, dispatcher) { AutoJoin = true };

        public ISyncStore Store { get; }
        public SyncTimings Timings { get; }
        public CancellationTokenSource Cts { get; }
        public bool AutoJoin { get; private init; }

        public StreamFollower Follower { get; set; }
        public CancellationTokenSource FollowerCts { get; set; }
        public Task FollowerTask { get; set; }

        // Stop calls it before it cancels Cts.
        public void End() => _ended = true;

        public void ThrowIfEnded()
        {
            if (_ended) throw new OperationCanceledException(Cts.Token);
        }

        // Checks the run inside the dispatched action, on the dispatcher thread. Returns false when it did nothing.
        public Task<bool> DispatchAsync(Action action) => _dispatcher.DispatchAsync(() =>
        {
            if (_ended) return false;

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
    }
}
