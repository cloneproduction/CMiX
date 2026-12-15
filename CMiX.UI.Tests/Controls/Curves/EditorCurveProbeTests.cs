// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    // The probe of the design of EditorCurve: a TemplatedControl that draws its graph in Render,
    // keeps a fixed aspect in a card, and maps a point of unit space to the graph box with Y up.
    public class EditorCurveProbeTests
    {
        private const double CardWidth = 340;
        private const double ToneAspect = 1;
        private const double TimeAspect = 0.5;

        // The graph fills its box and draws one point. The template holds one mark in the top left corner.
        private sealed class ProbeGraph : TemplatedControl
        {
            private readonly List<string> log;

            public ProbeGraph(List<string> log, double aspect)
            {
                this.log = log;
                Aspect = aspect;
                Template = new FuncControlTemplate<ProbeGraph>((_, _) => new ProbeMark(log));
            }

            public double Aspect { get; }

            public Point Point { get; set; } = new Point(0.5, 0.5);

            public static Point ToPlace(Rect box, Point unit) =>
                new Point(box.X + unit.X * box.Width, box.Bottom - unit.Y * box.Height);

            protected override Size MeasureOverride(Size availableSize)
            {
                var size = new Size(availableSize.Width, availableSize.Width * Aspect);
                base.MeasureOverride(size);
                return size;
            }

            public override void Render(DrawingContext context)
            {
                log.Add("graph");
                var box = new Rect(Bounds.Size);
                context.FillRectangle(Brushes.Black, box);
                context.DrawEllipse(Brushes.White, null, ToPlace(box, Point), 4, 4);
            }
        }

        private sealed class ProbeMark : Control
        {
            private readonly List<string> log;

            public ProbeMark(List<string> log) => this.log = log;

            public override void Render(DrawingContext context)
            {
                log.Add("mark");
                context.FillRectangle(Brushes.Red, new Rect(0, 0, 10, 10));
            }
        }

        private sealed record Shown(Window Window, ProbeGraph Graph);

        private static Shown ShowInCard(double aspect, List<string> log)
        {
            var graph = new ProbeGraph(log, aspect);
            var card = new StackPanel { Width = CardWidth, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
            card.Children.Add(graph);
            var window = TestWindow.Show(card, 400, 500);
            TestWindow.Render();
            return new Shown(window, graph);
        }

        [AvaloniaFact]
        public void Render_GraphWithATemplateChild_DrawsTheGraphFirstAndTheChildAbove()
        {
            var log = new List<string>();
            var (window, graph) = ShowInCard(ToneAspect, log);

            Assert.Equal(new[] { "graph", "mark" }, log.Distinct().ToArray());
            Assert.IsType<ProbeMark>(graph.GetVisualChildren().Single());
            window.Close();
        }

        [AvaloniaFact]
        public void InputHitTest_OnTheDrawnGraph_ReturnsTheGraphAndOnTheMarkReturnsTheMark()
        {
            var (window, graph) = ShowInCard(ToneAspect, new List<string>());

            var center = graph.TranslatePoint(new Point(graph.Bounds.Width / 2, graph.Bounds.Height / 2), window)!.Value;
            var corner = graph.TranslatePoint(new Point(5, 5), window)!.Value;

            Assert.Same(graph, window.InputHitTest(center));
            Assert.IsType<ProbeMark>(window.InputHitTest(corner));
            window.Close();
        }

        [AvaloniaFact]
        public void Measure_ToneAspectInACard_GivesASquareOfTheCardWidth()
        {
            var (window, graph) = ShowInCard(ToneAspect, new List<string>());

            Assert.Equal(CardWidth, graph.Bounds.Width);
            Assert.Equal(CardWidth, graph.Bounds.Height);
            window.Close();
        }

        [AvaloniaFact]
        public void Measure_TimeAspectInACard_GivesHalfTheCardWidthAsHeight()
        {
            var (window, graph) = ShowInCard(TimeAspect, new List<string>());

            Assert.Equal(CardWidth, graph.Bounds.Width);
            Assert.Equal(CardWidth / 2, graph.Bounds.Height);
            window.Close();
        }

        [AvaloniaFact]
        public void ToPlace_CenterAndOrigin_MapToTheCenterAndTheBottomLeft()
        {
            var box = new Rect(10, 20, 340, 170);

            Assert.Equal(new Point(180, 105), ProbeGraph.ToPlace(box, new Point(0.5, 0.5)));
            Assert.Equal(new Point(10, 190), ProbeGraph.ToPlace(box, new Point(0, 0)));
            Assert.Equal(new Point(350, 20), ProbeGraph.ToPlace(box, new Point(1, 1)));
        }

        [AvaloniaFact]
        public void ToPlace_CenterInTheShownGraph_IsTheCenterOfItsBounds()
        {
            var (window, graph) = ShowInCard(TimeAspect, new List<string>());

            var place = ProbeGraph.ToPlace(new Rect(graph.Bounds.Size), new Point(0.5, 0.5));

            Assert.Equal(new Point(CardWidth / 2, CardWidth / 4), place);
            window.Close();
        }
    }
}
