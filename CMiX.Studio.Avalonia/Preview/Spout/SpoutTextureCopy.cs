// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview.Spout;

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
    // Null when the copy takes all the channels.
    private ChannelPass? channelPass;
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
        if (!D3D11Shared.CreateHardwareDevice(api, ref device, ref context))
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

    // Gives null as Create does. Throws when the GPU objects of the channel cannot be made.
    public static SpoutTextureCopy? CreateForChannel(PreviewChannel channel)
    {
        if (channel == PreviewChannel.All)
            return Create();

        return CreateWithPass((device, context) => new ChannelPass(device, context, channel));
    }

    internal static SpoutTextureCopy? CreateWithPass(Func<ComPtr<ID3D11Device>, ComPtr<ID3D11DeviceContext>, ChannelPass> createPass)
    {
        var copy = Create();
        if (copy == null)
            return null;

        try
        {
            copy.channelPass = createPass(copy.device, copy.context);
            return copy;
        }
        catch
        {
            copy.Dispose();
            throw;
        }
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
            var openResult = Open(info);
            if (openResult != SpoutCopyResult.Copied)
            {
                ReleaseTextures();
                if (IsDeviceLost())
                    return SpoutCopyResult.DeviceLost;
                return openResult;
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
            return SpoutCopyResult.CopyFailed;
        }

        if (channelPass is null)
            context.CopyResource(preview, source);
        else
            channelPass.Draw(source);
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
        channelPass?.Dispose();
        channelPass = null;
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

    private unsafe SpoutCopyResult Open(SpoutSenderInfo info)
    {
        if (D3D11Shared.OpenShared(device, info.Handle, ref source) < 0)
            return SpoutCopyResult.OpenFailed;

        Texture2DDesc sourceDescription;
        source.GetDesc(&sourceDescription);

        var description = new Texture2DDesc
        {
            Width = sourceDescription.Width, Height = sourceDescription.Height, MipLevels = 1, ArraySize = 1,
            Format = Format.FormatR8G8B8A8Unorm, SampleDesc = new SampleDesc(1, 0),
            Usage = Usage.Default, BindFlags = (uint)(BindFlag.ShaderResource | BindFlag.RenderTarget),
            MiscFlags = (uint)ResourceMiscFlag.SharedKeyedmutex,
        };
        ComPtr<ID3D11Texture2D> madePreview = default;
        if (device.CreateTexture2D(in description, null, ref madePreview) < 0)
            return SpoutCopyResult.CopyFailed;
        preview = madePreview;

        if (channelPass != null && !channelPass.Open(preview, sourceDescription.Width, sourceDescription.Height))
            return SpoutCopyResult.CopyFailed;

        previewMutex = preview.QueryInterface<IDXGIKeyedMutex>();
        PreviewHandle = D3D11Shared.SharedHandleOf(preview);
        PreviewWidth = sourceDescription.Width;
        PreviewHeight = sourceDescription.Height;
        opened = info;
        return SpoutCopyResult.Copied;
    }

    private bool IsDeviceLost()
    {
        return device.GetDeviceRemovedReason() != 0;
    }

    private void ReleaseTextures()
    {
        channelPass?.ReleaseTextures();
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
