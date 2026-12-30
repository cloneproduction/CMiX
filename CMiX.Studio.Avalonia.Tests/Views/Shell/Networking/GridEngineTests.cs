// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

// The widths are the ones of the whole panel.
public class GridEngineTests : IDisposable
{
    private const double LineHeight = 24;

    private static readonly EngineColumn[] AllColumns = Enum.GetValues<EngineColumn>();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private EngineLinesScreen Show(double panelWidth) =>
        new(windows, panelWidth, null, EngineRows.Running("DL-WALL-01"), EngineRows.Running("DL-WALL-02"), EngineRows.Running("DL-WALL-03"));

    // A line with one part in each column, and one part that covers the numbers. It gets one layout pass, with no window.
    private static GridEngine LayOut(double panelWidth)
    {
        var grid = new GridEngine();
        foreach (var space in new[] { "SpacingSM", "SpacingMD", "SpacingIcons", "ControlHeightXS" })
            grid.Resources[space] = EngineLinesScreen.Resource<double>(space);
        foreach (var column in AllColumns)
        {
            var part = new Border();
            GridEngine.SetColumn(part, column);
            grid.Children.Add(part);
        }

        var wide = new Border();
        GridEngine.SetCoversNumbers(wide, true);
        grid.Children.Add(wide);
        var end = new Border();
        GridEngine.SetIsAtEnd(end, true);
        grid.Children.Add(end);
        var size = new Size(panelWidth - GridEngine.PanelInset, LineHeight);
        grid.Measure(size);
        grid.Arrange(new Rect(size));
        return grid;
    }

    private static Rect BoundsOf(GridEngine grid, EngineColumn column) => grid.Children[(int)column].Bounds;

    private static List<EngineColumn> ShownColumns(GridEngine grid) => AllColumns.Where(column => BoundsOf(grid, column).Width > 0).ToList();

    private static Control PartOf(GridEngine grid, EngineColumn column) =>
        grid.Children.First(part => GridEngine.GetColumn(part) == column && !GridEngine.GetCoversNumbers(part));

    [AvaloniaTheory]
    [InlineData(340)]
    [InlineData(360)]
    [InlineData(430)]
    [InlineData(530)]
    [InlineData(710)]
    [InlineData(1000)]
    public void Column_OfTheNamesAndOfEachEngine_IsAtOnePlace(double panelWidth)
    {
        var screen = Show(panelWidth);
        var grids = screen.Entries.Select(EngineLinesScreen.GridOf).ToList();

        Assert.Equal(3, grids.Count);
        Assert.All(grids.Prepend(screen.Names), grid => Assert.Equal(panelWidth - GridEngine.PanelInset, grid.Bounds.Width));
        foreach (var column in AllColumns)
        {
            var expected = screen.PlaceOf(PartOf(screen.Names, column));
            foreach (var grid in grids)
            {
                var place = screen.PlaceOf(PartOf(grid, column));
                Assert.Equal((expected.X, expected.Width), (place.X, place.Width));
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(1000, true, true)]
    [InlineData(441, true, true)]
    [InlineData(440, false, true)]
    [InlineData(372, false, true)]
    [InlineData(371, false, false)]
    [InlineData(340, false, false)]
    public void Column_OfAPanelThatGetsNarrow_GoesAwayAtItsLimit(double panelWidth, bool showsSlowestFrame, bool showsCpu)
    {
        var shown = ShownColumns(LayOut(panelWidth));

        Assert.Equal(showsSlowestFrame, shown.Contains(EngineColumn.SlowestFrame));
        Assert.Equal(showsCpu, shown.Contains(EngineColumn.CpuPercent));
        Assert.Superset(
            new HashSet<EngineColumn> { EngineColumn.Name, EngineColumn.GpuPercent, EngineColumn.VramUsed, EngineColumn.FramesPerSecond },
            shown.ToHashSet());
    }

    [AvaloniaTheory]
    [InlineData(340, 4)]
    [InlineData(440, 4)]
    [InlineData(441, 4)]
    [InlineData(700, 4)]
    [InlineData(701, 8)]
    [InlineData(1000, 8)]
    public void Columns_ThatShow_HaveOneGapAndEndBeforeTheButton(double panelWidth, double gap)
    {
        var grid = LayOut(panelWidth);
        var places = ShownColumns(grid).Select(column => BoundsOf(grid, column)).ToList();

        Assert.Equal(0, places[0].X);
        Assert.All(places.Zip(places.Skip(1)), pair => Assert.Equal(gap, pair.Second.X - pair.First.Right));
        var end = grid.Children[^1].Bounds;
        Assert.Equal((gap, 16, grid.Bounds.Width - 4), (end.X - places[^1].Right, end.Width, end.Right));
    }

    [AvaloniaFact]
    public void Columns_OfAWidePanel_GiveEachLoadThreePartsAndTheNameTwo()
    {
        var grid = LayOut(1600);
        var load = BoundsOf(grid, EngineColumn.GpuPercent).Width;

        Assert.Equal(load, BoundsOf(grid, EngineColumn.VramUsed).Width);
        Assert.Equal(load, BoundsOf(grid, EngineColumn.CpuPercent).Width);
        Assert.InRange(BoundsOf(grid, EngineColumn.Name).Width, load * 2 / 3, load * 2 / 3 + 3);
    }

    // The line has no window here, so nothing calls a second pass.
    [AvaloniaFact]
    public void Arrange_AfterOneMeasure_IsTheSameAsAfterTheNext()
    {
        foreach (var panelWidth in new[] { 1000.0, 430, 340, 1000 })
        {
            var grid = LayOut(panelWidth);
            var first = grid.Children.Select(part => part.Bounds).ToList();

            grid.InvalidateMeasure();
            grid.Measure(grid.Bounds.Size);
            grid.Arrange(grid.Bounds);

            Assert.Equal(first, grid.Children.Select(part => part.Bounds));
        }
    }

    [AvaloniaTheory]
    [InlineData(340)]
    [InlineData(430)]
    [InlineData(1000)]
    public void CoversNumbers_OfAPart_GivesItAllThePlaceAfterTheName(double panelWidth)
    {
        var grid = LayOut(panelWidth);
        var wide = grid.Children[^2].Bounds;

        Assert.Equal(BoundsOf(grid, EngineColumn.GpuPercent).X, wide.X);
        Assert.Equal(BoundsOf(grid, EngineColumn.FramesPerSecond).Right, wide.Right);
    }

    // A part can be wider than a place of 0, as an icon.
    [AvaloniaFact]
    public void Column_ThatGoesAway_IsBehindTheClip()
    {
        var grid = LayOut(340);

        Assert.True(grid.ClipToBounds);
        Assert.Equal(grid.Bounds.Width, BoundsOf(grid, EngineColumn.CpuPercent).X);
        Assert.Equal(grid.Bounds.Width, BoundsOf(grid, EngineColumn.SlowestFrame).X);
    }

    [AvaloniaFact]
    public void Width_ChangedTwoTimes_MovesTheColumnsOfEachLine()
    {
        var screen = Show(1000);

        for (var i = 0; i < 2; i++)
        {
            AssertCpuShows(screen, 340, false);
            AssertCpuShows(screen, 1000, true);
        }
    }

    private static void AssertCpuShows(EngineLinesScreen screen, double panelWidth, bool shows)
    {
        screen.Window.Width = panelWidth;
        TestServiceProviderFactory.Pump();

        foreach (var grid in screen.Entries.Select(EngineLinesScreen.GridOf).Prepend(screen.Names))
            Assert.Equal(shows, screen.PlaceOf(PartOf(grid, EngineColumn.CpuPercent)).Width > 0);
    }
}
