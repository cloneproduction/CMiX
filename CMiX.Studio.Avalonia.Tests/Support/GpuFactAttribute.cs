// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Preview.Spout;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A fact that runs only when the machine has a hardware D3D11 device. Else it is skipped.
public sealed class GpuFactAttribute : FactAttribute
{
    public GpuFactAttribute()
    {
        using var copy = SpoutTextureCopy.Create();
        if (copy == null)
            Skip = "No hardware D3D11 device";
    }
}
