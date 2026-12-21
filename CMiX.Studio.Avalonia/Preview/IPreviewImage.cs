// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using Avalonia.Rendering.Composition;

namespace CMiX.Studio.Avalonia.Preview;

// The Avalonia GPU objects of the preview: the compositor, the interop, the imported image and the surface.
public interface IPreviewImage
{
    // The surface that every panel shows with its own surface visual. Null before the first update.
    CompositionDrawingSurface? Surface { get; }

    // The shared handle of the imported image. 0 when there is no image.
    nint Handle { get; }

    // The size of the image after its import completes. 0 when there is no image.
    int Width { get; }

    int Height { get; }

    // The LUID of the adapter of the interop. Null when there is no interop.
    byte[]? DeviceLuid { get; }

    bool IsLost { get; }

    // True from the first Attach until Free.
    bool HasCompositor { get; }

    // Keeps the first compositor until Free.
    void Attach(Compositor compositor);

    // Reads the interop of the compositor again. Gives false when it cannot import a D3D11 shared handle.
    Task<bool> ReadInterop();

    // Throws when the import fails.
    Task Import(nint handle, uint width, uint height);

    // Makes the surface when there is none, then copies the image into it.
    Task Update();

    void FreeImage();

    // Frees the interop, the image, the surface and the compositor. The next Attach starts again.
    void Free();
}
