// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Graphs;

public class GraphHistoryTests
{
    private const double GraphHeight = 50;

    // Counts the draws, with the theme of the graph.
    private sealed class GraphCounted : GraphHistory
    {
        public int Draws { get; private set; }

        protected override Type StyleKeyOverride => typeof(GraphHistory);

        public override void Render(DrawingContext context)
        {
            Draws++;
            base.Render(context);
        }
    }

    private static GraphCounted Show(params double[] values)
    {
        var graph = new GraphCounted { Width = 300, Height = GraphHeight, MinimumTop = 10, Values = values };
        TestWindow.Show(graph, 400, 100);
        TestWindow.Render();
        return graph;
    }

    // The background, then the bars.
    private static GeometryDrawing[] DrawingsOf(GraphHistory graph)
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
            graph.Render(context);
        return group.Children.OfType<GeometryDrawing>().ToArray();
    }

    private static Color ColorOf(GeometryDrawing drawing) => ((ISolidColorBrush)drawing.Brush!).Color;

    [AvaloniaFact]
    public void Render_TwoValues_DrawsTheBackgroundAndTheBarsInsideThePadding()
    {
        var graph = Show(5, 20);
        var inside = new Rect(graph.Bounds.Size).Deflate(Tokens.Get<Thickness>("PaddingTight"));

        var drawings = DrawingsOf(graph);

        Assert.Equal(3, drawings.Length);
        Assert.Equal(new Rect(graph.Bounds.Size), drawings[0].Geometry!.Bounds);
        Assert.Equal(Tokens.Color("SurfaceInputBrush"), ColorOf(drawings[0]));
        Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), graph.CornerRadius);
        Assert.All(drawings.Skip(1), bar => Assert.Equal(Tokens.Color("IconMutedBrush"), ColorOf(bar)));
        Assert.All(drawings.Skip(1), bar => Assert.True(inside.Contains(bar.Geometry!.Bounds), $"The bar {bar.Geometry!.Bounds} is outside {inside}."));
        Assert.Equal(inside.Right, drawings[2].Geometry!.Bounds.Right);
        Assert.Equal(inside.Height, drawings[2].Geometry!.Bounds.Height);
    }

    [AvaloniaFact]
    public void Values_ANewListTwoTimes_DrawsTheGraphAgain()
    {
        var graph = Show(5);

        for (var bars = 2; bars < 4; bars++)
        {
            var before = graph.Draws;
            graph.Values = Enumerable.Repeat(5d, bars).ToList();
            TestWindow.Render();

            Assert.True(graph.Draws > before, "The graph did not draw again.");
            Assert.Equal(bars + 1, DrawingsOf(graph).Length);
        }
    }

    [AvaloniaFact]
    public void Values_Null_DrawsTheBackgroundOnly()
    {
        var graph = Show(5);

        graph.Values = null;

        Assert.Single(DrawingsOf(graph));
    }

    [AvaloniaFact]
    public void Show_AGraph_TakesNoInput()
    {
        var graph = Show(5);

        Assert.False(graph.Focusable);
        Assert.False(graph.IsHitTestVisible);
        Assert.Equal(60, graph.Count);
    }
}
