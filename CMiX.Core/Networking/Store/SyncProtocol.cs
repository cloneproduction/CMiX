// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;

namespace CMiX.Core.Networking.Store
{
    // The version of the data in the store. A store without a version holds version 1.
    public static class SyncProtocol
    {
        public const int Version = 5;

        // The name of the version field in the snapshot hash and in the peer key.
        public const string Field = "protocol";

        // The data of an older CMiX: its IDs differ, or from version 5 on its messages differ, so no peer loads it.
        public static bool IsOlder(int protocol) => protocol < Version;

        // The data of a newer CMiX: this build must get an update.
        public static bool IsNewer(int protocol) => protocol > Version;

        // A field that is not a number reads as version 1, as a missing field does.
        internal static int Parse(string value)
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var protocol))
                return protocol;

            return 1;
        }
    }
}
