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
using ViewBubbleNoise = CMiX.Studio.Avalonia.Views.BubbleNoise;
using ViewFbm = CMiX.Studio.Avalonia.Views.Fbm;
using ViewLava = CMiX.Studio.Avalonia.Views.Lava;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

// DragValueOctaves: the Octaves row of a source, with the label and the limits of the octaves.
public class DragValueOctavesTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The Octaves row of a real source in the view of that source.
    private DragValueOctaves OctavesOf<TSource>(Control view)
    {
        view.DataContext = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TSource));
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 1200 });
        window.Show();
        window.Settle();
        return view.GetVisualDescendants().OfType<DragValueOctaves>().Single();
    }

    private List<DragValueOctaves> OctavesOfEverySource() =>
    [
        OctavesOf<BubbleNoise>(new ViewBubbleNoise()),
        OctavesOf<Fbm>(new ViewFbm()),
        OctavesOf<Lava>(new ViewLava()),
    ];

    private static DragValue Inner(Control editor) => editor.GetVisualDescendants().OfType<DragValue>().Single();

    [AvaloniaFact]
    public void Show_TheOctavesOfEverySource_HaveTheCaptionOfTheirLabel()
    {
        foreach (var octaves in OctavesOfEverySource())
        {
            Assert.Equal("Octaves", octaves.Caption);
            Assert.Equal("Octaves", Inner(octaves).Caption);
        }
    }

    [AvaloniaFact]
    public void Show_TheOctavesOfEverySource_LimitTheDragValueFromOneToEight()
    {
        foreach (var octaves in OctavesOfEverySource())
        {
            Assert.Equal(1, Inner(octaves).Minimum);
            Assert.Equal(8, Inner(octaves).Maximum);
        }
    }

    [AvaloniaFact]
    public void Show_TheOctavesOfALava_AreTheTopOfTheStitchedGroupWithPhi()
    {
        var octaves = OctavesOf<Lava>(new ViewLava());
        var group = Assert.IsType<StackPanelPositioned>(octaves.GetVisualParent());
        var phi = Assert.IsType<DragValueModulatable>(group.Children[1]);
        var stitched = (double)Application.Current!.FindResource("SpacingStitched")!;

        Assert.Equal(2, group.Children.Count);
        Assert.Equal("Phi", phi.Caption);
        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(Inner(octaves)));
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(Inner(phi)));
        Assert.True(octaves.Bounds.Height > 0);
        Assert.Equal(new Rect(0, octaves.Bounds.Bottom + stitched, octaves.Bounds.Width, octaves.Bounds.Height), phi.Bounds);
    }
}
