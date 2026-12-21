// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class SpoutTextureCopyTests
{
    private const uint Unorm = 28;
    private const uint UnormSrgb = 29;
    private const uint HalfFloat = 10;
    private const uint Red = 0xFF0000FF;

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
}
