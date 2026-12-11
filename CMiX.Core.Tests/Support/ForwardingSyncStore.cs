// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store that passes every call to another store. A subclass overrides the calls that it changes.
    public abstract class ForwardingSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;

        protected ForwardingSyncStore(ISyncStore inner) => _inner = inner;

        public virtual bool IsConnected => _inner.IsConnected;
        public virtual string LastError => _inner.LastError;
        public abstract event Action<ISyncStore, bool> ConnectionChanged;

        public virtual Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public virtual Task<Snapshot> ReadSnapshotAsync() => _inner.ReadSnapshotAsync();
        public virtual Task<int?> ReadSnapshotProtocolAsync() => _inner.ReadSnapshotProtocolAsync();
        public virtual Task<StreamPosition> ReadSnapshotIdAsync() => _inner.ReadSnapshotIdAsync();
        public virtual Task WriteSnapshotAsync(Snapshot snapshot) => _inner.WriteSnapshotAsync(snapshot);
        public virtual Task<StreamPosition> AppendAsync(byte[] envelope) => _inner.AppendAsync(envelope);
        public virtual Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position) => _inner.AppendAfterAsync(envelope, position);
        public virtual Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) => _inner.ReadRangeAsync(afterExclusive, count);
        public virtual Task<StreamEntry> ReadOldestAsync() => _inner.ReadOldestAsync();
        public virtual Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) => _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);
        public virtual Task<StreamPosition> ReadTailAsync() => _inner.ReadTailAsync();
        public virtual Task TrimAsync(StreamPosition minId, StreamPosition position) => _inner.TrimAsync(minId, position);
        public virtual Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => _inner.WritePeerAsync(peerId, fields, ttl);
        public virtual Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public virtual ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}
