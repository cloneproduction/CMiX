// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Store
{
    // The store holds older data than the peer knows, so it refuses a write.
    public sealed class StoreBehindException : Exception
    {
        public StoreBehindException() : base("Redis holds older data.")
        {
        }
    }
}
