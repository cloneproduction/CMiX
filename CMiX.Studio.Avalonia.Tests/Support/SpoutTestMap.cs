// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO.MemoryMappedFiles;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The memory map of a Spout sender: handle, width, height and format at the start. The tests use it.
public static class SpoutTestMap
{
    private const int MapSize = 280;

    public static MemoryMappedFile Create(string name, uint format)
    {
        return Create(name, 0x1234u, 1920u, 1080u, format);
    }

    public static MemoryMappedFile Create(string name, uint handle, uint width, uint height, uint format)
    {
        var map = MemoryMappedFile.CreateNew(name, MapSize);
        using var view = map.CreateViewAccessor(0, MapSize);
        view.Write(0, handle);
        view.Write(4, width);
        view.Write(8, height);
        view.Write(12, format);
        return map;
    }
}
