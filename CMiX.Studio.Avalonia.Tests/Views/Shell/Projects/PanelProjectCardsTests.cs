// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class PanelProjectCardsTests : IDisposable
{
    private const double Min = 190;
    private const double Gap = 8;
    private const double CardHeight = 100;

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static PanelProjectCards PanelOf(int cards)
    {
        var panel = new PanelProjectCards { MinColumnWidth = Min, Spacing = Gap };
        for (var index = 0; index < cards; index++)
            panel.Children.Add(new Border { MinHeight = CardHeight });
        return panel;
    }

    private static PanelProjectCards LayOut(int cards, double width)
    {
        var panel = PanelOf(cards);
        LayOut(panel, width);
        return panel;
    }

    private static void LayOut(PanelProjectCards panel, double width)
    {
        panel.Measure(new Size(width, double.PositiveInfinity));
        panel.Arrange(new Rect(0, 0, width, panel.DesiredSize.Height));
    }

    private static void AssertFillsTheLine(PanelProjectCards panel, int columns)
    {
        var line = panel.Children.Take(columns).Select(card => card.Bounds).ToList();
        Assert.All(line, card => Assert.Equal(0, card.Y));
        Assert.Equal(0, line[0].X);
        Assert.Equal(panel.Bounds.Width, line[^1].Right, 6);
        Assert.InRange(line.Max(card => card.Width) - line.Min(card => card.Width), 0, 1.000001);
        for (var column = 1; column < columns; column++)
            Assert.Equal(Gap, line[column].X - line[column - 1].Right, 6);
    }

    [AvaloniaTheory]
    [InlineData(560, 2)]
    [InlineData(586, 3)]
    [InlineData(585, 2)]
    [InlineData(1000, 5)]
    [InlineData(1920, 9)]
    public void Arrange_TwentyCards_FillsEachLineWithEqualColumns(double width, int columns)
    {
        var panel = LayOut(20, width);

        AssertFillsTheLine(panel, columns);
        Assert.Equal(new Point(0, CardHeight + Gap), panel.Children[columns].Bounds.Position);
        var lines = (20 + columns - 1) / columns;
        Assert.Equal(lines * (CardHeight + Gap) - Gap, panel.DesiredSize.Height);
    }

    [AvaloniaTheory]
    [InlineData(560)]
    [InlineData(1000)]
    [InlineData(1920)]
    public void Arrange_LastLineNotFull_KeepsTheColumns(double width)
    {
        var panel = LayOut(20, width);
        var columns = panel.Children.Count(card => card.Bounds.Y == 0);
        var full = LayOut(columns + 1, width);

        Assert.Equal(full.Children[0].Bounds.Width, full.Children[columns].Bounds.Width);
        Assert.Equal(0, full.Children[columns].Bounds.X);
        for (var index = columns; index < 20; index++)
        {
            Assert.Equal(panel.Children[index % columns].Bounds.X, panel.Children[index].Bounds.X);
            Assert.Equal(panel.Children[index % columns].Bounds.Width, panel.Children[index].Bounds.Width);
        }
    }

    [AvaloniaTheory]
    [InlineData(560, 276)]
    [InlineData(1000, 194)]
    [InlineData(1920, 206)]
    [InlineData(120, 120)]
    public void Arrange_OneCard_HasTheWidthOfOneColumn(double width, double cardWidth)
    {
        var panel = LayOut(1, width);

        Assert.Equal(new Rect(0, 0, cardWidth, CardHeight), panel.Children[0].Bounds);
    }

    [AvaloniaFact]
    public void Arrange_LineUnderTheMinimum_GivesOneColumnOfTheLine()
    {
        var panel = LayOut(20, 120);

        Assert.All(panel.Children, card => Assert.Equal(120, card.Bounds.Width));
        Assert.Equal(20, panel.Children.Select(card => card.Bounds.Y).Distinct().Count());
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(120)]
    [InlineData(1920)]
    [InlineData(double.PositiveInfinity)]
    public void Measure_NoCards_HasNoHeight(double width)
    {
        var panel = PanelOf(0);
        panel.Measure(new Size(width, double.PositiveInfinity));

        Assert.Equal(0, panel.DesiredSize.Height);
    }

    [AvaloniaFact]
    public void Measure_InfiniteWidth_PutsTheCardsInOneLine()
    {
        var panel = PanelOf(20);
        panel.Measure(Size.Infinity);
        panel.Arrange(new Rect(panel.DesiredSize));

        Assert.Equal(new Size(20 * (Min + Gap) - Gap, CardHeight), panel.DesiredSize);
        Assert.All(panel.Children, card => Assert.Equal(Min, card.Bounds.Width));
        AssertFillsTheLine(panel, 20);
    }

    [AvaloniaFact]
    public void Arrange_OneHigherCard_GivesItsHeightToItsLine()
    {
        var panel = PanelOf(4);
        panel.Children[1].MinHeight = 150;
        LayOut(panel, 560);

        Assert.Equal([150, 150, CardHeight, CardHeight], panel.Children.Select(card => card.Bounds.Height));
        Assert.Equal(150 + Gap, panel.Children[2].Bounds.Y);
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void Arrange_AtAScaleOfTheDisplay_EndsAtTheEdge(double scale)
    {
        var panel = PanelOf(20);
        var window = windows.Add(TestWindows.WindowAtScale(panel, scale));
        window.Show();
        foreach (var width in new[] { 560, 700, 1000, 1001, 1920 })
        {
            window.Width = width;
            window.Settle();

            Assert.Equal(width, panel.Bounds.Width, 0.99);
            AssertFillsTheLine(panel, panel.Children.Count(card => card.Bounds.Y == 0));
        }
    }

    [AvaloniaFact]
    public void Spacing_Changed_MovesTheCards()
    {
        var panel = PanelOf(4);
        var window = windows.Add(new Window { Content = panel, Width = 560, Height = 400 });
        window.Show();
        panel.Spacing = 20;
        window.Settle();
        Assert.Equal(290, panel.Children[1].Bounds.X);

        panel.MinColumnWidth = 500;
        window.Settle();
        Assert.Equal(560, panel.Children[1].Bounds.Width);
    }
}
