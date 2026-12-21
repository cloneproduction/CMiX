// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO.MemoryMappedFiles;
using CMiX.Studio.Avalonia.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class SpoutSenderInfoTests
{
    private const uint HighHandle = 0x80001234;

    private static MemoryMappedFile CreateMap(string name, uint handle, uint width, uint height, uint format)
    {
        var map = MemoryMappedFile.CreateNew(name, 280);
        using var view = map.CreateViewAccessor(0, 280);
        view.Write(0, handle);
        view.Write(4, width);
        view.Write(8, height);
        view.Write(12, format);
        return map;
    }

    [Fact]
    public void Read_ASenderWithAHighHandle_GivesTheSignExtendedHandleAndTheValues()
    {
        var name = Guid.NewGuid().ToString();
        using var map = CreateMap(name, HighHandle, 1920, 1080, 28);

        var info = SpoutSenderInfo.Read(name);

        Assert.NotNull(info);
        Assert.Equal(unchecked((nint)(int)HighHandle), info.Handle);
        Assert.True(info.Handle < 0);
        Assert.Equal(1920u, info.Width);
        Assert.Equal(1080u, info.Height);
        Assert.Equal(28u, info.Format);
    }

    [Fact]
    public void Read_AMissingSender_GivesNull()
    {
        Assert.Null(SpoutSenderInfo.Read(Guid.NewGuid().ToString()));
    }

    [Fact]
    public void Read_AWidthOfZero_GivesNull()
    {
        var name = Guid.NewGuid().ToString();
        using var map = CreateMap(name, HighHandle, 0, 1080, 28);

        Assert.Null(SpoutSenderInfo.Read(name));
    }
}
