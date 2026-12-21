// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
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
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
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
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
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
        using var first = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        using var second = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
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
