// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // Raises ConnectionChanged(true) many times after the connect, like the ConnectionRestored
    // events of the Redis client.
    public sealed class ReconnectingSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;

        public ReconnectingSyncStore(ISyncStore inner)
        {
            _inner = inner;
            _inner.ConnectionChanged += (_, value) => ConnectionChanged?.Invoke(this, value);
        }

        public bool IsConnected => _inner.IsConnected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public async Task ConnectAsync(CancellationToken ct)
        {
            await _inner.ConnectAsync(ct);
            _ = Task.Run(async () =>
            {
                for (var i = 0; i < 100; i++)
                {
                    ConnectionChanged?.Invoke(this, true);
                    await Task.Delay(1);
                }
            });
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
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => _inner.HeartbeatAsync(peerId, fields, ttl);
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}
