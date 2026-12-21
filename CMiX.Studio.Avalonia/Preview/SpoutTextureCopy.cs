// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview;

// Copies the texture of a Spout sender into a preview texture with a keyed mutex, on its own D3D11 device.
public sealed class SpoutTextureCopy : IDisposable
{
    private const int DeviceRemoved = unchecked((int)0x887A0005);
    private const int WaitTimeout = 0x102;

    private readonly D3D11 api;
    private ComPtr<ID3D11Device> device;
    private ComPtr<ID3D11DeviceContext> context;
    private ComPtr<ID3D11Texture2D> source;
    private ComPtr<ID3D11Texture2D> preview;
    private ComPtr<IDXGIKeyedMutex> previewMutex;
    private SpoutSenderInfo? opened;

    private SpoutTextureCopy(D3D11 api, ComPtr<ID3D11Device> device, ComPtr<ID3D11DeviceContext> context, byte[] adapterLuid)
    {
        this.api = api;
        this.device = device;
        this.context = context;
        AdapterLuid = adapterLuid;
    }

    // The 8 bytes of the LUID of the adapter: Low, then High.
    public byte[] AdapterLuid { get; }

    public nint PreviewHandle { get; private set; }

    public uint PreviewWidth { get; private set; }

    public uint PreviewHeight { get; private set; }

    // Gives null when the machine has no hardware D3D11 device or the adapter cannot be read.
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

        byte[]? luid = ReadAdapterLuid(device);
        if (luid == null)
        {
            context.Dispose();
            device.Dispose();
            api.Dispose();
            return null;
        }

        return new SpoutTextureCopy(api, device, context, luid);
    }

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

    public SpoutCopyResult Copy(SpoutSenderInfo info)
    {
        if (!info.IsR8G8B8A8)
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
        if (acquired == WaitTimeout)
            return SpoutCopyResult.Busy;

        if (acquired != 0)
        {
            if (acquired == DeviceRemoved || IsDeviceLost())
                return SpoutCopyResult.DeviceLost;
            ReleaseTextures();
            return SpoutCopyResult.OpenFailed;
        }

        context.CopyResource(preview, source);
        previewMutex.ReleaseSync(0);
        context.Flush();

        if (IsDeviceLost())
            return SpoutCopyResult.DeviceLost;
        return SpoutCopyResult.Copied;
    }

    // Frees the textures of a sender that is gone. The next copy opens the sender again.
    public void Close()
    {
        ReleaseTextures();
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

    // The 8 bytes of the LUID of the adapter: Low, then High. Gives null when the read fails.
    private static unsafe byte[]? ReadAdapterLuid(ComPtr<ID3D11Device> device)
    {
        try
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
        catch (Exception)
        {
            return null;
        }
    }

    private unsafe bool Open(SpoutSenderInfo info)
    {
        if (OpenShared(device, info.Handle, ref source) < 0)
            return false;

        Texture2DDesc sourceDescription;
        source.GetDesc(&sourceDescription);

        var description = new Texture2DDesc
        {
            Width = sourceDescription.Width, Height = sourceDescription.Height, MipLevels = 1, ArraySize = 1,
            Format = Format.FormatR8G8B8A8Unorm, SampleDesc = new SampleDesc(1, 0),
            Usage = Usage.Default, BindFlags = (uint)(BindFlag.ShaderResource | BindFlag.RenderTarget),
            MiscFlags = (uint)ResourceMiscFlag.SharedKeyedmutex,
        };
        if (device.CreateTexture2D(in description, null, ref preview) < 0)
            return false;

        previewMutex = preview.QueryInterface<IDXGIKeyedMutex>();
        PreviewHandle = SharedHandleOf(preview);
        PreviewWidth = sourceDescription.Width;
        PreviewHeight = sourceDescription.Height;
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
