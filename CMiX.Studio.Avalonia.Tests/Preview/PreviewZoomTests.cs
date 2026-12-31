// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using CMiX.Studio.Avalonia.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewZoomTests
{
    private const double OnePixel = 1;

    private static readonly Size Panel = new(400, 300);
    private static readonly PixelSize Image = new(1000, 500);

    private static PreviewZoom CreateZoom()
    {
        var zoom = new PreviewZoom();
        zoom.Update(Panel, Image, 1);
        return zoom;
    }

    // The part of the image, from 0 to 1, that is at a point of the panel.
    private static Point PartAt(PreviewZoom zoom, Point point)
    {
        var rect = zoom.ImageRect;
        return new Point((point.X - rect.X) / rect.Width, (point.Y - rect.Y) / rect.Height);
    }

    private static void AssertSamePart(Point expected, Point actual, PreviewZoom zoom)
    {
        Assert.Equal(expected.X, actual.X, OnePixel / zoom.ImageRect.Width);
        Assert.Equal(expected.Y, actual.Y, OnePixel / zoom.ImageRect.Height);
    }

    private static void AssertWhole(double value) => Assert.Equal(Math.Round(value), value, 1e-6);

    private static void AssertOnWholePixels(Rect rect, double renderScaling)
    {
        AssertWhole(rect.Left * renderScaling);
        AssertWhole(rect.Top * renderScaling);
        AssertWhole(rect.Right * renderScaling);
        AssertWhole(rect.Bottom * renderScaling);
    }

    [Fact]
    public void Update_InFit_ShowsTheWholeImageCentered()
    {
        var zoom = CreateZoom();
        Assert.Equal(new Rect(0, 50, 400, 200), zoom.ImageRect);

        zoom.Update(new Size(800, 300), Image, 1);
        Assert.Equal(new Rect(100, 0, 600, 300), zoom.ImageRect);

        zoom.Update(new Size(800, 300), new PixelSize(300, 300), 1);
        Assert.Equal(new Rect(250, 0, 300, 300), zoom.ImageRect);
        Assert.Equal(PreviewZoomMode.Fit, zoom.Mode);
    }

    [Fact]
    public void Update_InFill_FillsThePanelWithTheImageCentered()
    {
        var zoom = CreateZoom();
        zoom.Fill();
        Assert.Equal(new Rect(-100, 0, 600, 300), zoom.ImageRect);

        zoom.Update(new Size(800, 300), Image, 1);
        Assert.Equal(new Rect(0, -50, 800, 400), zoom.ImageRect);
        Assert.Equal(PreviewZoomMode.Fill, zoom.Mode);
    }

    [Fact]
    public void ZoomAt_APoint_KeepsThePartOfTheImageUnderIt()
    {
        var zoom = CreateZoom();
        var pointer = new Point(90, 120);
        var part = PartAt(zoom, pointer);

        for (var step = 0; step < 20; step++)
        {
            zoom.ZoomAt(pointer, 1.15);
            AssertSamePart(part, PartAt(zoom, pointer), zoom);
        }

        Assert.Equal(0.4 * Math.Pow(1.15, 20), zoom.Scale, 1e-9);
        Assert.Equal(PreviewZoomMode.Free, zoom.Mode);
    }

    [Fact]
    public void ZoomAtAndPanBy_ManySmallSteps_DoNotDrift()
    {
        var zoom = CreateZoom();
        zoom.SetScale(2);
        var before = zoom.ImageRect;

        for (var step = 0; step < 100; step++)
            zoom.PanBy(new Vector(0.3, -0.3));
        Assert.Equal(before.Translate(new Vector(30, -30)), zoom.ImageRect);

        for (var step = 0; step < 100; step++)
            zoom.ZoomAt(new Point(200, 150), 1.01);
        for (var step = 0; step < 100; step++)
            zoom.ZoomAt(new Point(200, 150), 1 / 1.01);
        Assert.Equal(before.Translate(new Vector(30, -30)), zoom.ImageRect);
    }

    [Fact]
    public void Update_InFreeWithANewPanelSize_KeepsTheScaleAndTheCenter()
    {
        var zoom = CreateZoom();
        zoom.SetScale(2);
        zoom.PanBy(new Vector(100, 60));
        var part = PartAt(zoom, new Point(200, 150));

        zoom.Update(new Size(700, 500), Image, 1);

        Assert.Equal(2, zoom.Scale);
        AssertSamePart(part, PartAt(zoom, new Point(350, 250)), zoom);
        Assert.Equal(PreviewZoomMode.Free, zoom.Mode);
    }

    [Fact]
    public void Update_InFreeWithANewImageSize_KeepsTheScaleAndThePartInTheCenter()
    {
        var zoom = CreateZoom();
        zoom.SetScale(2);
        zoom.PanBy(new Vector(100, 60));
        var middle = new Point(200, 150);
        var part = PartAt(zoom, middle);

        zoom.Update(Panel, new PixelSize(1920, 1080), 1);

        Assert.Equal(2, zoom.Scale);
        Assert.Equal(new Size(3840, 2160), zoom.ImageRect.Size);
        AssertSamePart(part, PartAt(zoom, middle), zoom);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, -1)]
    public void PanBy_FarAway_StopsAtTheEdgeOfTheImage(int directionX, int directionY)
    {
        var zoom = CreateZoom();
        zoom.PanBy(new Vector(directionX * 100000, directionY * 100000));

        var expected = new Point(directionX > 0 ? 0 : 1, directionY > 0 ? 0 : 1);
        AssertSamePart(expected, PartAt(zoom, new Point(200, 150)), zoom);
        Assert.Equal(PreviewZoomMode.Free, zoom.Mode);
    }

    [Fact]
    public void ZoomAt_FarInOrOut_StopsAtTheLimits()
    {
        var zoom = CreateZoom();
        zoom.ZoomAt(new Point(200, 150), 100000);
        Assert.Equal(16, zoom.Scale);

        zoom.ZoomAt(new Point(200, 150), 0.000001);
        Assert.Equal(0.05, zoom.Scale);

        zoom.Update(Panel, new PixelSize(20000, 10000), 1);
        zoom.SetScale(0.000001);
        Assert.Equal(0.02, zoom.Scale);
    }

    [Fact]
    public void ZoomAt_InWithAFitPastTheLimit_DoesNotMakeTheImageSmaller()
    {
        var zoom = new PreviewZoom();
        zoom.Update(Panel, new PixelSize(10, 10), 1);
        Assert.Equal(30, zoom.Scale);

        zoom.ZoomAt(new Point(200, 150), 1.15);
        Assert.Equal(30, zoom.Scale);

        zoom.ZoomAt(new Point(200, 150), 0.5);
        Assert.Equal(15, zoom.Scale);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    public void ImageRect_AtEachScreenScaling_IsOnWholePixelsOfTheScreen(double renderScaling)
    {
        var image = new PixelSize(1921, 1081);
        var zoom = new PreviewZoom();
        zoom.Update(Panel, image, renderScaling);
        AssertOnWholePixels(zoom.ImageRect, renderScaling);

        zoom.SetScale(1);
        for (var step = 0; step < 20; step++)
        {
            zoom.PanBy(new Vector(0.3, 0.7));
            AssertOnWholePixels(zoom.ImageRect, renderScaling);
            Assert.Equal(image.Width, zoom.ImageRect.Width * renderScaling, 1e-6);
            Assert.Equal(image.Height, zoom.ImageRect.Height * renderScaling, 1e-6);
        }

        for (var step = 0; step < 20; step++)
        {
            zoom.ZoomAt(new Point(33, 71), 1.15);
            AssertOnWholePixels(zoom.ImageRect, renderScaling);
        }
    }

    [Fact]
    public void Update_WithNoImageOrNoPanelTwice_ChangesNothingUntilTheImageComes()
    {
        var zoom = CreateZoom();
        zoom.Fill();
        var before = zoom.ImageRect;

        foreach (var (panel, image) in new[] { (Panel, default(PixelSize)), (default(Size), Image) })
        {
            zoom.Update(panel, image, 1);
            Assert.Equal(default, zoom.ImageRect);
            Assert.Equal(0, zoom.Scale);

            zoom.SetScale(2);
            zoom.ZoomIn();
            zoom.ZoomOut();
            zoom.ZoomAt(new Point(10, 10), 1.15);
            zoom.PanBy(new Vector(10, 10));
            Assert.Equal(PreviewZoomMode.Fill, zoom.Mode);
            Assert.Equal(default, zoom.ImageRect);

            zoom.Update(Panel, Image, 1);
            Assert.Equal(before, zoom.ImageRect);
        }
    }

    [Fact]
    public void FitAndFill_WithNoImageOrNoPanel_GiveTheirModeToTheNextImage()
    {
        var zoom = CreateZoom();

        foreach (var (panel, image) in new[] { (Panel, default(PixelSize)), (default(Size), Image) })
        {
            zoom.SetScale(2);
            zoom.PanBy(new Vector(100, 60));
            zoom.Update(panel, image, 1);
            zoom.Fill();
            Assert.Equal(PreviewZoomMode.Fill, zoom.Mode);
            Assert.Equal(default, zoom.ImageRect);
            zoom.Update(Panel, Image, 1);
            Assert.Equal(new Rect(-100, 0, 600, 300), zoom.ImageRect);

            zoom.Update(panel, image, 1);
            zoom.Fit();
            Assert.Equal(PreviewZoomMode.Fit, zoom.Mode);
            Assert.Equal(0, zoom.Scale);
            zoom.Update(Panel, Image, 1);
            Assert.Equal(new Rect(0, 50, 400, 200), zoom.ImageRect);
        }
    }

    [Fact]
    public void ZoomInAndZoomOut_FromAScale_ChangeItByOneStep()
    {
        var zoom = CreateZoom();
        zoom.SetScale(2);

        zoom.ZoomIn();
        Assert.Equal(2 * 1.15, zoom.Scale, 1e-9);
        zoom.ZoomOut();
        zoom.ZoomOut();
        Assert.Equal(2 / 1.15, zoom.Scale, 1e-9);
        Assert.Equal(PreviewZoomMode.Free, zoom.Mode);
    }

    [Fact]
    public void Update_WhenTheImageComesBack_ShowsTheSameView()
    {
        var zoom = CreateZoom();
        zoom.ZoomAt(new Point(90, 120), 3);
        zoom.PanBy(new Vector(12, 7));
        var before = zoom.ImageRect;
        var scale = zoom.Scale;

        zoom.Update(Panel, default, 1);
        zoom.Update(Panel, Image, 1);

        Assert.Equal(before, zoom.ImageRect);
        Assert.Equal(scale, zoom.Scale);
        Assert.Equal(PreviewZoomMode.Free, zoom.Mode);
    }

    [Theory]
    [InlineData(PreviewZoomMode.Fit)]
    [InlineData(PreviewZoomMode.Fill)]
    [InlineData(PreviewZoomMode.Free)]
    public void KeepView_ThenAnotherView_PutsTheExactViewBack(PreviewZoomMode mode)
    {
        var zoom = CreateZoom();
        if (mode == PreviewZoomMode.Fill)
            zoom.Fill();
        if (mode == PreviewZoomMode.Free)
            zoom.ZoomAt(new Point(90, 120), 1.234567);
        var before = zoom.ImageRect;
        var scale = zoom.Scale;
        var restoreView = zoom.KeepView();

        for (var time = 0; time < 2; time++)
        {
            zoom.ZoomAt(new Point(33, 71), 3);
            zoom.PanBy(new Vector(12, 7));
            restoreView();

            Assert.Equal(before, zoom.ImageRect);
            Assert.Equal(scale, zoom.Scale);
            Assert.Equal(mode, zoom.Mode);
        }
    }

    [Fact]
    public void Update_WithTheSameNumbers_RaisesNothing()
    {
        var zoom = CreateZoom();
        zoom.ZoomAt(new Point(90, 120), 3);
        var changes = new List<string?>();
        zoom.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        zoom.Update(Panel, Image, 1);
        Assert.Empty(changes);

        zoom.PanBy(new Vector(10, 0));
        Assert.Equal([nameof(PreviewZoom.ImageRect)], changes);
    }
}
