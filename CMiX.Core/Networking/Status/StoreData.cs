// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Status
{
    // The data of the store, seen from this version of the protocol.
    internal enum StoreData
    {
        Empty,
        Same,
        Older,
        Newer
    }
}
