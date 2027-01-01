// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview.Spout;

public class SpoutSenderInfoTests
{
    private const uint HighHandle = 0x80001234;

    [Fact]
    public void Read_ASenderWithAHighHandle_GivesTheSignExtendedHandleAndTheValues()
    {
        var name = Guid.NewGuid().ToString();
        using var map = SpoutTestMap.Create(name, HighHandle, 1920, 1080, 28);

        var info = SpoutSenderInfo.Read(name);

        Assert.NotNull(info);
        Assert.Equal(unchecked((nint)(int)HighHandle), info.Handle);
        Assert.True(info.Handle < 0);
        Assert.Equal(1920u, info.Width);
        Assert.Equal(1080u, info.Height);
        Assert.Equal(28u, info.Format);
    }

    [Theory]
    [InlineData(28u, true)]
    [InlineData(29u, true)]
    [InlineData(10u, false)]
    public void IsR8G8B8A8_AFormat_GivesTrueOnlyForTheTwoR8G8B8A8Formats(uint format, bool expected)
    {
        Assert.Equal(expected, new SpoutSenderInfo(0x1234, 64, 64, format).IsR8G8B8A8);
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
        using var map = SpoutTestMap.Create(name, HighHandle, 0, 1080, 28);

        Assert.Null(SpoutSenderInfo.Read(name));
    }
}
