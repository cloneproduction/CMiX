// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// A window stays inside the working area of its screen.
public class WindowFitTests
{
    private static readonly PixelRect Area = new(1920, 40, 1920, 1040);

    [Fact]
    public void Compute_AWindowLargerThanTheScreen_GivesTheWorkingArea()
    {
        var size = WindowFit.Compute(Area, 1.5, new Size(1400, 800));

        Assert.Equal(1920 / 1.5, size.Width);
        Assert.Equal(1040 / 1.5, size.Height);
    }

    [Fact]
    public void Compute_AWindowSmallerThanTheScreen_KeepsItsSize()
    {
        var size = new Size(1168, 672);

        Assert.Equal(size, WindowFit.Compute(Area, 1.5, size));
    }

    [Fact]
    public void Compute_AWindowThatIsOnlyTooHigh_KeepsItsWidth()
    {
        Assert.Equal(new Size(1168, 1040), WindowFit.Compute(Area, 1, new Size(1168, 1200)));
    }

    [Theory]
    [InlineData(2000, 100, 2000, 100)]
    [InlineData(1800, 0, 1920, 40)]
    [InlineData(3700, 900, 2840, 480)]
    public void ComputePosition_AWindow_KeepsItInTheWorkingArea(int x, int y, int expectedX, int expectedY)
    {
        var position = WindowFit.ComputePosition(Area, new PixelSize(1000, 600), new PixelPoint(x, y));

        Assert.Equal(new PixelPoint(expectedX, expectedY), position);
    }

    [Fact]
    public void ComputePosition_AWindowLargerThanTheScreen_StartsAtTheWorkingArea()
    {
        var position = WindowFit.ComputePosition(Area, new PixelSize(3000, 2000), new PixelPoint(1500, -300));

        Assert.Equal(Area.Position, position);
    }

    [AvaloniaFact]
    public void FitToScreen_AWindowLargerThanTheScreen_TakesTheWorkingArea()
    {
        using var windows = new TestWindows();
        var window = windows.Add(new Window { Width = 3000, Height = 2000 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var area = window.Screens.Primary!.WorkingArea;
        Assert.True(window.ClientSize.Width > area.Width);

        WindowFit.FitToScreen(window);
        TestServiceProviderFactory.Pump();

        Assert.Equal(area.Size.ToSize(1), window.ClientSize);
        Assert.Equal(area.Position, window.Position);
    }
}
