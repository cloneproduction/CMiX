// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using CMiX.Studio.Avalonia.Preview.Guides;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview.Guides;

public class PreviewGuideLinesTests
{
    private const double Tolerance = 1e-6;

    private static readonly PixelSize Landscape = new(1920, 1080);
    private static readonly PixelSize Portrait = new(1080, 1920);
    private static readonly PixelSize Square = new(1000, 1000);

    private static PreviewGuideLine Line(double startX, double startY, double endX, double endY) =>
        new(new Point(startX, startY), new Point(endX, endY));

    private static void AssertPoint(Point expected, Point actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }

    private static void AssertLines(PreviewGuideLines guide, params PreviewGuideLine[] expected)
    {
        Assert.Equal(expected.Length, guide.Lines.Count);
        foreach (var (expectedLine, line) in expected.Zip(guide.Lines))
        {
            AssertPoint(expectedLine.Start, line.Start);
            AssertPoint(expectedLine.End, line.End);
        }

        Assert.Empty(guide.Cells);
        Assert.Empty(guide.Radii);
    }

    private static void AssertRect(Rect expected, Rect actual)
    {
        AssertPoint(expected.TopLeft, actual.TopLeft);
        AssertPoint(expected.BottomRight, actual.BottomRight);
    }

    private static void AssertInside(PixelSize image, Point point)
    {
        Assert.InRange(point.X, -Tolerance, image.Width + Tolerance);
        Assert.InRange(point.Y, -Tolerance, image.Height + Tolerance);
    }

    private static bool IsOnEdge(PixelSize image, Point point) =>
        Math.Abs(point.X) < Tolerance || Math.Abs(point.X - image.Width) < Tolerance ||
        Math.Abs(point.Y) < Tolerance || Math.Abs(point.Y - image.Height) < Tolerance;

    // The places of the horizontal lines, from top to bottom.
    private static double[] RowPlaces(PreviewGuideLines guide) =>
        [.. guide.Lines.Where(line => line.Start.Y == line.End.Y).Select(line => line.Start.Y).Order()];

    private static double[] ColumnPlaces(PreviewGuideLines guide) =>
        [.. guide.Lines.Where(line => line.Start.X == line.End.X).Select(line => line.Start.X).Order()];

    private static IEnumerable<PreviewGuideLines> AllGuides(PixelSize image)
    {
        yield return PreviewGuideLines.CreateCenter(image);
        yield return PreviewGuideLines.CreateThirds(image);
        yield return PreviewGuideLines.CreateGoldenRatio(image);
        yield return PreviewGuideLines.CreateInnerSquares(image);
        yield return PreviewGuideLines.CreateDiagonals(image);
        yield return PreviewGuideLines.CreateDynamicSymmetry(image);

        foreach (var gap in Enum.GetValues<PreviewGridGap>())
        {
            foreach (var cells in new[] { 8, 16, 32 })
                yield return PreviewGuideLines.CreateGrid(image, cells, gap);
        }

        foreach (var parts in new[] { 4, 5, 6, 8, 12 })
            yield return PreviewGuideLines.CreateRadial(image, parts);
    }

    [Fact]
    public void CreateCenter_ForEachImage_CrossesInTheMiddle()
    {
        AssertLines(PreviewGuideLines.CreateCenter(Landscape), Line(960, 0, 960, 1080), Line(0, 540, 1920, 540));
        AssertLines(PreviewGuideLines.CreateCenter(Portrait), Line(540, 0, 540, 1920), Line(0, 960, 1080, 960));
        AssertLines(PreviewGuideLines.CreateCenter(Square), Line(500, 0, 500, 1000), Line(0, 500, 1000, 500));
    }

    [Fact]
    public void CreateThirds_ForEachImage_CrossesAtEachThird()
    {
        AssertLines(PreviewGuideLines.CreateThirds(Landscape),
            Line(640, 0, 640, 1080), Line(0, 360, 1920, 360), Line(1280, 0, 1280, 1080), Line(0, 720, 1920, 720));
        AssertLines(PreviewGuideLines.CreateThirds(Portrait),
            Line(360, 0, 360, 1920), Line(0, 640, 1080, 640), Line(720, 0, 720, 1920), Line(0, 1280, 1080, 1280));
        AssertLines(PreviewGuideLines.CreateThirds(Square),
            Line(1000.0 / 3, 0, 1000.0 / 3, 1000), Line(0, 1000.0 / 3, 1000, 1000.0 / 3),
            Line(2000.0 / 3, 0, 2000.0 / 3, 1000), Line(0, 2000.0 / 3, 1000, 2000.0 / 3));
    }

    [Fact]
    public void CreateGoldenRatio_ForEachImage_CrossesAtTheGoldenParts()
    {
        AssertLines(PreviewGuideLines.CreateGoldenRatio(Landscape),
            Line(733.37472, 0, 733.37472, 1080), Line(0, 412.52328, 1920, 412.52328),
            Line(1186.62528, 0, 1186.62528, 1080), Line(0, 667.47672, 1920, 667.47672));
        AssertLines(PreviewGuideLines.CreateGoldenRatio(Portrait),
            Line(412.52328, 0, 412.52328, 1920), Line(0, 733.37472, 1080, 733.37472),
            Line(667.47672, 0, 667.47672, 1920), Line(0, 1186.62528, 1080, 1186.62528));
        AssertLines(PreviewGuideLines.CreateGoldenRatio(Square),
            Line(381.966, 0, 381.966, 1000), Line(0, 381.966, 1000, 381.966),
            Line(618.034, 0, 618.034, 1000), Line(0, 618.034, 1000, 618.034));
    }

    [Fact]
    public void CreateInnerSquares_ForALongImage_EndsTheSquareOfEachEnd()
    {
        AssertLines(PreviewGuideLines.CreateInnerSquares(Landscape),
            Line(1080, 0, 1080, 1080), Line(840, 0, 840, 1080));
        AssertLines(PreviewGuideLines.CreateInnerSquares(Portrait),
            Line(0, 1080, 1080, 1080), Line(0, 840, 1080, 840));
    }

    [Fact]
    public void CreateInnerSquares_ForASquareImage_GivesNoLine()
    {
        AssertLines(PreviewGuideLines.CreateInnerSquares(Square));
    }

    [Fact]
    public void CreateInnerSquares_WhenTheSquaresTouch_GivesTheirLineOnce()
    {
        AssertLines(PreviewGuideLines.CreateInnerSquares(new PixelSize(2000, 1000)), Line(1000, 0, 1000, 1000));
    }

    [Fact]
    public void CreateDiagonals_ForEachImage_GoesFromCornerToCorner()
    {
        AssertLines(PreviewGuideLines.CreateDiagonals(Landscape), Line(0, 0, 1920, 1080), Line(1920, 0, 0, 1080));
        AssertLines(PreviewGuideLines.CreateDiagonals(Portrait), Line(0, 0, 1080, 1920), Line(1080, 0, 0, 1920));
        AssertLines(PreviewGuideLines.CreateDiagonals(Square), Line(0, 0, 1000, 1000), Line(1000, 0, 0, 1000));
    }

    [Fact]
    public void CreateDynamicSymmetry_ForALongImage_AddsALineFromEachCorner()
    {
        AssertLines(PreviewGuideLines.CreateDynamicSymmetry(Landscape),
            Line(0, 0, 1920, 1080), Line(1920, 0, 0, 1080),
            Line(0, 0, 607.5, 1080), Line(1920, 0, 1312.5, 1080),
            Line(0, 1080, 607.5, 0), Line(1920, 1080, 1312.5, 0));
        AssertLines(PreviewGuideLines.CreateDynamicSymmetry(Portrait),
            Line(0, 0, 1080, 1920), Line(1080, 0, 0, 1920),
            Line(0, 0, 1080, 607.5), Line(1080, 0, 0, 607.5),
            Line(0, 1920, 1080, 1312.5), Line(1080, 1920, 0, 1312.5));
    }

    [Fact]
    public void CreateDynamicSymmetry_ForASquareImage_GivesOnlyTheDiagonals()
    {
        AssertLines(PreviewGuideLines.CreateDynamicSymmetry(Square), Line(0, 0, 1000, 1000), Line(1000, 0, 0, 1000));
    }

    // The first and the last row are the horizontal lines nearest to the edges.
    [Theory]
    [InlineData(1920, 1080, 8, 5, 60, 1020)]
    [InlineData(1920, 1080, 16, 8, 120, 960)]
    [InlineData(1920, 1080, 32, 17, 60, 1020)]
    [InlineData(1080, 1920, 8, 15, 15, 1905)]
    [InlineData(1080, 1920, 16, 29, 15, 1905)]
    [InlineData(1080, 1920, 32, 57, 15, 1905)]
    [InlineData(1000, 1000, 8, 7, 125, 875)]
    [InlineData(1000, 1000, 16, 15, 62.5, 937.5)]
    [InlineData(1000, 1000, 32, 31, 31.25, 968.75)]
    public void CreateGrid_WithoutGap_GivesTheLinesOfTheWholeCells(
        int width, int height, int cells, int rowLines, double firstRow, double lastRow)
    {
        var guide = PreviewGuideLines.CreateGrid(new PixelSize(width, height), cells, PreviewGridGap.None);

        var cellSize = (double)width / cells;
        var columns = ColumnPlaces(guide);
        var rows = RowPlaces(guide);
        Assert.Equal(cells - 1, columns.Length);
        Assert.Equal(rowLines, rows.Length);
        Assert.Equal(columns.Length + rows.Length, guide.Lines.Count);
        Assert.All(columns.Index(), column => Assert.Equal(cellSize * (column.Index + 1), column.Item, Tolerance));
        Assert.All(rows.Index(), row => Assert.Equal(firstRow + cellSize * row.Index, row.Item, Tolerance));
        Assert.Equal(lastRow, rows[^1], Tolerance);
        Assert.Empty(guide.Cells);
    }

    [Theory]
    [InlineData(1920, 1080, 8, 4, 60)]
    [InlineData(1920, 1080, 16, 9, 0)]
    [InlineData(1920, 1080, 32, 18, 0)]
    [InlineData(1080, 1920, 8, 14, 15)]
    [InlineData(1080, 1920, 16, 28, 15)]
    [InlineData(1080, 1920, 32, 56, 15)]
    [InlineData(1000, 1000, 8, 8, 0)]
    [InlineData(1000, 1000, 16, 16, 0)]
    [InlineData(1000, 1000, 32, 32, 0)]
    public void CreateGrid_WithAGap_GivesOneSmallerRectForEachWholeCell(
        int width, int height, int cells, int rows, double top)
    {
        var image = new PixelSize(width, height);
        var cellSize = (double)width / cells;

        AssertCells(PreviewGuideLines.CreateGrid(image, cells, PreviewGridGap.Small), cellSize * 0.1);
        AssertCells(PreviewGuideLines.CreateGrid(image, cells, PreviewGridGap.Large), cellSize * 0.2);

        void AssertCells(PreviewGuideLines guide, double gap)
        {
            var size = cellSize - gap;
            Assert.Empty(guide.Lines);
            Assert.Equal(cells * rows, guide.Cells.Count);
            AssertRect(new Rect(gap / 2, top + gap / 2, size, size), guide.Cells[0]);
            AssertRect(new Rect(width - gap / 2 - size, height - top - gap / 2 - size, size, size), guide.Cells[^1]);
        }
    }

    [Fact]
    public void CreateGrid_WhenTheCellsDoNotDivideWell_KeepsEachRow()
    {
        Assert.All(Enumerable.Range(1, 100), cells =>
        {
            var lines = PreviewGuideLines.CreateGrid(Square, cells, PreviewGridGap.None);
            var rects = PreviewGuideLines.CreateGrid(Square, cells, PreviewGridGap.Small);
            Assert.Equal(cells - 1, RowPlaces(lines).Length);
            Assert.Equal(cells * cells, rects.Cells.Count);
        });
    }

    [Fact]
    public void CreateGrid_WhenNoCellFitsTheHeight_GivesNoRow()
    {
        var image = new PixelSize(1000, 100);

        Assert.Empty(RowPlaces(PreviewGuideLines.CreateGrid(image, 8, PreviewGridGap.None)));
        Assert.Empty(PreviewGuideLines.CreateGrid(image, 8, PreviewGridGap.Small).Cells);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(12)]
    public void CreateRadial_ForEachImage_EndsEachPartOnTheEdge(int parts)
    {
        Assert.All(new[] { Landscape, Portrait, Square }, image =>
        {
            var middle = new Point(image.Width / 2.0, image.Height / 2.0);
            var lines = PreviewGuideLines.CreateRadial(image, parts).Lines;

            Assert.Equal(parts, lines.Count);
            AssertPoint(new Point(middle.X, 0), lines[0].End);
            Assert.All(lines.Index(), line =>
            {
                AssertPoint(middle, line.Item.Start);
                AssertInside(image, line.Item.End);
                Assert.True(IsOnEdge(image, line.Item.End));

                Vector direction = line.Item.End - middle;
                var angle = 2 * Math.PI * line.Index / parts;
                Assert.Equal(Math.Sin(angle), direction.X / direction.Length, Tolerance);
                Assert.Equal(-Math.Cos(angle), direction.Y / direction.Length, Tolerance);
            });
        });
    }

    [Fact]
    public void CreateRadial_WithFourParts_GoesClockwiseFromTheTop()
    {
        var lines = PreviewGuideLines.CreateRadial(Landscape, 4).Lines;

        AssertPoint(new Point(960, 0), lines[0].End);
        AssertPoint(new Point(1920, 540), lines[1].End);
        AssertPoint(new Point(960, 1080), lines[2].End);
        AssertPoint(new Point(0, 540), lines[3].End);
    }

    [Fact]
    public void CreateRadial_ForEachImage_StepsTheCirclesByAnEighthOfTheShortSide()
    {
        double[] longImage = [135, 270, 405, 540, 675, 810, 945, 1080];

        Assert.Equal(longImage, PreviewGuideLines.CreateRadial(Landscape, 8).Radii);
        Assert.Equal(longImage, PreviewGuideLines.CreateRadial(Portrait, 8).Radii);
        Assert.Equal([125, 250, 375, 500], PreviewGuideLines.CreateRadial(Square, 8).Radii);
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1080, 1920)]
    [InlineData(1000, 1000)]
    [InlineData(1366, 768)]
    public void Create_ForEachGuide_StaysInTheImage(int width, int height)
    {
        var image = new PixelSize(width, height);

        Assert.All(AllGuides(image), guide =>
        {
            Assert.All(guide.Lines, line =>
            {
                AssertInside(image, line.Start);
                AssertInside(image, line.End);
            });
            Assert.All(guide.Cells, cell =>
            {
                AssertInside(image, cell.TopLeft);
                AssertInside(image, cell.BottomRight);
            });
        });
    }

    [Theory]
    [InlineData(0, 1080)]
    [InlineData(1920, 0)]
    [InlineData(0, 0)]
    public void Create_WithoutAnImage_GivesNothing(int width, int height)
    {
        Assert.All(AllGuides(new PixelSize(width, height)), guide =>
        {
            Assert.Empty(guide.Lines);
            Assert.Empty(guide.Cells);
            Assert.Empty(guide.Radii);
        });
    }
}
