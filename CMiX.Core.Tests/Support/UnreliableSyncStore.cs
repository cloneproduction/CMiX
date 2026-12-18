// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store that fails its data calls while it still reports the connection, like a Redis
    // client whose commands time out. A test can also take the connection away.
    public sealed class UnreliableSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;
        private int _failedCalls;
        private volatile bool _connected = true;
        private volatile bool _fail;

        public UnreliableSyncStore(ISyncStore inner) => _inner = inner;

        public bool Fail { get => _fail; set => _fail = value; }
        public int FailedCalls => Volatile.Read(ref _failedCalls);

        public bool IsConnected => _connected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public void SetConnected(bool connected)
        {
            _connected = connected;
            ConnectionChanged?.Invoke(this, connected);
        }

        private void Enter()
        {
            if (!_fail && _connected)
                return;

            Interlocked.Increment(ref _failedCalls);
            throw new InvalidOperationException("The store is failing.");
        }

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public Task<Snapshot> ReadSnapshotAsync() { Enter(); return _inner.ReadSnapshotAsync(); }
        public Task<int?> ReadSnapshotProtocolAsync() { Enter(); return _inner.ReadSnapshotProtocolAsync(); }
        public Task<StreamPosition> ReadSnapshotIdAsync() { Enter(); return _inner.ReadSnapshotIdAsync(); }
        public Task WriteSnapshotAsync(Snapshot snapshot) { Enter(); return _inner.WriteSnapshotAsync(snapshot); }
        public Task<StreamPosition> AppendAsync(byte[] envelope) { Enter(); return _inner.AppendAsync(envelope); }
        public Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position) { Enter(); return _inner.AppendAfterAsync(envelope, position); }
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) { Enter(); return _inner.ReadRangeAsync(afterExclusive, count); }
        public Task<StreamEntry> ReadOldestAsync() { Enter(); return _inner.ReadOldestAsync(); }
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) { Enter(); return _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct); }
        public Task<StreamPosition> ReadTailAsync() { Enter(); return _inner.ReadTailAsync(); }
        public Task TrimAsync(StreamPosition minId, StreamPosition position) { Enter(); return _inner.TrimAsync(minId, position); }
        public Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) { Enter(); return _inner.WritePeerAsync(peerId, fields, ttl); }
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() { Enter(); return _inner.ListPeersAsync(); }
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}
