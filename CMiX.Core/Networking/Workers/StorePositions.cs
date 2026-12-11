// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // The positions in the store at one moment. PositionAtRead is the own position just before the tail was read.
    internal sealed record StorePositions(StreamPosition Tail, StreamPosition SnapshotID, StreamPosition? Oldest, StreamPosition PositionAtRead)
    {
        public static async Task<StorePositions> ReadAsync(ISyncStore store, SyncState state)
        {
            // The position is taken before the tail. Own appends after that can move the position past the tail.
            var position = state.LastAppliedId;
            var tail = await store.ReadTailAsync().ConfigureAwait(false);
            var snapshotId = await store.ReadSnapshotIdAsync().ConfigureAwait(false);

            // A joined peer is at or above the snapshot, so the oldest entry is read only
            // when a gap is possible.
            var oldest = (StreamPosition?)null;
            if (snapshotId > state.LastAppliedId)
            {
                var entry = await store.ReadOldestAsync().ConfigureAwait(false);
                oldest = entry?.Id;
            }

            return new StorePositions(tail, snapshotId, oldest, position);
        }

        public bool IsBehindTail(StreamPosition position) => SyncRules.IsBehindTail(Tail, PositionAtRead, position);

        // The store no longer holds the state of a peer at this position.
        public bool IsDifferentFrom(StreamPosition position) => IsBehindTail(position) || SyncRules.HasGap(SnapshotID, Oldest, position);
    }
}
