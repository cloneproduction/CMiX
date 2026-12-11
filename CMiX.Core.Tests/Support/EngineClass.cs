// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // A class of the engine patch that Factory can create. The name has no version suffix.
    internal sealed record EngineClass(string Category, string Name)
    {
        public override string ToString() => $"{Category}.{Name}";
    }
}
