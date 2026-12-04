// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking
{
    // The version of the data in the store. A store without a version holds version 1.
    public static class SyncProtocol
    {
        public const int Version = 1;

        // The name of the version field in the snapshot hash and in the heartbeat.
        public const string Field = "protocol";
    }
}
