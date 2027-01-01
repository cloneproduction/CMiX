// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;

namespace CMiX.Studio.Avalonia.Preview.Guides;

// What one guide draws over an image, in pixels of the image.
public sealed class PreviewGuideLines
{
    private const double SmallGoldenPart = 0.381966;
    private const double LargeGoldenPart = 0.618034;
    private const double CirclesInShortSide = 8;
    private const double LargestRadiusInLongSide = 0.6;

    private PreviewGuideLines()
    {
    }

    public IReadOnlyList<PreviewGuideLine> Lines { get; private init; } = [];

    // Only the Grid with a gap has cells.
    public IReadOnlyList<Rect> Cells { get; private init; } = [];

    // The circles of the Radial, around the middle of the image. They can go outside the image.
    public IReadOnlyList<double> Radii { get; private init; } = [];

    public static PreviewGuideLines CreateCenter(PixelSize image) => CreateCross(image, [1.0 / 2]);

    public static PreviewGuideLines CreateThirds(PixelSize image) => CreateCross(image, [1.0 / 3, 2.0 / 3]);

    public static PreviewGuideLines CreateGoldenRatio(PixelSize image) =>
        CreateCross(image, [SmallGoldenPart, LargeGoldenPart]);

    // The square of the short side, at both ends of the long side.
    public static PreviewGuideLines CreateInnerSquares(PixelSize image)
    {
        if (!HasArea(image) || image.Width == image.Height)
            return new PreviewGuideLines();

        var shortSide = Math.Min(image.Width, image.Height);
        var longSide = Math.Max(image.Width, image.Height);
        // The two squares share one line when the long side is twice the short side.
        var places = new[] { shortSide, longSide - shortSide }.Distinct();

        if (image.Width > image.Height)
            return new PreviewGuideLines { Lines = [.. places.Select(x => VerticalLine(image, x))] };

        return new PreviewGuideLines { Lines = [.. places.Select(y => HorizontalLine(image, y))] };
    }

    public static PreviewGuideLines CreateDiagonals(PixelSize image)
    {
        if (!HasArea(image))
            return new PreviewGuideLines();

        return new PreviewGuideLines { Lines = DiagonalsOf(image) };
    }

    // The diagonals, and from each corner the line at a right angle to a diagonal, up to the edge.
    public static PreviewGuideLines CreateDynamicSymmetry(PixelSize image)
    {
        // In a square image, the lines at a right angle are the diagonals.
        if (!HasArea(image) || image.Width == image.Height)
            return CreateDiagonals(image);

        return new PreviewGuideLines { Lines = [.. DiagonalsOf(image), .. RightAngleLinesOf(image)] };
    }

    // Whole square cells, in the middle of the height.
    public static PreviewGuideLines CreateGrid(PixelSize image, int cells, PreviewGridGap gap)
    {
        if (!HasArea(image) || cells <= 0)
            return new PreviewGuideLines();

        if (gap == PreviewGridGap.None)
            return new PreviewGuideLines { Lines = GridLinesOf(image, cells) };

        return new PreviewGuideLines { Cells = GridCellsOf(image, cells, GapPartOf(gap)) };
    }

    // Circles, and one line for each part. The first line goes up, the next ones follow clockwise.
    public static PreviewGuideLines CreateRadial(PixelSize image, int parts)
    {
        if (!HasArea(image))
            return new PreviewGuideLines();

        var lines = new List<PreviewGuideLine>();
        for (var part = 0; part < parts; part++)
            lines.Add(LineToEdge(image, 2 * Math.PI * part / parts));

        return new PreviewGuideLines { Lines = lines, Radii = RadiiOf(image) };
    }

    private static bool HasArea(PixelSize image) => image.Width > 0 && image.Height > 0;

    private static PreviewGuideLine VerticalLine(PixelSize image, double x) =>
        new(new Point(x, 0), new Point(x, image.Height));

    private static PreviewGuideLine HorizontalLine(PixelSize image, double y) =>
        new(new Point(0, y), new Point(image.Width, y));

    private static PreviewGuideLines CreateCross(PixelSize image, IReadOnlyList<double> places)
    {
        if (!HasArea(image))
            return new PreviewGuideLines();

        var lines = new List<PreviewGuideLine>();
        foreach (var place in places)
        {
            lines.Add(VerticalLine(image, image.Width * place));
            lines.Add(HorizontalLine(image, image.Height * place));
        }

        return new PreviewGuideLines { Lines = lines };
    }

    private static IReadOnlyList<PreviewGuideLine> DiagonalsOf(PixelSize image) =>
    [
        new(new Point(0, 0), new Point(image.Width, image.Height)),
        new(new Point(image.Width, 0), new Point(0, image.Height))
    ];

    private static IReadOnlyList<PreviewGuideLine> RightAngleLinesOf(PixelSize image)
    {
        double width = image.Width;
        double height = image.Height;

        if (width > height)
        {
            var footX = height * height / width;
            return
            [
                new(new Point(0, 0), new Point(footX, height)),
                new(new Point(width, 0), new Point(width - footX, height)),
                new(new Point(0, height), new Point(footX, 0)),
                new(new Point(width, height), new Point(width - footX, 0))
            ];
        }

        var footY = width * width / height;
        return
        [
            new(new Point(0, 0), new Point(width, footY)),
            new(new Point(width, 0), new Point(0, footY)),
            new(new Point(0, height), new Point(width, height - footY)),
            new(new Point(width, height), new Point(0, height - footY))
        ];
    }

    private static IReadOnlyList<PreviewGuideLine> GridLinesOf(PixelSize image, int cells)
    {
        var lines = new List<PreviewGuideLine>();
        for (var column = 1; column < cells; column++)
            lines.Add(VerticalLine(image, (double)image.Width * column / cells));

        var rows = WholeRowsOf(image, cells);
        for (var row = 1; row < rows; row++)
            lines.Add(HorizontalLine(image, RowTop(image, cells, row)));

        if (rows > 0 && !RowsFillTheHeight(image, cells))
        {
            lines.Add(HorizontalLine(image, RowTop(image, cells, 0)));
            lines.Add(HorizontalLine(image, RowTop(image, cells, rows)));
        }

        return lines;
    }

    private static IReadOnlyList<Rect> GridCellsOf(PixelSize image, int cells, double gapPart)
    {
        var cellSize = (double)image.Width / cells;
        var gap = cellSize * gapPart;
        var rects = new List<Rect>();
        for (var row = 0; row < WholeRowsOf(image, cells); row++)
        {
            var top = RowTop(image, cells, row);
            for (var column = 0; column < cells; column++)
                rects.Add(new Rect(cellSize * column + gap / 2, top + gap / 2, cellSize - gap, cellSize - gap));
        }

        return rects;
    }

    private static double GapPartOf(PreviewGridGap gap) => gap switch
    {
        PreviewGridGap.None => 0,
        PreviewGridGap.Small => 0.1,
        PreviewGridGap.Large => 0.2,
        _ => throw new ArgumentOutOfRangeException(nameof(gap), gap, null)
    };

    // Whole numbers only: a division of doubles can give 8.9999999 for 9 rows.
    private static int WholeRowsOf(PixelSize image, int cells) => (int)((long)image.Height * cells / image.Width);

    private static bool RowsFillTheHeight(PixelSize image, int cells) => (long)image.Height * cells % image.Width == 0;

    private static double RowTop(PixelSize image, int cells, int row)
    {
        var cellSize = (double)image.Width / cells;
        return image.Height / 2.0 + (row - WholeRowsOf(image, cells) / 2.0) * cellSize;
    }

    private static IReadOnlyList<double> RadiiOf(PixelSize image)
    {
        var step = Math.Min(image.Width, image.Height) / CirclesInShortSide;
        var end = Math.Max(image.Width, image.Height) * LargestRadiusInLongSide;
        var radii = new List<double>();
        for (var radius = step; radius < end; radius += step)
            radii.Add(radius);

        return radii;
    }

    // The angle starts at the top and goes clockwise.
    private static PreviewGuideLine LineToEdge(PixelSize image, double angle)
    {
        var middle = new Point(image.Width / 2.0, image.Height / 2.0);
        var direction = new Vector(Math.Sin(angle), -Math.Cos(angle));
        var length = Math.Min(middle.X / Math.Abs(direction.X), middle.Y / Math.Abs(direction.Y));
        return new PreviewGuideLine(middle, middle + direction * length);
    }
}
