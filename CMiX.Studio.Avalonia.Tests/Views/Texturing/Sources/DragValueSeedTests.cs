// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Texturing.Sources;
using CMiX.UI.Controls.Number;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Noise = CMiX.Core.Texturing.Sources.Noise;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

// DragValueSeed: the Seed row of a source, with the label and the range of the seed.
public class DragValueSeedTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (DragValueModulatable Time, DragValueSeed Seed) Show()
    {
        var noise = (Noise)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Noise));
        var time = new DragValueModulatable { DataContext = noise.Time };
        var seed = new DragValueSeed { DataContext = noise.Seed };
        var stack = new StackPanelPositioned { Children = { time, seed } };
        var window = windows.Add(new Window { Content = stack, Width = 400, Height = 200 });
        window.Show();
        window.Settle();
        return (time, seed);
    }

    private static DragValue Inner(Control editor) => editor.GetVisualDescendants().OfType<DragValue>().Single();

    [AvaloniaFact]
    public void Show_TheSeedOfANoise_HasTheCaptionOfItsLabel()
    {
        var (_, seed) = Show();

        Assert.Equal("Seed", seed.Caption);
        Assert.Equal("Seed", Inner(seed).Caption);
    }

    [AvaloniaFact]
    public void Show_TheSeedOfANoise_LimitsTheDragValueToTheRangeOfTheSeed()
    {
        var (_, seed) = Show();

        Assert.Equal(0, Inner(seed).Minimum);
        Assert.Equal(65535, Inner(seed).Maximum);
    }

    [AvaloniaFact]
    public void Show_TheSeedUnderTheTime_IsTheBottomOfTheStitchedGroup()
    {
        var (time, seed) = Show();
        var stitched = (double)Application.Current!.FindResource("SpacingStitched")!;

        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(Inner(time)));
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(Inner(seed)));
        Assert.True(time.Bounds.Height > 0);
        Assert.Equal(new Rect(0, time.Bounds.Bottom + stitched, time.Bounds.Width, time.Bounds.Height), seed.Bounds);
    }
}
