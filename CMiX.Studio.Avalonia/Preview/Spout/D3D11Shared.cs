// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview.Spout;

// The D3D11 calls that the copy and the test sender share: a hardware device, and the open of a shared texture.
internal static class D3D11Shared
{
    internal static unsafe bool CreateHardwareDevice(D3D11 api, ref ComPtr<ID3D11Device> device, ref ComPtr<ID3D11DeviceContext> context)
    {
        int result = api.CreateDevice(default(ComPtr<IDXGIAdapter>), D3DDriverType.Hardware, 0,
            (uint)CreateDeviceFlag.BgraSupport, null, 0, D3D11.SdkVersion, ref device, null, ref context);
        return result >= 0;
    }

    internal static unsafe int OpenShared(ComPtr<ID3D11Device> device, nint handle, ref ComPtr<ID3D11Texture2D> texture)
    {
        return device.OpenSharedResource((void*)handle, SilkMarshal.GuidPtrOf<ID3D11Texture2D>(), (void**)texture.GetAddressOf());
    }

    internal static unsafe nint SharedHandleOf(ComPtr<ID3D11Texture2D> texture)
    {
        using var resource = texture.QueryInterface<IDXGIResource>();
        void* handle;
        SilkMarshal.ThrowHResult(resource.GetSharedHandle(&handle));
        return (nint)handle;
    }
}
