// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;

namespace CMiX.Studio.Avalonia.Preview.Spout;

// Owns the copy of the Spout sender and checks that the image can take it.
internal sealed class PreviewCopy
{
    private readonly IPreviewImage image;
    private readonly Func<SpoutTextureCopy?> create;

    public PreviewCopy(IPreviewImage image, Func<SpoutTextureCopy?> create)
    {
        this.image = image;
        this.create = create;
    }

    // Null before the first check, after Free, and when the GPU cannot copy.
    public SpoutTextureCopy? Texture { get; private set; }

    // True when the image shows the current texture of the copy.
    public bool IsImported =>
        Texture != null
        && image.Handle != 0
        && image.Handle == Texture.PreviewHandle
        && image.Width == (int)Texture.PreviewWidth
        && image.Height == (int)Texture.PreviewHeight;

    // Makes the copy when there is none. Gives None when the copy and the image are on the same GPU.
    public PreviewProblem CheckGpu()
    {
        Texture ??= create();
        if (Texture == null)
            return PreviewProblem.NoGpuPreview;

        if (image.DeviceLuid == null || !image.DeviceLuid.SequenceEqual(Texture.AdapterLuid))
            return PreviewProblem.OtherGpu;

        if (image.IsLost)
            return PreviewProblem.DeviceLost;

        return PreviewProblem.None;
    }

    // Frees the image and the textures of the sender. The device stays.
    public void Close()
    {
        image.FreeImage();
        Texture?.Close();
    }

    // Frees the image and the device. The next check makes the copy again.
    public void Free()
    {
        image.FreeImage();
        Texture?.Dispose();
        Texture = null;
    }
}
