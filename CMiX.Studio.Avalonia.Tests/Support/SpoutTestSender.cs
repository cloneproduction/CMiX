// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Preview.Spout;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A shared texture of one color on its own D3D11 device, as a Spout sender makes it. The tests use it.
internal sealed unsafe class SpoutTestSender : IDisposable
{
    private const uint HoldTimeoutMilliseconds = 1000;

    private readonly D3D11 api;
    private ComPtr<ID3D11Device> device;
    private ComPtr<ID3D11DeviceContext> context;
    private ComPtr<ID3D11Texture2D> texture;
    private ComPtr<ID3D11Texture2D> heldPreview;
    private ComPtr<IDXGIKeyedMutex> heldMutex;

    private SpoutTestSender(D3D11 api, ComPtr<ID3D11Device> device, ComPtr<ID3D11DeviceContext> context)
    {
        this.api = api;
        this.device = device;
        this.context = context;
    }

    public nint Handle { get; private set; }

    // Gives null when the machine has no hardware D3D11 device. The format has 4 bytes per pixel.
    public static SpoutTestSender? Create(uint width, uint height, uint format, uint color)
    {
        var api = D3D11.GetApi(null);
        ComPtr<ID3D11Device> device = default;
        ComPtr<ID3D11DeviceContext> context = default;
        if (!D3D11Shared.CreateHardwareDevice(api, ref device, ref context))
        {
            api.Dispose();
            return null;
        }

        var sender = new SpoutTestSender(api, device, context);
        sender.MakeTexture(width, height, format, color);
        return sender;
    }

    // Takes key 0 of the keyed mutex of a preview texture and keeps it until ReleasePreview.
    public bool HoldPreview(nint previewHandle)
    {
        SilkMarshal.ThrowHResult(D3D11Shared.OpenShared(device, previewHandle, ref heldPreview));
        heldMutex = heldPreview.QueryInterface<IDXGIKeyedMutex>();
        return heldMutex.AcquireSync(0, HoldTimeoutMilliseconds) == 0;
    }

    public void ReleasePreview()
    {
        if (heldMutex.Handle != null)
        {
            heldMutex.ReleaseSync(0);
            context.Flush();
        }
        heldMutex.Dispose();
        heldMutex = default;
        heldPreview.Dispose();
        heldPreview = default;
    }

    // Frees the held preview without ReleaseSync, so the key of its mutex is abandoned.
    public void AbandonPreview()
    {
        heldMutex.Dispose();
        heldMutex = default;
        heldPreview.Dispose();
        heldPreview = default;
        context.Flush();
    }

    // Reads the first pixel of a shared texture with a keyed mutex, under key 0.
    public uint ReadPixel(nint handle) => ReadPixelAt(handle, 0, 0);

    public uint ReadPixelAt(nint handle, uint x, uint y)
    {
        ComPtr<ID3D11Texture2D> shared = default;
        ComPtr<IDXGIKeyedMutex> mutex = default;
        ComPtr<ID3D11Texture2D> staging = default;
        try
        {
            SilkMarshal.ThrowHResult(D3D11Shared.OpenShared(device, handle, ref shared));
            mutex = shared.QueryInterface<IDXGIKeyedMutex>();
            Texture2DDesc sharedDescription;
            shared.GetDesc(&sharedDescription);

            var description = new Texture2DDesc
            {
                Width = sharedDescription.Width, Height = sharedDescription.Height, MipLevels = 1, ArraySize = 1,
                Format = Format.FormatR8G8B8A8Unorm, SampleDesc = new SampleDesc(1, 0),
                Usage = Usage.Staging, CPUAccessFlags = (uint)CpuAccessFlag.Read,
            };
            SilkMarshal.ThrowHResult(device.CreateTexture2D(in description, null, ref staging));

            int acquired = mutex.AcquireSync(0, HoldTimeoutMilliseconds);
            if (acquired != 0)
            {
                throw new InvalidOperationException($"AcquireSync gave 0x{acquired:X}.");
            }

            context.CopyResource(staging, shared);
            mutex.ReleaseSync(0);
            context.Flush();

            MappedSubresource mapped;
            SilkMarshal.ThrowHResult(context.Map(staging, 0, Map.Read, 0, &mapped));
            uint pixel = *(uint*)((byte*)mapped.PData + y * mapped.RowPitch + x * sizeof(uint));
            context.Unmap(staging, 0);
            return pixel;
        }
        finally
        {
            staging.Dispose();
            mutex.Dispose();
            shared.Dispose();
        }
    }

    public void Dispose()
    {
        ReleasePreview();
        texture.Dispose();
        texture = default;
        context.Dispose();
        context = default;
        device.Dispose();
        device = default;
        api.Dispose();
    }

    private void MakeTexture(uint width, uint height, uint format, uint color)
    {
        var pixels = new uint[width * height];
        Array.Fill(pixels, color);
        var description = new Texture2DDesc
        {
            Width = width, Height = height, MipLevels = 1, ArraySize = 1,
            Format = (Format)format, SampleDesc = new SampleDesc(1, 0),
            Usage = Usage.Default, BindFlags = (uint)(BindFlag.ShaderResource | BindFlag.RenderTarget),
            MiscFlags = (uint)ResourceMiscFlag.Shared,
        };
        fixed (uint* data = pixels)
        {
            var initial = new SubresourceData { PSysMem = data, SysMemPitch = width * 4 };
            ComPtr<ID3D11Texture2D> madeTexture = default;
            SilkMarshal.ThrowHResult(device.CreateTexture2D(in description, &initial, ref madeTexture));
            texture = madeTexture;
        }

        context.Flush();
        Handle = D3D11Shared.SharedHandleOf(texture);
    }
}
