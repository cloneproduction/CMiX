// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.InteropServices;
using CMiX.Hap.Codec;
using CMiX.Hap.Playback;
using Stride.Graphics;

namespace CMiX.Engine.Texturing.Sources;

// Owns the BC textures of one frame layout, one texture per plane, at the padded size.
// Upload copies the planes of a new frame into the textures. A layout with other planes makes new textures:
// the next clip with planes of the same size and formats keeps them.
internal sealed class HapTexture : IDisposable
{
    private Texture?[] planes = Array.Empty<Texture?>();
    private HapFrameLayout? layout;
    private ClipFrame? uploaded;

    public HapFrameLayout? Layout => layout;

    public int PlaneCount => planes.Length;

    // Gives null when the layout has no plane at the index.
    public Texture? Plane(int index)
    {
        if (index >= planes.Length)
            return null;
        return planes[index];
    }

    // Returns true when the frame is a new frame and its planes are on the GPU.
    public bool Upload(ClipFrame frame, GraphicsDevice device, CommandList commandList)
    {
        if (ReferenceEquals(frame, uploaded))
            return false;
        if (!HasPlanesOf(frame.Layout))
            CreatePlanes(frame.Layout, device);
        layout = frame.Layout;
        // SetData takes a Span but only reads it.
        var bytes = MemoryMarshal.AsMemory(frame.Bytes).Span;
        for (var index = 0; index < planes.Length; index++)
        {
            var plane = bytes.Slice(frame.Layout.PlaneOffset(index), frame.Layout.PlaneByteCount(index));
            planes[index]!.SetData(commandList, plane);
        }
        uploaded = frame;
        return true;
    }

    // Forgets the last frame, so the textures hold no buffer of a closed clip. The textures stay for the next clip.
    public void ForgetFrame() => uploaded = null;

    public void Dispose()
    {
        DisposePlanes();
        layout = null;
        uploaded = null;
    }

    private void CreatePlanes(HapFrameLayout next, GraphicsDevice device)
    {
        DisposePlanes();
        planes = new Texture?[next.PlaneCount];
        for (var index = 0; index < planes.Length; index++)
        {
            var format = HapPixelFormat.Of(next, index);
            planes[index] = Texture.New2D(device, next.PaddedWidth, next.PaddedHeight, format,
                TextureFlags.ShaderResource, 1, GraphicsResourceUsage.Dynamic);
        }
    }

    // True when the textures have the plane count, the padded size and the pixel formats of the layout.
    private bool HasPlanesOf(HapFrameLayout next)
    {
        if (layout == null || planes.Length != next.PlaneCount)
            return false;
        if (layout.PaddedWidth != next.PaddedWidth || layout.PaddedHeight != next.PaddedHeight)
            return false;
        for (var index = 0; index < planes.Length; index++)
        {
            if (HapPixelFormat.Of(layout, index) != HapPixelFormat.Of(next, index))
                return false;
        }
        return true;
    }

    private void DisposePlanes()
    {
        foreach (var plane in planes)
            plane?.Dispose();
        planes = Array.Empty<Texture?>();
    }
}
