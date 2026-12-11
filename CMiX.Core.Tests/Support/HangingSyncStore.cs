// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store whose ConnectAsync never completes, for tests of the non-blocking start.
    public class HangingSyncStore : ISyncStore
    {
        public bool IsConnected => false;
        public string LastError => string.Empty;
        public event Action<ISyncStore, bool> ConnectionChanged { add { } remove { } }

        public Task ConnectAsync(CancellationToken ct) => Task.Delay(Timeout.Infinite, ct);
        public Task<Snapshot> ReadSnapshotAsync() => throw new InvalidOperationException();
        public Task<int?> ReadSnapshotProtocolAsync() => throw new InvalidOperationException();
        public Task<StreamPosition> ReadSnapshotIdAsync() => throw new InvalidOperationException();
        public Task WriteSnapshotAsync(Snapshot snapshot) => throw new InvalidOperationException();
        public Task<StreamPosition> AppendAsync(byte[] envelope) => throw new InvalidOperationException();
        public Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position) => throw new InvalidOperationException();
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) => throw new InvalidOperationException();
        public Task<StreamEntry> ReadOldestAsync() => throw new InvalidOperationException();
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) => throw new InvalidOperationException();
        public Task<StreamPosition> ReadTailAsync() => throw new InvalidOperationException();
        public Task TrimAsync(StreamPosition minId, StreamPosition position) => throw new InvalidOperationException();
        public Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => throw new InvalidOperationException();
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => throw new InvalidOperationException();
        public ValueTask DisposeAsync() => default;
    }
}
