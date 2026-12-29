// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Controls.Graphs;
using Xunit;

namespace CMiX.UI.Tests.Controls.Graphs;

public class GraphHistoryGeometryTests
{
    private const int Places = 60;
    private const double Gap = 1;
    private static readonly Rect Box = new(4, 4, 359, 42);

    private static IReadOnlyList<Rect> Bars(params double[] values) => GraphHistoryGeometry.Bars(values, Places, 10, Box, Gap, 1);

    private static double[] Same(int count, double value) => Enumerable.Repeat(value, count).ToArray();

    [Fact]
    public void Bars_FewerValuesThanPlaces_AreAtTheRightEnd()
    {
        var full = Bars(Same(Places, 5));

        var bars = Bars(1, 2, 5);

        Assert.Equal(3, bars.Count);
        Assert.Equal(full.Skip(Places - 3).Select(bar => bar.X), bars.Select(bar => bar.X));
        Assert.Equal(Box.Right, bars[^1].Right);
        Assert.True(bars[0].Height < bars[1].Height && bars[1].Height < bars[2].Height, "The newest value is not at the right.");
    }

    [Fact]
    public void Bars_MoreValuesThanPlaces_ShowsTheNewestOnly()
    {
        double[] newest = [.. Same(Places - 1, 2), 8];

        var bars = Bars([1000, 1000, .. newest]);

        Assert.Equal(Bars(newest), bars);
        Assert.Equal(Places, bars.Count);
    }

    [Fact]
    public void Bars_NoValue_HasNoBar()
    {
        Assert.Empty(GraphHistoryGeometry.Bars(null, Places, 10, Box, Gap, 1));
        Assert.Empty(Bars());
        Assert.Empty(Bars(Same(Places, 0)));
        Assert.Empty(GraphHistoryGeometry.Bars(Same(Places, 0), Places, 0, Box, Gap, 1));
    }

    [Fact]
    public void Bars_ALargeValue_HasTheFullHeightAndTheOthersTheirPart()
    {
        var bars = Bars(500, 1000);

        Assert.Equal(Box.Height / 2, bars[0].Height);
        Assert.Equal(Box.Height, bars[1].Height);
        Assert.Equal(Box.Top, bars[1].Top);
        Assert.All(bars, bar => Assert.Equal(Box.Bottom, bar.Bottom));
    }

    [Fact]
    public void Bars_SmallValues_StayUnderTheLeastTop()
    {
        var bar = Assert.Single(Bars(5));

        Assert.Equal(Box.Height / 2, bar.Height);
    }

    // One message beside a large burst still shows.
    [Fact]
    public void Bars_AVerySmallValue_IsOnePixelHigh() => Assert.Equal(1, Bars(1, 100000)[0].Height);

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-5)]
    public void Bars_AValueThatIsNoCount_LeavesItsPlaceEmpty(double value)
    {
        var expected = Bars(10, 5, 10);

        var bars = Bars(10, value, 10);

        Assert.Equal([expected[0], expected[2]], bars);
    }

    // The widths and the scales of a real screen: no bar is outside the box, each gap is one width, and two bars differ by one pixel at most.
    [Theory]
    [InlineData(359, 1)]
    [InlineData(400, 1)]
    [InlineData(281.5, 1)]
    [InlineData(400, 1.25)]
    [InlineData(333.3, 1.5)]
    [InlineData(777, 2)]
    public void Bars_AnyWidthAndScale_AreOnWholePixelsWithOneGap(double width, double scale)
    {
        var box = new Rect(4, 4, width, 42);

        var bars = GraphHistoryGeometry.Bars(Same(Places, 7), Places, 10, box, Gap, scale);

        var edges = bars.SelectMany(bar => new[] { bar.Left, bar.Top, bar.Right, bar.Bottom }).Select(edge => edge * scale).ToList();
        Assert.All(edges, edge => Assert.Equal(Math.Round(edge), edge, 6));

        var gaps = bars.Zip(bars.Skip(1), (first, second) => Math.Round((second.Left - first.Right) * scale)).Distinct();
        Assert.Equal(Math.Round(Gap * scale), Assert.Single(gaps));

        var widths = bars.Select(bar => Math.Round(bar.Width * scale)).ToList();
        Assert.True(widths.Min() >= 1 && widths.Max() - widths.Min() <= 1, $"The bars are {widths.Min()} to {widths.Max()} wide.");

        var halfPixel = 0.5 / scale + 0.001;
        Assert.Equal(box.Left, bars[0].Left, halfPixel);
        Assert.Equal(box.Right, bars[^1].Right, halfPixel);
    }

    [Fact]
    public void Bars_ANarrowBox_LosesTheGapAndKeepsEveryBar()
    {
        var bars = GraphHistoryGeometry.Bars(Same(Places, 7), Places, 10, new Rect(4, 4, 100, 42), Gap, 1);

        Assert.Equal(Places, bars.Count);
        Assert.All(bars, bar => Assert.True(bar.Width >= 1, $"A bar is {bar.Width} wide."));
        Assert.All(bars.Zip(bars.Skip(1)), pair => Assert.Equal(pair.First.Right, pair.Second.Left));
    }

    [Fact]
    public void Bars_ABoxWithNoRoom_HasNoBar()
    {
        Assert.Empty(GraphHistoryGeometry.Bars([5], Places, 10, new Rect(4, 4, 0, 42), Gap, 1));
        Assert.Empty(GraphHistoryGeometry.Bars([5], Places, 10, new Rect(4, 4, 100, 0), Gap, 1));
        Assert.Empty(GraphHistoryGeometry.Bars([5], 0, 10, Box, Gap, 1));
    }
}
