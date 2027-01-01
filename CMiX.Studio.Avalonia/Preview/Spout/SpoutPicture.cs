// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Runtime.InteropServices;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview.Spout;

// Reads one frame of a Spout sender, made small on the GPU, on its own D3D11 device.
internal sealed unsafe class SpoutPicture(D3D11 api, ComPtr<ID3D11Device> device, ComPtr<ID3D11DeviceContext> context) : IDisposable
{
    private const uint MaxPixels = 1280 * 720;
    private const int BytesPerPixel = 4;

    // Gives null when the machine has no hardware D3D11 device.
    public static SpoutPicture? Create()
    {
        var api = D3D11.GetApi(null);
        ComPtr<ID3D11Device> device = default;
        ComPtr<ID3D11DeviceContext> context = default;
        if (D3D11Shared.CreateHardwareDevice(api, ref device, ref context))
            return new SpoutPicture(api, device, context);

        api.Dispose();
        return null;
    }

    // Gives null when the sender cannot be read. Throws when the GPU refuses a texture of the copy.
    public SpoutFrame? Read(SpoutSenderInfo info)
    {
        ComPtr<ID3D11Texture2D> source = default;
        ComPtr<ID3D11Texture2D> staging = default;
        try
        {
            if (!info.IsR8G8B8A8 || D3D11Shared.OpenShared(device, info.Handle, ref source) < 0)
                return null;

            Texture2DDesc size;
            source.GetDesc(&size);
            int halvings = CountHalvings(size.Width, size.Height);
            uint width = Halve(size.Width, halvings);
            uint height = Halve(size.Height, halvings);
            CreateStaging(width, height, ref staging);
            if (halvings == 0)
                context.CopySubresourceRegion(staging, 0, 0, 0, 0, source, 0, (Box*)null);
            else
                CopyHalved(source, size.Width, size.Height, halvings, staging);
            return ReadPixels(staging, (int)width, (int)height);
        }
        finally
        {
            staging.Dispose();
            source.Dispose();
            // The GPU keeps a freed texture until the next flush.
            context.Flush();
        }
    }

    public void Dispose()
    {
        context.Dispose();
        context = default;
        device.Dispose();
        device = default;
        api.Dispose();
    }

    // The number of times to halve the two sides until the image has MaxPixels or less.
    private static int CountHalvings(uint width, uint height)
    {
        int halvings = 0;
        while (Halve(width, halvings) * Halve(height, halvings) > MaxPixels)
            halvings++;
        return halvings;
    }

    private static uint Halve(uint side, int halvings) => Math.Max(1, side >> halvings);

    private void CreateStaging(uint width, uint height, ref ComPtr<ID3D11Texture2D> staging)
    {
        var description = new Texture2DDesc(width, height, 1, 1, Format.FormatR8G8B8A8Unorm, new SampleDesc(1, 0),
            Usage.Staging, 0, (uint)CpuAccessFlag.Read, 0);
        SilkMarshal.ThrowHResult(device.CreateTexture2D(in description, null, ref staging));
    }

    // Halves the image on the GPU with mips and copies the smallest one.
    private void CopyHalved(ComPtr<ID3D11Texture2D> source, uint width, uint height, int halvings, ComPtr<ID3D11Texture2D> staging)
    {
        ComPtr<ID3D11Texture2D> mips = default;
        ComPtr<ID3D11ShaderResourceView> view = default;
        try
        {
            var description = new Texture2DDesc(width, height, (uint)halvings + 1, 1, Format.FormatR8G8B8A8Unorm, new SampleDesc(1, 0),
                Usage.Default, (uint)(BindFlag.ShaderResource | BindFlag.RenderTarget), 0, (uint)ResourceMiscFlag.GenerateMips);
            SilkMarshal.ThrowHResult(device.CreateTexture2D(in description, null, ref mips));
            SilkMarshal.ThrowHResult(device.CreateShaderResourceView(mips, null, ref view));
            context.CopySubresourceRegion(mips, 0, 0, 0, 0, source, 0, (Box*)null);
            context.GenerateMips(view);
            context.CopySubresourceRegion(staging, 0, 0, 0, 0, mips, (uint)halvings, (Box*)null);
        }
        finally
        {
            view.Dispose();
            mips.Dispose();
        }
    }

    // Waits for the GPU. A row of the texture can be longer than a row of the image.
    private SpoutFrame ReadPixels(ComPtr<ID3D11Texture2D> staging, int width, int height)
    {
        int rowSize = width * BytesPerPixel;
        var pixels = new byte[rowSize * height];
        MappedSubresource mapped;
        SilkMarshal.ThrowHResult(context.Map(staging, 0, Map.Read, 0, &mapped));
        for (int row = 0; row < height; row++)
            Marshal.Copy((nint)mapped.PData + row * (nint)mapped.RowPitch, pixels, row * rowSize, rowSize);
        context.Unmap(staging, 0);
        return new SpoutFrame(width, height, pixels);
    }
}
