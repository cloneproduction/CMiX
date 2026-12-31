// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Counts the references to a D3D11 device that are left after the code frees it.
internal static unsafe class D3D11References
{
    public static ComPtr<ID3D11Device> Hold(ComPtr<ID3D11Device> device)
    {
        device.Handle->AddRef();
        return device;
    }

    // Frees the reference of Hold. Gives the number of the others.
    public static uint Release(ComPtr<ID3D11Device> device) => device.Handle->Release();
}
