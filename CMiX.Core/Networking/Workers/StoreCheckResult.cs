// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // What one store check found in the store. Position is the own position just before the tail was read.
    internal record StoreCheckResult(StreamPosition Tail, StreamPosition SnapshotID, StreamPosition? Oldest, IReadOnlyList<PeerInfo> Peers,
        StreamPosition Position);
}
