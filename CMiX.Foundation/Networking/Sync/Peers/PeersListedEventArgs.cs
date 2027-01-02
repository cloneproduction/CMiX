// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Foundation.Networking.Sync.Peers;

// Carries one whole reading of the peers for the PeersListed event. Tail is the end of the stream at that reading.
public sealed class PeersListedEventArgs : EventArgs
{
    public PeersListedEventArgs(IReadOnlyList<PeerInfo> peers, StreamPosition tail)
    {
        Peers = peers;
        Tail = tail;
    }

    public IReadOnlyList<PeerInfo> Peers { get; }

    public StreamPosition Tail { get; }
}
