// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // Writes each call that succeeds into a SyncTrace. The blocking reads of the follower are not written: they come at any time.
    // The heartbeat fails at its first call, so its tick makes no other call.
    public sealed class TracingSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;
        private readonly SyncTrace _trace;

        public TracingSyncStore(ISyncStore inner, SyncTrace trace)
        {
            _inner = inner;
            _trace = trace;
            _inner.ConnectionChanged += (_, connected) => ConnectionChanged?.Invoke(this, connected);
        }

        public bool IsConnected => _inner.IsConnected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);

        public async Task<Snapshot> ReadSnapshotAsync()
        {
            var snapshot = await _inner.ReadSnapshotAsync();
            _trace.Add("store ReadSnapshot");
            return snapshot;
        }

        public async Task<int?> ReadSnapshotProtocolAsync()
        {
            var protocol = await _inner.ReadSnapshotProtocolAsync();
            _trace.Add("store ReadSnapshotProtocol");
            return protocol;
        }

        public async Task<StreamPosition> ReadSnapshotIdAsync()
        {
            var id = await _inner.ReadSnapshotIdAsync();
            _trace.Add("store ReadSnapshotId");
            return id;
        }

        public async Task WriteSnapshotAsync(Snapshot snapshot)
        {
            await _inner.WriteSnapshotAsync(snapshot);
            _trace.Add($"store WriteSnapshot {snapshot.StreamId}");
        }

        public async Task<StreamPosition> AppendAsync(byte[] envelope)
        {
            var id = await _inner.AppendAsync(envelope);
            _trace.Add($"store Append {id}");
            return id;
        }

        public async Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count)
        {
            var entries = await _inner.ReadRangeAsync(afterExclusive, count);
            _trace.Add($"store ReadRange after {afterExclusive}");
            return entries;
        }

        public async Task<StreamEntry> ReadOldestAsync()
        {
            var entry = await _inner.ReadOldestAsync();
            _trace.Add("store ReadOldest");
            return entry;
        }

        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct)
            => _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);

        public async Task<StreamPosition> ReadTailAsync()
        {
            var tail = await _inner.ReadTailAsync();
            _trace.Add("store ReadTail");
            return tail;
        }

        public async Task TrimAsync(StreamPosition minId)
        {
            await _inner.TrimAsync(minId);
            _trace.Add($"store Trim {minId}");
        }

        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl)
            => throw new InvalidOperationException("The heartbeat is silent.");

        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}
