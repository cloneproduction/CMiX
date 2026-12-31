// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A theory that runs only when the machine has a hardware D3D11 device. Else it is skipped.
public sealed class GpuTheoryAttribute : TheoryAttribute
{
    public GpuTheoryAttribute()
    {
        Skip = new GpuFactAttribute().Skip;
    }
}
