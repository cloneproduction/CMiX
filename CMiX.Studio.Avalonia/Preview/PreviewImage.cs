// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;

namespace CMiX.Studio.Avalonia.Preview;

// Imports a D3D11 shared texture into Avalonia and shows it on one composition surface.
public sealed class PreviewImage : IPreviewImage
{
    private Compositor? compositor;
    private ICompositionGpuInterop? interop;
    private ICompositionImportedGpuImage? image;

    public CompositionDrawingSurface? Surface { get; private set; }

    public nint Handle { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public byte[]? DeviceLuid => interop?.DeviceLuid;

    public bool IsLost => interop?.IsLost ?? false;

    public bool HasCompositor => compositor != null;

    public void Attach(Compositor compositorOfPanel)
    {
        compositor ??= compositorOfPanel;
    }

    public async Task<bool> ReadInterop()
    {
        var asked = compositor!;
        var found = await asked.TryGetCompositionGpuInterop();
        if (compositor != asked)
            return false;

        interop = found;
        if (found == null)
            return false;

        return found.SupportedImageHandleTypes.Contains(KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureGlobalSharedHandle);
    }

    public async Task Import(nint handle, uint width, uint height)
    {
        FreeImage();
        var properties = new PlatformGraphicsExternalImageProperties
        {
            Width = (int)width,
            Height = (int)height,
            Format = PlatformGraphicsExternalImageFormat.R8G8B8A8UNorm,
            TopLeftOrigin = true,
        };
        var platformHandle = new PlatformHandle(handle, KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureGlobalSharedHandle);
        var imported = interop!.ImportImage(platformHandle, properties);
        image = imported;
        Handle = handle;
        await imported.ImportCompleted;

        // A free or a new import during the wait keeps its own state.
        if (image != imported)
            return;

        Width = (int)width;
        Height = (int)height;
    }

    public async Task Update()
    {
        Surface ??= compositor!.CreateDrawingSurface();
        await Surface.UpdateWithKeyedMutexAsync(image!, 0, 0);
    }

    public void FreeImage()
    {
        if (image != null)
            _ = image.DisposeAsync();

        image = null;
        Handle = 0;
        Width = 0;
        Height = 0;
    }

    public void Free()
    {
        FreeImage();
        interop = null;
        Surface?.Dispose();
        Surface = null;
        compositor = null;
    }
}
