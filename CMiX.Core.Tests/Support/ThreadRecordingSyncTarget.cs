// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;

namespace CMiX.Core.Tests.Support;

// Wraps a RecordingSyncTarget and records the thread of each call. A test can make the calls throw.
public sealed class ThreadRecordingSyncTarget : ISyncTarget
{
    private int _captures;

    public RecordingSyncTarget Inner { get; } = new();

    // The thread of each call.
    public ConcurrentQueue<int> Threads { get; } = new();

    public int Captures => Volatile.Read(ref _captures);

    public Exception ApplySnapshotError { get; set; }

    // Throws the error of the message. Null lets the message pass.
    public Func<IMessage, Exception> ApplyError { get; set; }

    public IControlModel Capture()
    {
        Threads.Enqueue(Environment.CurrentManagedThreadId);
        Interlocked.Increment(ref _captures);
        return Inner.Capture();
    }

    public void ApplySnapshot(IControlModel model)
    {
        Threads.Enqueue(Environment.CurrentManagedThreadId);
        if (ApplySnapshotError is not null)
            throw ApplySnapshotError;

        Inner.ApplySnapshot(model);
    }

    public void Apply(IMessage message)
    {
        Threads.Enqueue(Environment.CurrentManagedThreadId);
        var error = ApplyError?.Invoke(message);
        if (error is not null)
            throw error;

        Inner.Apply(message);
    }

    public bool AreSame(IControlModel local, IControlModel stored) => Inner.AreSame(local, stored);
}
