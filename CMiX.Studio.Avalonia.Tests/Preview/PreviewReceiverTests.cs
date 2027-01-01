// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Rendering.Composition;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewReceiverTests : IDisposable
{
    private const uint Unorm = 28;
    private const uint Red = 0xFF0000FF;

    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly string senderName = Guid.NewGuid().ToString();

    public void Dispose() => windows.Dispose();

    private void AdvanceTwoSeconds()
    {
        time.Now += time.TimestampFrequency * 2;
    }

    // The LUID of the adapter that the copy of the receiver uses.
    private static byte[] DefaultAdapterLuid()
    {
        using var copy = SpoutTextureCopy.Create()!;
        return copy.AdapterLuid;
    }

    [AvaloniaFact]
    public void Services_Main_GivesTheSingletonReceivers()
    {
        var provider = TestServiceProviderFactory.Create();

        Assert.Same(provider.GetRequiredService<PreviewReceivers>(), provider.GetRequiredService<Main>().PreviewReceivers);
    }

    [AvaloniaFact]
    public async Task Tick_NoSender_GivesNoSenderAndOneLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, new PreviewImage(), senderName);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.NoSender, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_ASenderWithFormat10_GivesWrongFormat()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, new PreviewImage(), senderName);
        using var map = SpoutTestMap.Create(senderName, 10);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.WrongFormat, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_TwiceInTheSameState_WritesOneLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, new PreviewImage(), senderName);

        await receiver.Tick();
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.NoSender, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_TheSenderAppearsWithAWrongFormat_WritesASecondLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, new PreviewImage(), senderName);

        await receiver.Tick();
        using var map = SpoutTestMap.Create(senderName, 10);
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.WrongFormat, receiver.Problem);
        Assert.Equal(2, log.All.Count);
    }

    [GpuFact]
    public Task Tick_ARedSender_ImportsAndUpdatesTheImage() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid() };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);

        await receiver.Tick();

        Assert.Equal(1, image.ImportCount);
        Assert.Equal(1, image.UpdateCount);
        Assert.Equal(64, receiver.ImageWidth);
        Assert.Equal(PreviewProblem.None, receiver.Problem);
        Assert.Equal(Red, sender.ReadPixel(image.Handle));
    });

    [AvaloniaFact]
    public async Task Tick_NoInterop_GivesNoGpuPreview()
    {
        var log = new Log(time);
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(log, time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, Unorm);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.NoGpuPreview, receiver.Problem);
        Assert.Equal(0, image.ImportCount);
        Assert.Single(log.All);
    }

    [GpuFact]
    public Task Tick_AnotherAdapter_GivesOtherGpu() => UiThread.Run(async () =>
    {
        var luid = DefaultAdapterLuid();
        luid[0] ^= 0xFF;
        var image = new FakePreviewImage { DeviceLuid = luid };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, Unorm);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.OtherGpu, receiver.Problem);
        Assert.Equal(0, image.ImportCount);
    });

    [GpuFact]
    public Task Tick_ABadHandle_GivesOtherGpu() => UiThread.Run(async () =>
    {
        using var map = SpoutTestMap.Create(senderName, 0x1234, 64, 64, Unorm);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid() };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.OtherGpu, receiver.Problem);
        Assert.Equal(0, image.ImportCount);
    });

    [GpuFact]
    public Task Tick_TheImportFailsTwice_GivesFailedAndOneLogLine() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var log = new Log(time);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid(), ImportThrows = true };
        using var receiver = new PreviewReceiver(log, time, image, senderName);

        await receiver.Tick();
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.Failed, receiver.Problem);
        Assert.Single(log.All);
        Assert.Equal(2, image.ImportCount);
        Assert.Equal(0, image.Handle);
        Assert.Equal(0, image.UpdateCount);
    });

    [GpuFact]
    public Task Tick_AShaderThatDoesNotCompileTwice_GivesFailedAndOneLogLineAndFreesTheDevice() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var log = new Log(time);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid() };
        var devices = new List<ComPtr<ID3D11Device>>();
        using var receiver = new PreviewReceiver(log, time, image, senderName, () => SpoutTextureCopy.CreateWithPass((device, context) =>
        {
            devices.Add(D3D11References.Hold(device));
            return new ChannelPass(device, context, PreviewChannel.Red, "not a shader");
        }));

        await receiver.Tick();
        Assert.Equal(PreviewProblem.Failed, receiver.Problem);
        await receiver.Tick();
        Assert.Single(devices);
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.Failed, receiver.Problem);
        Assert.Contains("the preview fails", Assert.Single(log.All).Text);
        Assert.Equal(0, image.ImportCount);
        Assert.Equal(2, devices.Count);
        Assert.All(devices, device => Assert.Equal(0u, D3D11References.Release(device)));
    });

    [GpuFact]
    public Task Tick_TheImageIsLost_GivesDeviceLostAndOneLogLine() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var log = new Log(time);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid(), IsLost = true };
        using var receiver = new PreviewReceiver(log, time, image, senderName);

        await receiver.Tick();
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.DeviceLost, receiver.Problem);
        Assert.Single(log.All, entry => entry.Text.Contains("the GPU device is lost"));
        Assert.Single(log.All);
        Assert.Equal(0, image.ImportCount);
    });

    [GpuFact]
    public Task Tick_TheHolderAbandonsThePreview_GivesFailedThenTheImageAgain() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var log = new Log(time);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid() };
        using var receiver = new PreviewReceiver(log, time, image, senderName);

        await receiver.Tick();
        Assert.Equal(PreviewProblem.None, receiver.Problem);
        Assert.True(sender.HoldPreview(image.Handle));
        sender.AbandonPreview();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.Failed, receiver.Problem);
        Assert.Single(log.All, entry => entry.Text.Contains("cannot copy the engine image"));

        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.None, receiver.Problem);
        Assert.Equal(2, image.ImportCount);
        Assert.Equal(2, log.All.Count);
    });

    [GpuFact]
    public Task Tick_TheCopyFailsInChinese_WritesTheWidthThenTheHeight() => UiThread.Run(() => LanguageScope.RunInChineseAsync(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 32, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 32, Unorm);
        var log = new Log(time);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid() };
        using var receiver = new PreviewReceiver(log, time, image, senderName);

        await receiver.Tick();
        Assert.True(sender.HoldPreview(image.Handle));
        sender.AbandonPreview();
        await receiver.Tick();

        Assert.Equal("预览：Studio 无法复制渲染引擎的图像（64 x 32）。", Assert.Single(log.All).Text);
    }));

    [GpuFact]
    public Task Tick_ASecondTickWhileOneRuns_ReturnsAtOnce() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid(), OnUpdate = () => held.Task };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);

        var first = receiver.Tick();
        var second = receiver.Tick();

        Assert.True(second.IsCompleted);
        Assert.False(first.IsCompleted);
        Assert.Equal(1, image.UpdateCount);
        held.SetResult();
        await first;
    });

    [AvaloniaFact]
    public async Task Tick_InsideOneSecondWithNoImage_DoesNotReadTheSenderAgain()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, new FakePreviewImage(), senderName);

        await receiver.Tick();
        using var map = SpoutTestMap.Create(senderName, 10);
        await receiver.Tick();

        Assert.Equal(PreviewProblem.NoSender, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Detach_TheLastPanel_FreesTheImageAndWritesNoLogLine()
    {
        var log = new Log(time);
        var image = new FakePreviewImage();
        using var receiver = new PreviewReceiver(log, time, image, senderName);
        var window = windows.Add(new Window());
        window.Show();
        receiver.Attach(ElementComposition.GetElementVisual(window)!.Compositor);
        await receiver.Tick();

        receiver.Detach();

        Assert.Equal(1, image.FreeCount);
        Assert.Equal(PreviewProblem.None, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_FailsTwice_WritesOneLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, new TimeFailing { Fails = true }, new PreviewImage(), senderName);

        await receiver.Tick();
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Single(log.All);
        Assert.Equal(PreviewProblem.Failed, receiver.Problem);
    }

    [GpuFact]
    public Task Tick_FailsAfterTheLastDetach_WritesNoLogLine() => UiThread.Run(async () =>
    {
        using var sender = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var map = SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);
        var log = new Log(time);
        var image = new FakePreviewImage { DeviceLuid = DefaultAdapterLuid() };
        using var receiver = new PreviewReceiver(log, time, image, senderName);
        image.OnUpdate = () =>
        {
            receiver.Detach();
            throw new InvalidOperationException("test");
        };
        // The window closes on the UI thread: the Dispose of the class runs on another thread for a GpuFact.
        var window = new Window();
        window.Show();
        receiver.Attach(ElementComposition.GetElementVisual(window)!.Compositor);

        await receiver.Tick();
        TestWindows.Close(window);

        Assert.Equal(1, image.UpdateCount);
        Assert.Empty(log.All);
        Assert.Equal(PreviewProblem.None, receiver.Problem);
    });

    [AvaloniaFact]
    public async Task Tick_FailsAgainAfterAGoodTick_WritesASecondLine()
    {
        var log = new Log(time);
        var failingTime = new TimeFailing { Fails = true };
        using var receiver = new PreviewReceiver(log, failingTime, new PreviewImage(), senderName);

        await receiver.Tick();
        failingTime.Fails = false;
        await receiver.Tick();
        failingTime.Fails = true;
        await receiver.Tick();

        Assert.Equal(2, log.All.Count(entry => entry.Text.Contains("the preview fails")));
    }

    private sealed class TimeFailing : TimeProvider
    {
        public bool Fails { get; set; }

        public override long GetTimestamp()
        {
            if (Fails)
                throw new InvalidOperationException("test");
            return 0;
        }
    }
}
