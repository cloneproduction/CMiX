// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview;

// Copies the texture of a Spout sender into a preview texture with a keyed mutex, on its own D3D11 device.
public sealed unsafe class SpoutTextureCopy : IDisposable
{
    private const uint FormatUnorm = 28;
    private const uint FormatUnormSrgb = 29;
    private const int DeviceRemoved = unchecked((int)0x887A0005);
    private const uint ReadTimeoutMilliseconds = 1000;

    private readonly D3D11 api;
    private ComPtr<ID3D11Device> device;
    private ComPtr<ID3D11DeviceContext> context;
    private ComPtr<ID3D11Texture2D> source;
    private ComPtr<ID3D11Texture2D> preview;
    private ComPtr<IDXGIKeyedMutex> previewMutex;
    private SpoutSenderInfo? opened;

    private SpoutTextureCopy(D3D11 api, ComPtr<ID3D11Device> device, ComPtr<ID3D11DeviceContext> context)
    {
        this.api = api;
        this.device = device;
        this.context = context;
    }

    public nint PreviewHandle { get; private set; }

    public uint PreviewWidth { get; private set; }

    public uint PreviewHeight { get; private set; }

    // Gives null when the machine has no hardware D3D11 device.
    public static SpoutTextureCopy? Create()
    {
        var api = D3D11.GetApi(null);
        ComPtr<ID3D11Device> device = default;
        ComPtr<ID3D11DeviceContext> context = default;
        if (!CreateHardwareDevice(api, ref device, ref context))
        {
            api.Dispose();
            return null;
        }

        return new SpoutTextureCopy(api, device, context);
    }

    internal static bool CreateHardwareDevice(D3D11 api, ref ComPtr<ID3D11Device> device, ref ComPtr<ID3D11DeviceContext> context)
    {
        int result = api.CreateDevice(default(ComPtr<IDXGIAdapter>), D3DDriverType.Hardware, 0,
            (uint)CreateDeviceFlag.BgraSupport, null, 0, D3D11.SdkVersion, ref device, null, ref context);
        return result >= 0;
    }

    internal static int OpenShared(ComPtr<ID3D11Device> device, nint handle, ref ComPtr<ID3D11Texture2D> texture)
    {
        return device.OpenSharedResource((void*)handle, SilkMarshal.GuidPtrOf<ID3D11Texture2D>(), (void**)texture.GetAddressOf());
    }

    internal static nint SharedHandleOf(ComPtr<ID3D11Texture2D> texture)
    {
        using var resource = texture.QueryInterface<IDXGIResource>();
        void* handle;
        SilkMarshal.ThrowHResult(resource.GetSharedHandle(&handle));
        return (nint)handle;
    }

    public SpoutCopyResult Copy(SpoutSenderInfo info)
    {
        if (info.Format != FormatUnorm && info.Format != FormatUnormSrgb)
            return SpoutCopyResult.WrongFormat;

        if (IsDeviceLost())
            return SpoutCopyResult.DeviceLost;

        if (info != opened)
        {
            ReleaseTextures();
            if (!Open(info))
            {
                ReleaseTextures();
                if (IsDeviceLost())
                    return SpoutCopyResult.DeviceLost;
                return SpoutCopyResult.OpenFailed;
            }
        }

        int acquired = previewMutex.AcquireSync(0, 0);
        if (acquired != 0)
        {
            if (acquired == DeviceRemoved || IsDeviceLost())
                return SpoutCopyResult.DeviceLost;
            return SpoutCopyResult.Busy;
        }

        context.CopyResource(preview, source);
        previewMutex.ReleaseSync(0);
        context.Flush();

        if (IsDeviceLost())
            return SpoutCopyResult.DeviceLost;
        return SpoutCopyResult.Copied;
    }

    // The 8 bytes of the LUID of the adapter: Low, then High.
    public byte[] AdapterLuid()
    {
        using var dxgiDevice = device.QueryInterface<IDXGIDevice>();
        ComPtr<IDXGIAdapter> adapter = default;
        SilkMarshal.ThrowHResult(dxgiDevice.GetAdapter(ref adapter));
        AdapterDesc description;
        int result = adapter.GetDesc(&description);
        adapter.Dispose();
        SilkMarshal.ThrowHResult(result);

        var luid = new byte[8];
        BitConverter.GetBytes(description.AdapterLuid.Low).CopyTo(luid, 0);
        BitConverter.GetBytes(description.AdapterLuid.High).CopyTo(luid, 4);
        return luid;
    }

    // Reads the first pixel of the preview under the keyed mutex. The tests use it.
    internal uint ReadPreviewPixel()
    {
        if (preview.Handle == null)
            throw new InvalidOperationException("No preview texture.");

        var description = new Texture2DDesc
        {
            Width = PreviewWidth, Height = PreviewHeight, MipLevels = 1, ArraySize = 1,
            Format = Format.FormatR8G8B8A8Unorm, SampleDesc = new SampleDesc(1, 0),
            Usage = Usage.Staging, CPUAccessFlags = (uint)CpuAccessFlag.Read,
        };
        ComPtr<ID3D11Texture2D> staging = default;
        SilkMarshal.ThrowHResult(device.CreateTexture2D(in description, null, ref staging));
        try
        {
            SilkMarshal.ThrowHResult(previewMutex.AcquireSync(0, ReadTimeoutMilliseconds));
            context.CopyResource(staging, preview);
            previewMutex.ReleaseSync(0);

            MappedSubresource mapped;
            SilkMarshal.ThrowHResult(context.Map(staging, 0, Map.Read, 0, &mapped));
            uint pixel = *(uint*)mapped.PData;
            context.Unmap(staging, 0);
            return pixel;
        }
        finally
        {
            staging.Dispose();
        }
    }

    public void Dispose()
    {
        ReleaseTextures();
        context.Dispose();
        context = default;
        device.Dispose();
        device = default;
        api.Dispose();
    }

    private bool Open(SpoutSenderInfo info)
    {
        if (OpenShared(device, info.Handle, ref source) < 0)
            return false;

        var description = new Texture2DDesc
        {
            Width = info.Width, Height = info.Height, MipLevels = 1, ArraySize = 1,
            Format = Format.FormatR8G8B8A8Unorm, SampleDesc = new SampleDesc(1, 0),
            Usage = Usage.Default, BindFlags = (uint)(BindFlag.ShaderResource | BindFlag.RenderTarget),
            MiscFlags = (uint)ResourceMiscFlag.SharedKeyedmutex,
        };
        if (device.CreateTexture2D(in description, null, ref preview) < 0)
            return false;

        previewMutex = preview.QueryInterface<IDXGIKeyedMutex>();
        PreviewHandle = SharedHandleOf(preview);
        PreviewWidth = info.Width;
        PreviewHeight = info.Height;
        opened = info;
        return true;
    }

    private bool IsDeviceLost()
    {
        return device.GetDeviceRemovedReason() != 0;
    }

    private void ReleaseTextures()
    {
        previewMutex.Dispose();
        previewMutex = default;
        preview.Dispose();
        preview = default;
        source.Dispose();
        source = default;
        opened = null;
        PreviewHandle = 0;
        PreviewWidth = 0;
        PreviewHeight = 0;
    }
}
