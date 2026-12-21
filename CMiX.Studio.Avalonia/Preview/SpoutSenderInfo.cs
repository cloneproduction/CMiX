// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.IO.MemoryMappedFiles;

namespace CMiX.Studio.Avalonia.Preview;

// This is the SharedTextureInfo that Spout writes in the map named after the sender.
public sealed record SpoutSenderInfo(nint Handle, uint Width, uint Height, uint Format)
{
    private const int InfoSize = 280;

    public static SpoutSenderInfo? Read(string senderName)
    {
        uint handle;
        uint width;
        uint height;
        uint format;
        try
        {
            using var map = MemoryMappedFile.OpenExisting(senderName, MemoryMappedFileRights.Read);
            using var view = map.CreateViewAccessor(0, InfoSize, MemoryMappedFileAccess.Read);
            handle = view.ReadUInt32(0);
            width = view.ReadUInt32(4);
            height = view.ReadUInt32(8);
            format = view.ReadUInt32(12);
        }
        catch (FileNotFoundException)
        {
            return null;
        }

        if (width == 0 || height == 0)
            return null;

        return new SpoutSenderInfo((nint)(int)handle, width, height, format);
    }
}
