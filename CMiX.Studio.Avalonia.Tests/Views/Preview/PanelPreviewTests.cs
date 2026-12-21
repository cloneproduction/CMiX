// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO.MemoryMappedFiles;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// The panel ticks the receiver on each frame while it is in a window. Headless has no GPU interop.
public class PanelPreviewTests : IDisposable
{
    private const uint FormatUnorm = 28;

    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly string senderName = Guid.NewGuid().ToString();

    public void Dispose() => windows.Dispose();

    private static MemoryMappedFile CreateMap(string name, uint format)
    {
        var map = MemoryMappedFile.CreateNew(name, 280);
        using var view = map.CreateViewAccessor(0, 280);
        view.Write(0, 0x1234u);
        view.Write(4, 1920u);
        view.Write(8, 1080u);
        view.Write(12, format);
        return map;
    }

    private static void RunFrames()
    {
        for (var frame = 0; frame < 5; frame++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void Show_ASenderWithFormat28_ShowsTheMessageOfNoGpuPreview()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, senderName);
        using var map = CreateMap(senderName, FormatUnorm);
        var panel = new PanelPreview { DataContext = receiver };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        RunFrames();

        var message = panel.FindControl<TextBlock>("message")!;
        Assert.Equal(PreviewProblem.NoGpuPreview, receiver.Problem);
        Assert.Equal("No GPU preview in this rendering mode.", message.Text);
        Assert.True(message.IsVisible);
    }

    [AvaloniaFact]
    public void Remove_APanelInAWindow_DetachesItFromTheReceiver()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, senderName);
        var panel = new PanelPreview { DataContext = receiver };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        RunFrames();
        Assert.Equal(1, receiver.AttachedCount);

        window.Content = null;
        RunFrames();

        Assert.Equal(0, receiver.AttachedCount);
    }

    [AvaloniaFact]
    public void DataContext_ANewReceiver_MovesThePanelToIt()
    {
        using var first = new PreviewReceiver(new Log(time), time, senderName);
        using var second = new PreviewReceiver(new Log(time), time, senderName);
        var panel = new PanelPreview { DataContext = first };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        RunFrames();

        panel.DataContext = second;
        RunFrames();

        Assert.Equal(0, first.AttachedCount);
        Assert.Equal(1, second.AttachedCount);
    }
}
