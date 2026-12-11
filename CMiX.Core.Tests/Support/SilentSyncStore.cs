// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store that raises no connection event. The test sets the connection, or an error of the connect.
    public sealed class SilentSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;
        private int _connectCalls;
        private volatile bool _connected;

        public SilentSyncStore(ISyncStore inner) => _inner = inner;

        public int ConnectCalls => Volatile.Read(ref _connectCalls);

        public Exception ConnectError { get; set; }

        public bool IsConnected => _connected;
        public string LastError => string.Empty;
        public event Action<ISyncStore, bool> ConnectionChanged { add { } remove { } }

        public void SetConnected() => _connected = true;

        public Task ConnectAsync(CancellationToken ct)
        {
            Interlocked.Increment(ref _connectCalls);
            if (ConnectError != null) throw ConnectError;

            return Task.CompletedTask;
        }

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
        public Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => _inner.WritePeerAsync(peerId, fields, ttl);
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}
