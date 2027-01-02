// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Sync.Store;

// The store holds older data than the peer knows, so it refuses a write.
public sealed class StoreBehindException : Exception
{
    public const string Text = "Redis holds older data.";

    public StoreBehindException() : base(Text)
    {
    }
}
