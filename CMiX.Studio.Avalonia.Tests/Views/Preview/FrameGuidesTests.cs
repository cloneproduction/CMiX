// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// An image of 200 x 100 in a panel of 400 x 300, on a gray of 128. In Fit it is at 0, 50 with a size of 400 x 200.
public sealed class FrameGuidesTests : IDisposable
{
    private const int Background = 128;
    // Black with 0.3 on the gray, then white with 0.6 on that.
    private const int Dark = 90;
    private const int Light = 189;
    private const int Tolerance = 2;

    private static readonly Size PanelSize = new(400, 300);
    private static readonly PixelSize ImageSize = new(200, 100);

    private readonly TestWindows windows = new();
    private readonly PreviewViewSettings settings = new();
    private readonly CountedGuides guides;
    private readonly Window window;

    public FrameGuidesTests()
    {
        guides = new CountedGuides { Guides = settings.Guides, Zoom = settings.Zoom };
        window = windows.Add(new Window
        {
            Content = guides,
            Width = PanelSize.Width,
            Height = PanelSize.Height,
            Background = new SolidColorBrush(Color.FromRgb(Background, Background, Background)),
        });
    }

    private sealed class CountedGuides : FrameGuides
    {
        public int Draws { get; private set; }

        public override void Render(DrawingContext context)
        {
            Draws++;
            base.Render(context);
        }
    }

    public void Dispose() => windows.Dispose();

    private void Show()
    {
        settings.Zoom.Update(PanelSize, ImageSize, 1);
        window.Show();
        InkFrame.Capture(window);
    }

    private int DrawsAfter(Action change)
    {
        InkFrame.Capture(window);
        var before = guides.Draws;
        change();
        InkFrame.Capture(window);
        return guides.Draws - before;
    }

    private static void AssertPixel(int expected, InkFrame frame, int x, int y) =>
        Assert.InRange(frame.Channel(x, y, 1), expected - Tolerance, expected + Tolerance);

    private void AssertNothingIsDrawn()
    {
        var frame = InkFrame.Capture(window);
        for (var x = 0; x < PanelSize.Width; x++)
            AssertPixel(Background, frame, x, 100);
    }

    [AvaloniaFact]
    public void Draw_Center_IsASharpLightLineOnADarkLine()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        var frame = InkFrame.Capture(window);

        AssertPixel(Background, frame, 198, 100);
        AssertPixel(Dark, frame, 199, 100);
        AssertPixel(Light, frame, 200, 100);
        AssertPixel(Dark, frame, 201, 100);
        AssertPixel(Background, frame, 202, 100);
        AssertPixel(Light, frame, 100, 150);
        AssertPixel(Background, frame, 100, 152);
    }

    [AvaloniaFact]
    public void Draw_TwoLinesThatCross_AreNotDarkerThere()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        var frame = InkFrame.Capture(window);

        AssertPixel(Dark, frame, 199, 149);
        AssertPixel(Light, frame, 200, 150);
    }

    [AvaloniaFact]
    public void Draw_ALineToTheEdge_StopsAtTheImage()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        settings.Guides.Shown.Add(PreviewGuide.Radial);
        Show();

        var frame = InkFrame.Capture(window);

        for (var x = 0; x < PanelSize.Width; x++)
        {
            AssertPixel(Background, frame, x, 49);
            AssertPixel(Background, frame, x, 250);
        }
        Assert.NotEqual(Background, frame.Channel(200, 50, 1));
    }

    [AvaloniaFact]
    public void Draw_Diagonals_AreOnTheDiagonalOnly()
    {
        settings.Guides.Shown.Add(PreviewGuide.Diagonals);
        Show();

        var frame = InkFrame.Capture(window);

        Assert.True(frame.Channel(100, 100, 1) > Background + 20);
        AssertPixel(Background, frame, 100, 106);
        AssertPixel(Background, frame, 100, 94);
    }

    // The first circle has a radius of 12.5 pixels of the image, which is 25 here.
    [AvaloniaFact]
    public void Draw_Radial_HasACircle()
    {
        settings.Guides.Shown.Add(PreviewGuide.Radial);
        Show();

        var frame = InkFrame.Capture(window);

        Assert.NotEqual(Background, frame.Channel(224, 150, 1));
        Assert.NotEqual(Background, frame.Channel(175, 150, 1));
        AssertPixel(Background, frame, 235, 150);
    }

    [AvaloniaFact]
    public void Draw_EachGuide_LeavesInkOnTheImage()
    {
        Show();
        var empty = InkFrame.Capture(window);

        foreach (var guide in Enum.GetValues<PreviewGuide>())
        {
            settings.Guides.Shown.Add(guide);
            Assert.NotNull(InkFrame.Capture(window).InkIn(empty, new PixelRect(0, 50, 400, 200)));
            settings.Guides.Shown.Clear();
        }
    }

    [AvaloniaFact]
    public void Draw_AGuideTwoTimesInTheList_IsDrawnOneTime()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        AssertPixel(Dark, InkFrame.Capture(window), 199, 100);
    }

    [AvaloniaFact]
    public void Draw_AGridWithAGap_LeavesTheMiddleOfTheGapFree()
    {
        settings.Guides.Shown.Add(PreviewGuide.Grid);
        settings.Guides.GridCells = 4;
        Show();
        AssertPixel(Light, InkFrame.Capture(window), 200, 100);

        // A cell is 100 wide here and the gap is 20.
        settings.Guides.GridGap = PreviewGridGap.Large;
        var frame = InkFrame.Capture(window);

        AssertPixel(Background, frame, 200, 100);
        AssertPixel(Light, frame, 190, 100);
        AssertPixel(Light, frame, 210, 100);
    }

    [AvaloniaFact]
    public void Zoom_InAndOut_KeepsTheWidthOfTheLine()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        foreach (var scale in new[] { 16, 0.5 })
        {
            settings.Zoom.SetScale(scale);
            var frame = InkFrame.Capture(window);

            AssertPixel(Background, frame, 198, 140);
            AssertPixel(Dark, frame, 199, 140);
            AssertPixel(Light, frame, 200, 140);
            AssertPixel(Dark, frame, 201, 140);
            AssertPixel(Background, frame, 202, 140);
        }
    }

    [AvaloniaFact]
    public void Update_WithTheSameValues_DrawsNothingAgain()
    {
        settings.Guides.Shown.Add(PreviewGuide.Radial);
        settings.Guides.Shown.Add(PreviewGuide.Grid);
        settings.Guides.GridCells = 32;
        Show();
        settings.Zoom.SetScale(16);

        for (var frame = 0; frame < 5; frame++)
            Assert.Equal(0, DrawsAfter(() => settings.Zoom.Update(PanelSize, ImageSize, 1)));
    }

    [AvaloniaFact]
    public void Channel_Changed_DrawsNothingAgain()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        Assert.Equal(0, DrawsAfter(() => settings.Channel = PreviewChannel.Red));
    }

    [AvaloniaFact]
    public void Change_OfAnyValueThatShows_DrawsOneTime()
    {
        settings.Guides.Shown.Add(PreviewGuide.Grid);
        Show();

        Assert.Equal(1, DrawsAfter(() => settings.Zoom.SetScale(3)));
        Assert.Equal(1, DrawsAfter(() => settings.Zoom.Fit()));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.Shown.Add(PreviewGuide.Radial)));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.Shown.Remove(PreviewGuide.Radial)));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.GridCells = 8));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.GridGap = PreviewGridGap.Small));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.RadialParts = 12));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.IsHidden = true));
    }

    // Twice the pixels in the same place: only the size of the image changes.
    [AvaloniaFact]
    public void Image_ANewSizeAtTheSamePlace_DrawsAgain()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();
        var place = settings.Zoom.ImageRect;

        Assert.Equal(1, DrawsAfter(() => settings.Zoom.Update(PanelSize, new PixelSize(400, 200), 1)));
        Assert.Equal(place, settings.Zoom.ImageRect);
    }

    [AvaloniaFact]
    public void Scaling_Changed_DrawsAgain()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        Assert.NotEqual(0, DrawsAfter(() => TestWindows.SetScale(window, 2)));
    }

    [AvaloniaFact]
    public void IsHidden_On_DrawsNothingUntilAPick()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();
        settings.Guides.IsHidden = true;
        AssertNothingIsDrawn();

        settings.Guides.Shown.Add(PreviewGuide.Thirds);

        AssertPixel(Light, InkFrame.Capture(window), 200, 100);
    }

    [AvaloniaFact]
    public void Image_Gone_DrawsNothing()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();
        AssertPixel(Light, InkFrame.Capture(window), 200, 100);

        settings.Zoom.Update(PanelSize, default, 1);

        AssertNothingIsDrawn();
    }

    [AvaloniaFact]
    public void Attach_TwoTimes_DrawsOneTimePerChange()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        for (var round = 0; round < 2; round++)
        {
            window.Content = null;
            Assert.Equal(0, DrawsAfter(() => settings.Guides.GridCells++));
            window.Content = guides;
            Assert.Equal(1, DrawsAfter(() => settings.Guides.GridCells++));
        }

        // A handler that stayed from an earlier attach still draws here.
        guides.Guides = new PreviewGuides();
        guides.Zoom = new PreviewZoom();
        Assert.Equal(0, DrawsAfter(() => settings.Guides.GridCells++));
        Assert.Equal(0, DrawsAfter(() => settings.Zoom.Fill()));
    }

    [AvaloniaFact]
    public void Guides_Replaced_FollowsTheNewOnesAndTheSameZoom()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();
        var next = new PreviewGuides();

        guides.Guides = next;

        Assert.Equal(0, DrawsAfter(() => settings.Guides.GridCells++));
        Assert.Equal(1, DrawsAfter(() => next.GridCells++));
        Assert.Equal(1, DrawsAfter(() => settings.Zoom.SetScale(3)));
    }

    [AvaloniaFact]
    public void Zoom_Replaced_FollowsTheNewOneAndTheSameGuides()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();
        var next = new PreviewZoom();
        next.Update(PanelSize, ImageSize, 1);

        guides.Zoom = next;

        Assert.Equal(0, DrawsAfter(() => settings.Zoom.SetScale(3)));
        Assert.Equal(1, DrawsAfter(() => next.SetScale(3)));
        Assert.Equal(1, DrawsAfter(() => settings.Guides.GridCells++));
    }

    [AvaloniaFact]
    public void Draw_WithOnlyTheGuidesOrOnlyTheZoom_DrawsNothing()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();

        guides.Zoom = null;
        AssertNothingIsDrawn();

        guides.Guides = null;
        guides.Zoom = settings.Zoom;
        AssertNothingIsDrawn();

        guides.Guides = settings.Guides;
        AssertPixel(Light, InkFrame.Capture(window), 200, 100);
    }

    [AvaloniaFact]
    public void GuidesAndZoom_Replaced_ShowsTheGuidesOfTheNewOnes()
    {
        settings.Guides.Shown.Add(PreviewGuide.Center);
        Show();
        var next = new PreviewViewSettings();
        next.Zoom.Update(PanelSize, ImageSize, 1);

        guides.Guides = next.Guides;
        guides.Zoom = next.Zoom;
        AssertNothingIsDrawn();

        next.Guides.Shown.Add(PreviewGuide.Center);
        AssertPixel(Light, InkFrame.Capture(window), 200, 100);
    }
}
