// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store that keeps its handlers after a remove, like the store of a run that subscribed
    // after its own Stop. Only the sender tells such a store from the current one.
    public sealed class LingeringSyncStore : ISyncStore
    {
        private readonly InMemorySyncStore _inner;
        private Action<ISyncStore, bool> _handlers;

        public LingeringSyncStore(InMemorySyncStore inner) => _inner = inner;

        public bool IsConnected => _inner.IsConnected;
        public string LastError { get; private set; } = string.Empty;

        public event Action<ISyncStore, bool> ConnectionChanged
        {
            add => _handlers += value;
            remove { }
        }

        public void SimulateDisconnect(string reason)
        {
            LastError = reason;
            _handlers?.Invoke(this, false);
        }

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public Task<Snapshot> ReadSnapshotAsync() => _inner.ReadSnapshotAsync();
        public Task<int?> ReadSnapshotProtocolAsync() => _inner.ReadSnapshotProtocolAsync();
        public Task<StreamPosition> ReadSnapshotIdAsync() => _inner.ReadSnapshotIdAsync();
        public Task WriteSnapshotAsync(Snapshot snapshot) => _inner.WriteSnapshotAsync(snapshot);
        public Task<StreamPosition> AppendAsync(byte[] envelope) => _inner.AppendAsync(envelope);
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) => _inner.ReadRangeAsync(afterExclusive, count);
        public Task<StreamEntry> ReadOldestAsync() => _inner.ReadOldestAsync();
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) => _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);
        public Task<StreamPosition> ReadTailAsync() => _inner.ReadTailAsync();
        public Task TrimAsync(StreamPosition minId) => _inner.TrimAsync(minId);
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => _inner.HeartbeatAsync(peerId, fields, ttl);
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}
