// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Store
{
    // The store operations the sync protocol needs. Every method is asynchronous, because the UI
    // thread must never wait for the store.
    public interface ISyncStore : IAsyncDisposable
    {
        bool IsConnected { get; }

        // The reason of the last failed connection. Empty when the store is connected.
        string LastError { get; }

        // The first argument is the store that raised the event. A subscriber that changed its
        // store drops the events of the store it left.
        event Action<ISyncStore, bool> ConnectionChanged;

        // Returns when the first connect attempt is done or has failed. It does not throw when the
        // store is unreachable. IsConnected stays false and the store reconnects on its own.
        Task ConnectAsync(CancellationToken ct);

        // Returns null when there is no snapshot.
        Task<Snapshot> ReadSnapshotAsync();

        // The stream position of the snapshot without its model bytes. Zero when there is none.
        Task<StreamPosition> ReadSnapshotIdAsync();

        // The protocol of the snapshot. Null when there is no snapshot.
        Task<int?> ReadSnapshotProtocolAsync();

        // Throws StoreBehindException when the tail is below the position of the snapshot.
        Task WriteSnapshotAsync(Snapshot snapshot);

        // Returns the ID the store assigned to the new entry.
        Task<StreamPosition> AppendAsync(byte[] envelope);

        // Throws StoreBehindException when the tail is below the position.
        Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position);

        // Entries with an ID greater than afterExclusive, oldest first, at most count.
        Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count);

        // The oldest entry of the stream. Returns null when the stream is empty.
        Task<StreamEntry> ReadOldestAsync();

        // Like ReadRangeAsync. On an empty result it waits for a signal and reads once more, or returns empty after the timeout.
        Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct);

        // The ID of the newest entry, or StreamPosition.Zero when the store never gave one out. A
        // trim does not lower it.
        Task<StreamPosition> ReadTailAsync();

        // Removes the entries with an ID lower than minId. Throws StoreBehindException when the tail is below the position.
        Task TrimAsync(StreamPosition minId, StreamPosition position);

        // Writes the peer fields and sets the time to live on them.
        Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl);

        Task<IReadOnlyList<PeerInfo>> ListPeersAsync();
    }
}
