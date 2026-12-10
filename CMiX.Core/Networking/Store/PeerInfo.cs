// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Store
{
    public record PeerInfo(string PeerID, string Name, string Role, string Host, StreamPosition LastAppliedId, int Protocol);
}
