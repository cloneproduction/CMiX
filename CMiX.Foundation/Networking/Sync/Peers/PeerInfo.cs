// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Foundation.Networking.Sync.Peers;

public record PeerInfo(string PeerID, string Name, string Role, string Host, StreamPosition LastAppliedId, int Protocol)
{
    private const string EngineRole = "engine";

    // The role is a text that the patch of the engine sets, with or without a capital letter.
    public bool IsEngine => string.Equals(Role, EngineRole, StringComparison.OrdinalIgnoreCase);

    // Null for a peer that writes no numbers: a Studio, a Console or an older engine.
    public EngineReport Report { get; init; }
}
