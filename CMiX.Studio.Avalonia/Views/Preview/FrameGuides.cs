// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Views.Preview;

// Draws the guides of a Preview panel over its image. Each guide is a light line on a wider dark line, so it shows on every image.
public class FrameGuides : Control
{
    private const double DarkWidth = 3;
    private const double LightWidth = 1;

    // In pixels of the image. The sine and the cosine of the Radial are not exact.
    private const double StraightTolerance = 1e-6;
    private const int PixelDecimals = 6;

    private static readonly IImmutableBrush DarkBrush = new ImmutableSolidColorBrush(Color.FromRgb(0, 0, 0), 0.3);
    private static readonly IImmutableBrush LightBrush = new ImmutableSolidColorBrush(Color.FromRgb(255, 255, 255), 0.6);

    public static readonly StyledProperty<PreviewGuides?> GuidesProperty =
        AvaloniaProperty.Register<FrameGuides, PreviewGuides?>(nameof(Guides));

    public static readonly StyledProperty<PreviewZoom?> ZoomProperty =
        AvaloniaProperty.Register<FrameGuides, PreviewZoom?>(nameof(Zoom));

    private PreviewGuides? listenedGuides;
    private PreviewZoom? listenedZoom;
    private TopLevel? top;

    static FrameGuides()
    {
        AffectsRender<FrameGuides>(GuidesProperty, ZoomProperty);
    }

    // Null draws nothing.
    public PreviewGuides? Guides
    {
        get => GetValue(GuidesProperty);
        set => SetValue(GuidesProperty, value);
    }

    // Null draws nothing.
    public PreviewZoom? Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Guides is not { IsHidden: false } guides || Zoom is not { } zoom || zoom.ImageRect == default)
            return;

        var scaling = top?.RenderScaling ?? 1;
        var lightPixels = LightPixels(scaling);
        var dark = new ImmutablePen(DarkBrush, DarkWidth);
        var light = new ImmutablePen(LightBrush, lightPixels / scaling);

        using var clip = context.PushClip(zoom.ImageRect);
        foreach (var guide in Enum.GetValues<PreviewGuide>().Where(guides.Shown.Contains))
        {
            var geometry = CreateGeometry(LinesOf(guide, guides, zoom.Image), zoom, scaling);
            context.DrawGeometry(null, dark, geometry);
            // Skia draws a line of one pixel piece by piece, and then two lines that cross are lighter there. A fill is not.
            context.DrawGeometry(LightBrush, null, geometry.GetWidenedGeometry(light));
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        top = TopLevel.GetTopLevel(this);
        if (top != null)
            top.ScalingChanged += OnScalingChanged;

        ListenToGuides();
        ListenToZoom();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopListeningToGuides();
        StopListeningToZoom();
        if (top != null)
            top.ScalingChanged -= OnScalingChanged;

        top = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (!this.IsAttachedToVisualTree())
            return;

        if (change.Property == GuidesProperty)
            ListenToGuides();
        else if (change.Property == ZoomProperty)
            ListenToZoom();
    }

    private void ListenToGuides()
    {
        StopListeningToGuides();
        listenedGuides = Guides;
        if (listenedGuides != null)
            listenedGuides.PropertyChanged += OnGuidesChanged;
    }

    private void StopListeningToGuides()
    {
        if (listenedGuides != null)
            listenedGuides.PropertyChanged -= OnGuidesChanged;

        listenedGuides = null;
    }

    private void ListenToZoom()
    {
        StopListeningToZoom();
        listenedZoom = Zoom;
        if (listenedZoom != null)
            listenedZoom.PropertyChanged += OnZoomChanged;
    }

    private void StopListeningToZoom()
    {
        if (listenedZoom != null)
            listenedZoom.PropertyChanged -= OnZoomChanged;

        listenedZoom = null;
    }

    private void OnGuidesChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    private void OnZoomChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PreviewZoom.ImageRect) or nameof(PreviewZoom.Image))
            InvalidateVisual();
    }

    private void OnScalingChanged(object? sender, EventArgs e) => InvalidateVisual();

    private static PreviewGuideLines LinesOf(PreviewGuide guide, PreviewGuides guides, PixelSize image)
    {
        return guide switch
        {
            PreviewGuide.Center => PreviewGuideLines.CreateCenter(image),
            PreviewGuide.Thirds => PreviewGuideLines.CreateThirds(image),
            PreviewGuide.GoldenRatio => PreviewGuideLines.CreateGoldenRatio(image),
            PreviewGuide.InnerSquares => PreviewGuideLines.CreateInnerSquares(image),
            PreviewGuide.Diagonals => PreviewGuideLines.CreateDiagonals(image),
            PreviewGuide.DynamicSymmetry => PreviewGuideLines.CreateDynamicSymmetry(image),
            PreviewGuide.Grid => PreviewGuideLines.CreateGrid(image, guides.GridCells, guides.GridGap),
            PreviewGuide.Radial => PreviewGuideLines.CreateRadial(image, guides.RadialParts),
            _ => throw new ArgumentOutOfRangeException(nameof(guide), guide, null)
        };
    }

    // One geometry for the whole guide, so the lines are not darker where they cross.
    private static StreamGeometry CreateGeometry(PreviewGuideLines lines, PreviewZoom zoom, double scaling)
    {
        var geometry = new StreamGeometry();
        using var figures = geometry.Open();

        foreach (var line in lines.Lines)
            AddLine(figures, line, zoom, scaling);

        foreach (var cell in lines.Cells)
            AddCell(figures, cell, zoom, scaling);

        foreach (var radius in lines.Radii)
            AddCircle(figures, radius, zoom);

        return geometry;
    }

    private static void AddLine(StreamGeometryContext figures, PreviewGuideLine line, PreviewZoom zoom, double scaling)
    {
        var start = PlaceOf(line.Start, zoom);
        var end = PlaceOf(line.End, zoom);

        if (Math.Abs(line.Start.X - line.End.X) < StraightTolerance)
        {
            var x = Sharpen(start.X, scaling);
            start = start.WithX(x);
            end = end.WithX(x);
        }
        else if (Math.Abs(line.Start.Y - line.End.Y) < StraightTolerance)
        {
            var y = Sharpen(start.Y, scaling);
            start = start.WithY(y);
            end = end.WithY(y);
        }

        figures.BeginFigure(start, isFilled: false);
        figures.LineTo(end);
        figures.EndFigure(isClosed: false);
    }

    private static void AddCell(StreamGeometryContext figures, Rect cell, PreviewZoom zoom, double scaling)
    {
        var topLeft = SharpenBoth(PlaceOf(cell.TopLeft, zoom), scaling);
        var bottomRight = SharpenBoth(PlaceOf(cell.BottomRight, zoom), scaling);

        figures.BeginFigure(topLeft, isFilled: false);
        figures.LineTo(new Point(bottomRight.X, topLeft.Y));
        figures.LineTo(bottomRight);
        figures.LineTo(new Point(topLeft.X, bottomRight.Y));
        figures.EndFigure(isClosed: true);
    }

    private static void AddCircle(StreamGeometryContext figures, double radius, PreviewZoom zoom)
    {
        var middle = zoom.ImageRect.Center;
        var size = new Size(radius * ScaleX(zoom), radius * ScaleY(zoom));
        var left = middle - new Point(size.Width, 0);
        var right = middle + new Point(size.Width, 0);

        figures.BeginFigure(left, isFilled: false);
        figures.ArcTo(right, size, 0, isLargeArc: false, SweepDirection.Clockwise);
        figures.ArcTo(left, size, 0, isLargeArc: false, SweepDirection.Clockwise);
        figures.EndFigure(isClosed: true);
    }

    private static Point PlaceOf(Point imagePoint, PreviewZoom zoom) => new(
        zoom.ImageRect.X + imagePoint.X * ScaleX(zoom),
        zoom.ImageRect.Y + imagePoint.Y * ScaleY(zoom));

    // Each side of the image is rounded to whole pixels alone, so the two scales can differ a little.
    private static double ScaleX(PreviewZoom zoom) => zoom.ImageRect.Width / zoom.Image.Width;

    private static double ScaleY(PreviewZoom zoom) => zoom.ImageRect.Height / zoom.Image.Height;

    // The width of the light line in whole pixels of the screen. With a part of a pixel it is never sharp.
    private static double LightPixels(double scaling) => Math.Max(1, Math.Round(LightWidth * scaling));

    private static Point SharpenBoth(Point place, double scaling) => new(Sharpen(place.X, scaling), Sharpen(place.Y, scaling));

    // Moves the middle of a light line so that its two sides are between pixels of the screen.
    private static double Sharpen(double place, double scaling)
    {
        var pixels = Math.Round(place * scaling, PixelDecimals);
        if (LightPixels(scaling) % 2 == 0)
            return Math.Floor(pixels + 0.5) / scaling;

        return (Math.Floor(pixels) + 0.5) / scaling;
    }
}
