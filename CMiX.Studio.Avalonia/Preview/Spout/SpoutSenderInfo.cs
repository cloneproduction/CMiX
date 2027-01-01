// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.IO.MemoryMappedFiles;

namespace CMiX.Studio.Avalonia.Preview.Spout;

// This is the SharedTextureInfo that Spout writes in the map named after the sender.
public sealed record SpoutSenderInfo(nint Handle, uint Width, uint Height, uint Format)
{
    private const int InfoSize = 280;
    private const long HandleOffset = 0;
    private const long WidthOffset = 4;
    private const long HeightOffset = 8;
    private const long FormatOffset = 12;

    public bool IsR8G8B8A8 =>
        Format == (uint)Silk.NET.DXGI.Format.FormatR8G8B8A8Unorm
        || Format == (uint)Silk.NET.DXGI.Format.FormatR8G8B8A8UnormSrgb;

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
            handle = view.ReadUInt32(HandleOffset);
            width = view.ReadUInt32(WidthOffset);
            height = view.ReadUInt32(HeightOffset);
            format = view.ReadUInt32(FormatOffset);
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
