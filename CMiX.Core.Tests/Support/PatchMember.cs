// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // A member of CMiX.Core that a node of a VL patch calls.
    internal sealed record PatchMember(string Category, string Name)
    {
        public override string ToString() => $"{Category}.{Name}";
    }
}
