// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Tests.Support;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview.Spout;

public class SpoutTextureCopyTests
{
    private const uint Unorm = 28;
    private const uint UnormSrgb = 29;
    private const uint HalfFloat = 10;
    private const uint Red = 0xFF0000FF;
    // R 20, G 100, B 200, A 128.
    private const uint Mixed = 0x80C86414;
    private const uint MixedRed = 0xFF141414;
    private const uint MixedGreen = 0xFF646464;
    private const uint MixedAlpha = 0xFF808080;

    private static SpoutSenderInfo InfoOf(SpoutTestSender sender, uint size, uint format) =>
        new(sender.Handle, size, size, format);

    [GpuFact]
    public void Create_OnAGpu_GivesAnAdapterLuidOf8Bytes()
    {
        using var copy = SpoutTextureCopy.Create()!;

        Assert.Equal(8, copy.AdapterLuid.Length);
    }

    [GpuFact]
    public void Copy_ARedSender_CopiesRedIntoThePreview()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var copy = SpoutTextureCopy.Create()!;

        var result = copy.Copy(InfoOf(sender, 64, Unorm));

        Assert.Equal(SpoutCopyResult.Copied, result);
        Assert.NotEqual(0, copy.PreviewHandle);
        Assert.Equal(64u, copy.PreviewWidth);
        Assert.Equal(64u, copy.PreviewHeight);
        Assert.Equal(Red, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_ASenderInSrgb_Copies()
    {
        using var sender = SpoutTestSender.Create(64, 64, UnormSrgb, Red)!;
        using var copy = SpoutTextureCopy.Create()!;

        Assert.Equal(SpoutCopyResult.Copied, copy.Copy(InfoOf(sender, 64, UnormSrgb)));
        Assert.Equal(Red, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_AHalfFloatFormat_GivesWrongFormat()
    {
        using var copy = SpoutTextureCopy.Create()!;

        Assert.Equal(SpoutCopyResult.WrongFormat, copy.Copy(new SpoutSenderInfo(0x1234, 64, 64, HalfFloat)));
    }

    [GpuFact]
    public void Copy_ABadHandle_GivesOpenFailed()
    {
        using var copy = SpoutTextureCopy.Create()!;

        Assert.Equal(SpoutCopyResult.OpenFailed, copy.Copy(new SpoutSenderInfo(0x1234, 64, 64, Unorm)));
        Assert.Equal(0, copy.PreviewHandle);
    }

    [GpuFact]
    public void Copy_ANewSize_MakesANewPreview()
    {
        using var small = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var large = SpoutTestSender.Create(128, 128, Unorm, Red)!;
        using var copy = SpoutTextureCopy.Create()!;

        copy.Copy(InfoOf(small, 64, Unorm));
        var result = copy.Copy(InfoOf(large, 128, Unorm));

        Assert.Equal(SpoutCopyResult.Copied, result);
        Assert.Equal(128u, copy.PreviewWidth);
        Assert.Equal(Red, large.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_AMapWithAnotherSize_TakesTheSizeOfTheTexture()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var copy = SpoutTextureCopy.Create()!;

        var result = copy.Copy(InfoOf(sender, 128, Unorm));

        Assert.Equal(SpoutCopyResult.Copied, result);
        Assert.Equal(64u, copy.PreviewWidth);
        Assert.Equal(64u, copy.PreviewHeight);
        Assert.Equal(Red, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_WhileAnotherDeviceHoldsThePreview_GivesBusy()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var copy = SpoutTextureCopy.Create()!;
        var info = InfoOf(sender, 64, Unorm);
        copy.Copy(info);

        Assert.True(sender.HoldPreview(copy.PreviewHandle));
        var result = copy.Copy(info);
        sender.ReleasePreview();

        Assert.Equal(SpoutCopyResult.Busy, result);
        Assert.Equal(SpoutCopyResult.Copied, copy.Copy(info));
    }

    [GpuFact]
    public void Copy_AfterTheHolderAbandonsThePreview_GivesCopyFailedThenCopiesAgain()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var copy = SpoutTextureCopy.Create()!;
        var info = InfoOf(sender, 64, Unorm);
        copy.Copy(info);

        Assert.True(sender.HoldPreview(copy.PreviewHandle));
        sender.AbandonPreview();

        Assert.Equal(SpoutCopyResult.CopyFailed, copy.Copy(info));
        Assert.Equal(SpoutCopyResult.Copied, copy.Copy(info));
        Assert.Equal(Red, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_AfterClose_OpensTheSenderAgain()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var copy = SpoutTextureCopy.Create()!;
        var info = InfoOf(sender, 64, Unorm);
        copy.Copy(info);

        copy.Close();
        Assert.Equal(0, copy.PreviewHandle);
        var result = copy.Copy(info);

        Assert.Equal(SpoutCopyResult.Copied, result);
        Assert.NotEqual(0, copy.PreviewHandle);
        Assert.Equal(Red, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuTheory]
    [InlineData(PreviewChannel.All, Unorm, Mixed)]
    [InlineData(PreviewChannel.All, UnormSrgb, Mixed)]
    [InlineData(PreviewChannel.Red, Unorm, MixedRed)]
    [InlineData(PreviewChannel.Red, UnormSrgb, MixedRed)]
    [InlineData(PreviewChannel.Green, Unorm, MixedGreen)]
    [InlineData(PreviewChannel.Green, UnormSrgb, MixedGreen)]
    [InlineData(PreviewChannel.Blue, Unorm, 0xFFC8C8C8)]
    [InlineData(PreviewChannel.Blue, UnormSrgb, 0xFFC8C8C8)]
    [InlineData(PreviewChannel.Alpha, Unorm, MixedAlpha)]
    [InlineData(PreviewChannel.Alpha, UnormSrgb, MixedAlpha)]
    public void Copy_AChannel_WritesItsBytesAsGray(PreviewChannel channel, uint format, uint expected)
    {
        using var sender = SpoutTestSender.Create(64, 64, format, Mixed)!;
        using var copy = SpoutTextureCopy.CreateForChannel(channel)!;

        Assert.Equal(SpoutCopyResult.Copied, copy.Copy(InfoOf(sender, 64, format)));
        Assert.Equal(expected, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_AChannel_CoversTheFourCorners()
    {
        using var sender = SpoutTestSender.Create(64, 32, Unorm, Mixed)!;
        using var copy = SpoutTextureCopy.CreateForChannel(PreviewChannel.Green)!;

        copy.Copy(new SpoutSenderInfo(sender.Handle, 64, 32, Unorm));

        Assert.Equal(MixedGreen, sender.ReadPixelAt(copy.PreviewHandle, 0, 0));
        Assert.Equal(MixedGreen, sender.ReadPixelAt(copy.PreviewHandle, 63, 0));
        Assert.Equal(MixedGreen, sender.ReadPixelAt(copy.PreviewHandle, 0, 31));
        Assert.Equal(MixedGreen, sender.ReadPixelAt(copy.PreviewHandle, 63, 31));
    }

    [GpuFact]
    public void Copy_AChannelOfANewSize_CoversTheNewPreview()
    {
        using var small = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var large = SpoutTestSender.Create(128, 128, Unorm, Mixed)!;
        using var copy = SpoutTextureCopy.CreateForChannel(PreviewChannel.Red)!;

        copy.Copy(InfoOf(small, 64, Unorm));
        var result = copy.Copy(InfoOf(large, 128, Unorm));

        Assert.Equal(SpoutCopyResult.Copied, result);
        Assert.Equal(128u, copy.PreviewWidth);
        Assert.Equal(MixedRed, large.ReadPixelAt(copy.PreviewHandle, 127, 127));
    }

    [GpuFact]
    public void Copy_AChannelAfterClose_CopiesAgain()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Mixed)!;
        using var copy = SpoutTextureCopy.CreateForChannel(PreviewChannel.Alpha)!;
        var info = InfoOf(sender, 64, Unorm);
        copy.Copy(info);

        copy.Close();
        Assert.Equal(0, copy.PreviewHandle);

        Assert.Equal(SpoutCopyResult.Copied, copy.Copy(info));
        Assert.Equal(MixedAlpha, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Copy_AChannelWhileAnotherDeviceHoldsThePreview_GivesBusyThenCopies()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Mixed)!;
        using var copy = SpoutTextureCopy.CreateForChannel(PreviewChannel.Green)!;
        var info = InfoOf(sender, 64, Unorm);
        copy.Copy(info);

        Assert.True(sender.HoldPreview(copy.PreviewHandle));
        var result = copy.Copy(info);
        sender.ReleasePreview();

        Assert.Equal(SpoutCopyResult.Busy, result);
        Assert.Equal(SpoutCopyResult.Copied, copy.Copy(info));
        Assert.Equal(MixedGreen, sender.ReadPixel(copy.PreviewHandle));
    }

    [GpuFact]
    public void Dispose_AChannelCopy50Times_LeavesNoReferenceToTheDevice()
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Mixed)!;
        for (var i = 0; i < 50; i++)
        {
            ComPtr<ID3D11Device> held = default;
            var copy = SpoutTextureCopy.CreateWithPass((device, context) =>
            {
                held = D3D11References.Hold(device);
                return new ChannelPass(device, context, PreviewChannel.Blue);
            })!;
            Assert.Equal(SpoutCopyResult.Copied, copy.Copy(InfoOf(sender, 64, Unorm)));

            copy.Dispose();

            Assert.Equal(0u, D3D11References.Release(held));
        }
    }
}
