// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Runtime.InteropServices;
using System.Text;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;

namespace CMiX.Studio.Avalonia.Preview.Spout;

// Writes one channel of a texture as gray into another texture, with alpha 1. The owner of the device frees the pass first.
internal sealed unsafe class ChannelPass : IDisposable
{
    private const string ChannelShader = """
        Texture2D<float4> image : register(t0);
        cbuffer Channel : register(b0) { float4 mask; };

        float4 Vertex(uint id : SV_VertexID) : SV_Position
        {
            return float4(id == 2 ? 3 : -1, id == 1 ? 3 : -1, 0, 1);
        }

        float4 Pixel(float4 position : SV_Position) : SV_Target
        {
            float value = dot(image.Load(int3(position.xy, 0)), mask);
            return float4(value, value, value, 1);
        }
        """;

    private readonly ComPtr<ID3D11Device> device;
    private readonly ComPtr<ID3D11DeviceContext> context;
    private ComPtr<ID3D11VertexShader> vertexShader;
    private ComPtr<ID3D11PixelShader> pixelShader;
    private ComPtr<ID3D11Buffer> mask;
    private ComPtr<ID3D11Texture2D> image;
    private ComPtr<ID3D11ShaderResourceView> imageView;
    private ComPtr<ID3D11RenderTargetView> targetView;
    private Viewport viewport;

    public ChannelPass(ComPtr<ID3D11Device> device, ComPtr<ID3D11DeviceContext> context, PreviewChannel channel)
        : this(device, context, channel, ChannelShader)
    {
    }

    public ChannelPass(ComPtr<ID3D11Device> device, ComPtr<ID3D11DeviceContext> context, PreviewChannel channel, string shader)
    {
        this.device = device;
        this.context = context;
        try
        {
            CreateShaders(shader);
            CreateMask(channel);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // Makes the texture and the views for one target. Gives false when the GPU refuses one.
    public bool Open(ComPtr<ID3D11Texture2D> target, uint width, uint height)
    {
        ReleaseTextures();
        // The format 28 keeps the bytes of a sender in sRGB.
        var description = new Texture2DDesc
        {
            Width = width, Height = height, MipLevels = 1, ArraySize = 1,
            Format = Format.FormatR8G8B8A8Unorm, SampleDesc = new SampleDesc(1, 0),
            Usage = Usage.Default, BindFlags = (uint)BindFlag.ShaderResource,
        };
        viewport = new Viewport(0, 0, width, height, 0, 1);

        ComPtr<ID3D11Texture2D> madeImage = default;
        if (device.CreateTexture2D(in description, null, ref madeImage) < 0)
            return false;
        image = madeImage;

        ComPtr<ID3D11ShaderResourceView> madeImageView = default;
        if (device.CreateShaderResourceView(image, null, ref madeImageView) < 0)
            return false;
        imageView = madeImageView;

        ComPtr<ID3D11RenderTargetView> madeTargetView = default;
        if (device.CreateRenderTargetView(target, null, ref madeTargetView) < 0)
            return false;
        targetView = madeTargetView;
        return true;
    }

    // Draws into the target of Open.
    public void Draw(ComPtr<ID3D11Texture2D> source)
    {
        context.CopyResource(image, source);

        var commands = context.Handle;
        var bounds = viewport;
        var output = targetView.Handle;
        var input = imageView.Handle;
        var constants = mask.Handle;
        commands->RSSetViewports(1, &bounds);
        commands->OMSetRenderTargets(1, &output, null);
        commands->IASetPrimitiveTopology(D3DPrimitiveTopology.D3DPrimitiveTopologyTrianglelist);
        commands->VSSetShader(vertexShader.Handle, null, 0);
        commands->PSSetShader(pixelShader.Handle, null, 0);
        commands->PSSetConstantBuffers(0, 1, &constants);
        commands->PSSetShaderResources(0, 1, &input);
        commands->Draw(3, 0);
        commands->ClearState();
    }

    public void ReleaseTextures()
    {
        targetView.Dispose();
        targetView = default;
        imageView.Dispose();
        imageView = default;
        image.Dispose();
        image = default;
    }

    public void Dispose()
    {
        ReleaseTextures();
        mask.Dispose();
        mask = default;
        pixelShader.Dispose();
        pixelShader = default;
        vertexShader.Dispose();
        vertexShader = default;
    }

    private void CreateShaders(string shader)
    {
        using var vertexCode = Compile(shader, "Vertex", "vs_5_0");
        ComPtr<ID3D11VertexShader> madeVertexShader = default;
        SilkMarshal.ThrowHResult(device.CreateVertexShader(vertexCode.GetBufferPointer(), vertexCode.GetBufferSize(),
            default(ComPtr<ID3D11ClassLinkage>), ref madeVertexShader));
        vertexShader = madeVertexShader;

        using var pixelCode = Compile(shader, "Pixel", "ps_5_0");
        ComPtr<ID3D11PixelShader> madePixelShader = default;
        SilkMarshal.ThrowHResult(device.CreatePixelShader(pixelCode.GetBufferPointer(), pixelCode.GetBufferSize(),
            default(ComPtr<ID3D11ClassLinkage>), ref madePixelShader));
        pixelShader = madePixelShader;
    }

    private void CreateMask(PreviewChannel channel)
    {
        var values = stackalloc float[4];
        values[IndexOf(channel)] = 1;
        var description = new BufferDesc(4 * sizeof(float), Usage.Immutable, (uint)BindFlag.ConstantBuffer);
        var data = new SubresourceData(values);
        ComPtr<ID3D11Buffer> madeMask = default;
        SilkMarshal.ThrowHResult(device.CreateBuffer(in description, in data, ref madeMask));
        mask = madeMask;
    }

    private static int IndexOf(PreviewChannel channel) => channel switch
    {
        PreviewChannel.Red => 0,
        PreviewChannel.Green => 1,
        PreviewChannel.Blue => 2,
        PreviewChannel.Alpha => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, null),
    };

    private static ComPtr<ID3D10Blob> Compile(string shader, string entryPoint, string target)
    {
        var text = Encoding.ASCII.GetBytes(shader);
        ComPtr<ID3D10Blob> code = default;
        ComPtr<ID3D10Blob> errors = default;
        int result = D3DCompile(text, (nuint)text.Length, null, 0, 0, entryPoint, target, 0, 0, code.GetAddressOf(), errors.GetAddressOf());
        using (errors)
        {
            if (result >= 0)
                return code;

            code.Dispose();
            var message = $"0x{result:X8}";
            if (errors.Handle != null)
                message = Marshal.PtrToStringAnsi((nint)errors.GetBufferPointer())!.Trim();
            throw new InvalidOperationException(message);
        }
    }

    [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int D3DCompile(byte[] source, nuint length, string? name, nint defines, nint include, string entryPoint,
        string target, uint flags, uint effectFlags, ID3D10Blob** code, ID3D10Blob** errors);
}
