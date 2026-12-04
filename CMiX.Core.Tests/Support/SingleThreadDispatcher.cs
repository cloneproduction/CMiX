// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;

namespace CMiX.Core.Tests.Support
{
    // Runs dispatched actions on one dedicated thread, like a UI thread.
    public sealed class SingleThreadDispatcher : IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;

        public SingleThreadDispatcher()
        {
            _thread = new Thread(Run) { IsBackground = true };
            _thread.Start();
        }

        public int ThreadId => _thread.ManagedThreadId;

        public void Post(Action action) => _queue.Add(action);

        private void Run()
        {
            foreach (var action in _queue.GetConsumingEnumerable())
                action();
        }

        public void Dispose() => _queue.CompleteAdding();
    }
}
