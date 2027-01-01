// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview.Spout;

// The D3D11 calls that the copy and the test sender share: a hardware device, and the open of a shared texture.
// A new pointer goes into a local first: Direct3D writes to its address, and the garbage collector can move a field during the call.
internal static class D3D11Shared
{
    internal static unsafe bool CreateHardwareDevice(D3D11 api, ref ComPtr<ID3D11Device> device, ref ComPtr<ID3D11DeviceContext> context)
    {
        ComPtr<ID3D11Device> madeDevice = default;
        ComPtr<ID3D11DeviceContext> madeContext = default;
        int result = api.CreateDevice(default(ComPtr<IDXGIAdapter>), D3DDriverType.Hardware, 0,
            (uint)CreateDeviceFlag.BgraSupport, null, 0, D3D11.SdkVersion, ref madeDevice, null, ref madeContext);
        if (result < 0)
            return false;

        device = madeDevice;
        context = madeContext;
        return true;
    }

    internal static unsafe int OpenShared(ComPtr<ID3D11Device> device, nint handle, ref ComPtr<ID3D11Texture2D> texture)
    {
        ComPtr<ID3D11Texture2D> opened = default;
        int result = device.OpenSharedResource((void*)handle, SilkMarshal.GuidPtrOf<ID3D11Texture2D>(), (void**)opened.GetAddressOf());
        if (result >= 0)
            texture = opened;
        return result;
    }

    internal static unsafe nint SharedHandleOf(ComPtr<ID3D11Texture2D> texture)
    {
        using var resource = texture.QueryInterface<IDXGIResource>();
        void* handle;
        SilkMarshal.ThrowHResult(resource.GetSharedHandle(&handle));
        return (nint)handle;
    }
}
