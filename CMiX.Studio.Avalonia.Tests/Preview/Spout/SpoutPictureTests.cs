// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.InteropServices;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview.Spout;

public class SpoutPictureTests
{
    private const uint Unorm = 28;
    private const uint UnormSrgb = 29;
    private const uint HalfFloat = 10;
    private const uint Red = 0xFF0000FF;
    // R 20, G 100, B 200, A 128.
    private const uint Mixed = 0x80C86414;

    [GpuTheory]
    [InlineData(1920, 1080, Unorm, 960, 540)]
    [InlineData(1920, 1080, UnormSrgb, 960, 540)]
    [InlineData(11520, 1080, Unorm, 2880, 270)]
    [InlineData(1280, 720, Unorm, 1280, 720)]
    [InlineData(64, 64, Unorm, 64, 64)]
    [InlineData(64, 64, UnormSrgb, 64, 64)]
    [InlineData(101, 51, Unorm, 101, 51)]
    public void Read_ASenderOfOneColor_GivesTheSmallSizeInThisColor(uint width, uint height, uint format, int expectedWidth, int expectedHeight)
    {
        using var sender = SpoutTestSender.Create(width, height, format, Mixed)!;
        using var picture = SpoutPicture.Create()!;

        var frame = picture.Read(new SpoutSenderInfo(sender.Handle, width, height, format));

        AssertFrame(frame, expectedWidth, expectedHeight, Mixed);
    }

    [GpuFact]
    public void Read_ABadHandle_GivesNull()
    {
        using var picture = SpoutPicture.Create()!;

        Assert.Null(picture.Read(new SpoutSenderInfo(0x1234, 64, 64, Unorm)));
    }

    [GpuFact]
    public void Read_AHalfFloatFormat_GivesNull()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var picture = SpoutPicture.Create()!;

        Assert.Null(picture.Read(new SpoutSenderInfo(sender.Handle, 64, 64, HalfFloat)));
    }

    [GpuFact]
    public void Read_TwoTimes_GivesTheTwoFrames()
    {
        using var large = SpoutTestSender.Create(1920, 1080, Unorm, Red)!;
        using var small = SpoutTestSender.Create(64, 64, Unorm, Mixed)!;
        using var picture = SpoutPicture.Create()!;

        var first = picture.Read(new SpoutSenderInfo(large.Handle, 1920, 1080, Unorm));
        var second = picture.Read(new SpoutSenderInfo(small.Handle, 64, 64, Unorm));
        var firstAgain = picture.Read(new SpoutSenderInfo(large.Handle, 1920, 1080, Unorm));

        AssertFrame(first, 960, 540, Red);
        AssertFrame(second, 64, 64, Mixed);
        AssertFrame(firstAgain, 960, 540, Red);
    }

    [GpuFact]
    public void Read_AfterABadHandle_GivesTheFrame()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var picture = SpoutPicture.Create()!;
        picture.Read(new SpoutSenderInfo(0x1234, 64, 64, Unorm));

        var frame = picture.Read(new SpoutSenderInfo(sender.Handle, 64, 64, Unorm));

        AssertFrame(frame, 64, 64, Red);
    }

    [GpuFact]
    public void Dispose_WithNoRead_DoesNotThrow()
    {
        var picture = SpoutPicture.Create();

        Assert.NotNull(picture);
        picture.Dispose();
    }

    private static void AssertFrame(SpoutFrame? frame, int width, int height, uint color)
    {
        Assert.NotNull(frame);
        Assert.Equal(width, frame.Width);
        Assert.Equal(height, frame.Height);
        var pixels = MemoryMarshal.Cast<byte, uint>(frame.Pixels);
        Assert.Equal(width * height, pixels.Length);
        int other = pixels.IndexOfAnyExcept(color);
        Assert.True(other < 0, other < 0 ? null : $"Pixel {other} is 0x{pixels[other]:X8}, not 0x{color:X8}.");
    }
}
