// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Store;

public record PeerInfo(string PeerID, string Name, string Role, string Host, StreamPosition LastAppliedId, int Protocol)
{
    // Null for a peer that writes no numbers: a Studio, a Console or an older engine.
    public EngineReport Report { get; init; }
}
