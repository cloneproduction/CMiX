// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The geometry of one guide on the screen, from its lines on the image.
public static class PreviewGuideGeometry
{
    private const double LightWidth = 1;

    // In pixels of the image. The sine and the cosine of the Radial are not exact.
    private const double StraightTolerance = 1e-6;
    private const int PixelDecimals = 6;

    // One geometry for the whole guide, so the lines are not darker where they cross.
    public static StreamGeometry Create(PreviewGuideLines lines, PreviewZoom zoom, double scaling)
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

    // The width of the light line in whole pixels of the screen. With a part of a pixel it is never sharp.
    public static double LightPixels(double scaling) => Math.Max(1, Math.Round(LightWidth * scaling));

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
