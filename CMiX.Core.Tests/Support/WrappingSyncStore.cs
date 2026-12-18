// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // Wraps a store. Records the thread of every data call, and can fail every data call on demand.
    public class WrappingSyncStore : ISyncStore
    {
        private readonly Action<ISyncStore, bool> _forward;

        private ISyncStore _inner;

        public WrappingSyncStore(ISyncStore inner)
        {
            // The wrapper is the store the peer knows, so it sends itself as the sender.
            _forward = (_, value) => ConnectionChanged?.Invoke(this, value);
            _inner = inner;
            _inner.ConnectionChanged += _forward;
        }

        // Puts another store behind the wrapper, like a replacement host under the same address.
        public void Replace(ISyncStore inner)
        {
            _inner.ConnectionChanged -= _forward;
            _inner = inner;
            _inner.ConnectionChanged += _forward;
        }

        private int _writeSnapshotCalls;
        private int _snapshotReadCalls;
        private int _failedCalls;
        private int _oldestReadCalls;
        private int _peerWrites;
        private volatile bool _isDisposed;

        public ConcurrentBag<int> CallThreads { get; } = new();
        public bool Fail { get; set; }
        public int FailedCalls => Volatile.Read(ref _failedCalls);

        public int WriteSnapshotCalls => Volatile.Read(ref _writeSnapshotCalls);

        public int SnapshotReadCalls => Volatile.Read(ref _snapshotReadCalls);

        // The reads of the oldest entry, the call that a store check makes only for a gap check.
        public int OldestReadCalls => Volatile.Read(ref _oldestReadCalls);

        // The calls that write the peer. Each store check makes one.
        public int PeerWrites => Volatile.Read(ref _peerWrites);

        public bool IsDisposed => _isDisposed;

        public ConcurrentQueue<StreamPosition> TrimCalls { get; } = new();

        // Lets a test hold a snapshot read open, to check what happens during a join.
        public Func<Task> BeforeReadSnapshot { get; set; }

        // Lets a test hold a snapshot write open, to check what happens during a compaction.
        public Func<Task> BeforeWriteSnapshot { get; set; }

        // Lets a test hold an append open, to check what happens while an own entry is pending.
        public Func<Task> BeforeAppend { get; set; }

        // Lets a test lose the answer of an append that reached the store.
        public Func<Task> AfterAppend { get; set; }

        // Lets a test hold a tail read open, to check what happens during a store check.
        public Func<Task> BeforeReadTail { get; set; }

        // Lets a test hold a blocking read open, to check what happens after a long pause.
        public Func<Task> BeforeReadBlocking { get; set; }

        // Lets a test hold entries that a blocking read found, to check what happens when the peer
        // restarts before it applies them.
        public Func<Task> AfterReadBlocking { get; set; }

        // Lets a test fail or hold the replay of a join.
        public Func<Task> BeforeReadRange { get; set; }

        public bool IsConnected => !Fail && _inner.IsConnected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public void SetFail(bool fail)
        {
            Fail = fail;
            ConnectionChanged?.Invoke(this, !fail);
        }

        private readonly ConcurrentDictionary<string, int> _failedByCall = new();

        // Which calls failed, for example "ReadBlockingAsync=2,WritePeerAsync=5". A test prints it when a wait times out.
        public string FailedSummary => string.Join(",", _failedByCall.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"));

        // The reads of the follower that failed. The follower is in its recovery after one of its own reads failed.
        // A read that was already running when the outage began is not failed, and it can still deliver entries.
        // A test that writes entries during an outage waits for this count first, so the follower cannot read them.
        public int FailedReads => _failedByCall.TryGetValue(nameof(ISyncStore.ReadBlockingAsync), out var count) ? count : 0;

        private void Enter([CallerMemberName] string call = "")
        {
            CallThreads.Add(Environment.CurrentManagedThreadId);
            if (!Fail)
                return;

            Interlocked.Increment(ref _failedCalls);
            _failedByCall.AddOrUpdate(call, 1, (_, count) => count + 1);
            throw new InvalidOperationException("The store is failing.");
        }

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public async Task<Snapshot> ReadSnapshotAsync()
        {
            Enter();
            Interlocked.Increment(ref _snapshotReadCalls);
            var gate = BeforeReadSnapshot;
            if (gate is not null)
                await gate();

            return await _inner.ReadSnapshotAsync();
        }
        public Task<int?> ReadSnapshotProtocolAsync() { Enter(); return _inner.ReadSnapshotProtocolAsync(); }
        public Task<StreamPosition> ReadSnapshotIdAsync() { Enter(); return _inner.ReadSnapshotIdAsync(); }
        public async Task WriteSnapshotAsync(Snapshot snapshot)
        {
            Enter();
            Interlocked.Increment(ref _writeSnapshotCalls);
            var gate = BeforeWriteSnapshot;
            if (gate is not null)
                await gate();

            await _inner.WriteSnapshotAsync(snapshot);
        }
        public async Task<StreamPosition> AppendAsync(byte[] envelope)
        {
            Enter();
            var gate = BeforeAppend;
            if (gate is not null)
                await gate();

            var id = await _inner.AppendAsync(envelope);
            var after = AfterAppend;
            if (after is not null)
                await after();

            return id;
        }
        public async Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position)
        {
            Enter();
            var gate = BeforeAppend;
            if (gate is not null)
                await gate();

            return await _inner.AppendAfterAsync(envelope, position);
        }
        public async Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count)
        {
            Enter();
            var gate = BeforeReadRange;
            if (gate is not null)
                await gate();

            return await _inner.ReadRangeAsync(afterExclusive, count);
        }
        public Task<StreamEntry> ReadOldestAsync()
        {
            Enter();
            Interlocked.Increment(ref _oldestReadCalls);
            return _inner.ReadOldestAsync();
        }
        public async Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct)
        {
            Enter();
            var before = BeforeReadBlocking;
            if (before is not null)
                await before();

            var entries = await _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);
            var gate = AfterReadBlocking;
            if (entries.Count > 0 && gate is not null)
                await gate();

            return entries;
        }
        public async Task<StreamPosition> ReadTailAsync()
        {
            Enter();
            var gate = BeforeReadTail;
            if (gate is not null)
                await gate();

            var tail = await _inner.ReadTailAsync();
            var after = AfterReadTail;
            if (after is not null)
                await after();

            return tail;
        }

        // Lets a test hold a tail that was read, to check what happens when the tail is old at the store check.
        public Func<Task> AfterReadTail { get; set; }
        public Task TrimAsync(StreamPosition minId, StreamPosition position) { Enter(); TrimCalls.Enqueue(minId); return _inner.TrimAsync(minId, position); }
        public Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) { Enter(); Interlocked.Increment(ref _peerWrites); return _inner.WritePeerAsync(peerId, fields, ttl); }
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() { Enter(); return _inner.ListPeersAsync(); }
        public ValueTask DisposeAsync() { _isDisposed = true; return _inner.DisposeAsync(); }
    }
}
