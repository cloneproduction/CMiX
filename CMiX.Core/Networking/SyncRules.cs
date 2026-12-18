// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking
{
    // The decisions of the sync. Pure functions.
    internal static class SyncRules
    {
        // The protocol of the snapshot in the store, or null when the store has no snapshot.
        public static StoreData DataOf(int? protocol)
        {
            if (!protocol.HasValue)
                return StoreData.Empty;
            if (SyncProtocol.IsNewer(protocol.Value))
                return StoreData.Newer;
            if (SyncProtocol.IsOlder(protocol.Value))
                return StoreData.Older;

            return StoreData.Same;
        }

        // The stream was trimmed past the own position: the oldest entry is newer and the snapshot is ahead.
        public static bool HasGap(StreamPosition snapshotId, StreamPosition? oldest, StreamPosition position)
            => snapshotId > position && oldest.HasValue && oldest.Value > position;

        // The tail is below the lower of the own position and the position at the read: a replacement store.
        public static bool IsBehindTail(StreamPosition tail, StreamPosition positionAtRead, StreamPosition position)
        {
            var lower = positionAtRead < position ? positionAtRead : position;
            return tail != StreamPosition.Zero && tail < lower;
        }
    }
}
