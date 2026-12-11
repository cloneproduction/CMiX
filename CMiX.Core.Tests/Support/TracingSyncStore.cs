// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // Writes each call that succeeds into a SyncTrace. The blocking reads of the follower are not written: they come at any time.
    // The store check fails at its first call, so it makes no other call.
    public sealed class TracingSyncStore : ForwardingSyncStore
    {
        private readonly SyncTrace _trace;

        public TracingSyncStore(ISyncStore inner, SyncTrace trace) : base(inner)
        {
            _trace = trace;
            inner.ConnectionChanged += (_, connected) => ConnectionChanged?.Invoke(this, connected);
        }

        public override event Action<ISyncStore, bool> ConnectionChanged;

        public override async Task<Snapshot> ReadSnapshotAsync()
        {
            var snapshot = await base.ReadSnapshotAsync();
            _trace.Add("store ReadSnapshot");
            return snapshot;
        }

        public override async Task<int?> ReadSnapshotProtocolAsync()
        {
            var protocol = await base.ReadSnapshotProtocolAsync();
            _trace.Add("store ReadSnapshotProtocol");
            return protocol;
        }

        public override async Task<StreamPosition> ReadSnapshotIdAsync()
        {
            var id = await base.ReadSnapshotIdAsync();
            _trace.Add("store ReadSnapshotId");
            return id;
        }

        public override async Task WriteSnapshotAsync(Snapshot snapshot)
        {
            await base.WriteSnapshotAsync(snapshot);
            _trace.Add($"store WriteSnapshot {snapshot.StreamId}");
        }

        public override async Task<StreamPosition> AppendAsync(byte[] envelope)
        {
            var id = await base.AppendAsync(envelope);
            _trace.Add($"store Append {id}");
            return id;
        }

        public override async Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position)
        {
            var id = await base.AppendAfterAsync(envelope, position);
            _trace.Add($"store Append {id}");
            return id;
        }

        public override async Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count)
        {
            var entries = await base.ReadRangeAsync(afterExclusive, count);
            _trace.Add($"store ReadRange after {afterExclusive}");
            return entries;
        }

        public override async Task<StreamEntry> ReadOldestAsync()
        {
            var entry = await base.ReadOldestAsync();
            _trace.Add("store ReadOldest");
            return entry;
        }

        public override async Task<StreamPosition> ReadTailAsync()
        {
            var tail = await base.ReadTailAsync();
            _trace.Add("store ReadTail");
            return tail;
        }

        public override async Task TrimAsync(StreamPosition minId, StreamPosition position)
        {
            await base.TrimAsync(minId, position);
            _trace.Add($"store Trim {minId}");
        }

        public override Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl)
            => throw new InvalidOperationException("The store check is silent.");
    }
}
