// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO.MemoryMappedFiles;
using System.Threading.Tasks;
using Avalonia.Controls;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// Each update of the image is one copy of the GPU. The parent of the panel hides, as the areas do behind the start page.
public class PreviewFrameLoopTests
{
    private const uint Unorm = 28;
    private const uint Red = 0xFF0000FF;
    private const uint Blue = 0xFFFF0000;
    private const int Frames = 5;

    private readonly FakeTimeProvider time = new();
    private readonly string senderName = Guid.NewGuid().ToString();

    private static FakePreviewImage ImageOnTheGpu()
    {
        using var copy = SpoutTextureCopy.Create()!;
        return new FakePreviewImage { DeviceLuid = copy.AdapterLuid };
    }

    private MemoryMappedFile MapOf(SpoutTestSender sender) =>
        SpoutTestMap.Create(senderName, (uint)sender.Handle, 64, 64, Unorm);

    private static void Send(MemoryMappedFile map, SpoutTestSender sender)
    {
        using var view = map.CreateViewAccessor();
        view.Write(0, (uint)sender.Handle);
    }

    private static void RunFrames(Window window)
    {
        var frames = 0;
        window.RequestAnimationFrame(CountFrame);
        AnimationFrames.RunUntil(() => frames >= Frames);
        Assert.InRange(frames, Frames, int.MaxValue);

        void CountFrame(TimeSpan now)
        {
            frames++;
            window.RequestAnimationFrame(CountFrame);
        }
    }

    [GpuFact]
    public Task Parent_HiddenThenShownTwoTimes_CopiesOnlyWhileShownAndGivesTheNewestImage() => UiThread.Run(() =>
    {
        using var red = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var blue = SpoutTestSender.Create(64, 64, Unorm, Blue)!;
        using var map = MapOf(red);
        using var windows = new TestWindows();
        var image = ImageOnTheGpu();
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        var area = new Border { Child = new PanelPreview { DataContext = receiver } };
        var window = windows.Add(new Window { Content = area, Width = 400, Height = 300 });
        window.Show();
        RunFrames(window);
        Assert.Equal(Red, red.ReadPixel(image.Handle));

        foreach (var (next, color) in new[] { (blue, Blue), (red, Red) })
        {
            area.IsVisible = false;
            var copies = image.UpdateCount;
            Send(map, next);
            RunFrames(window);
            Assert.Equal(copies, image.UpdateCount);
            Assert.Equal(1, receiver.AttachedCount);

            area.IsVisible = true;
            RunFrames(window);
            Assert.InRange(image.UpdateCount, copies + 1, int.MaxValue);
            Assert.Equal(color, next.ReadPixel(image.Handle));
        }
    });

    [GpuFact]
    public Task Parent_HiddenForOneOfTwoPanels_KeepsTheImagesOfTheOther() => UiThread.Run(() =>
    {
        using var red = SpoutTestSender.Create(64, 64, Unorm, Red)!;
        using var blue = SpoutTestSender.Create(64, 64, Unorm, Blue)!;
        using var map = MapOf(red);
        using var windows = new TestWindows();
        var image = ImageOnTheGpu();
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        var hidden = new Border { Child = new PanelPreview { DataContext = receiver } };
        var shown = new PanelPreview { DataContext = receiver, Zoom = new PreviewZoom() };
        var window = windows.Add(new Window { Content = new Panel { Children = { hidden, shown } }, Width = 400, Height = 300 });
        window.Show();
        RunFrames(window);

        hidden.IsVisible = false;
        var copies = image.UpdateCount;
        Send(map, blue);
        RunFrames(window);

        Assert.InRange(image.UpdateCount, copies + 1, int.MaxValue);
        Assert.Equal(Blue, blue.ReadPixel(image.Handle));
        Assert.True(shown.Zoom!.Scale > 0);
        Assert.Equal(2, receiver.AttachedCount);
    });
}
