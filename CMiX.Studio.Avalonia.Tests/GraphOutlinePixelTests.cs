// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The outline of a graph is a BorderOutlined in the template of EditorCurve and EditorSteps. It is drawn over Render,
    // it sits on the box of the graph, and it lights when the pointer is on an editable graph. This needs the real renderer.
    public class GraphOutlinePixelTests
    {
        private const double GraphWidth = 200;
        private const int RedChannel = 0;
        private const int GreenChannel = 1;
        private const int BlueChannel = 2;

        private static Window Show(TemplatedControl graph)
        {
            graph.Width = GraphWidth;
            var window = new Window { Content = new Border { Padding = new Thickness(20), Child = graph }, Width = 300, Height = 300 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static StepsEdit Full()
        {
            var steps = new StepsEdit();
            steps.Load(Enumerable.Repeat(1f, StepsEdit.ValueCount).ToArray());
            return steps;
        }

        private static BorderPositioned Outline(TemplatedControl graph) =>
            graph.GetVisualDescendants().OfType<BorderPositioned>().Single(border => border.Name == "borderOutline");

        private static Color ColorOf(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        private static Color OutlineColor(TemplatedControl graph) => ((ISolidColorBrush)Outline(graph).BorderBrush!).Color;

        private static Color PixelAt(InkFrame frame, Point place) =>
            Color.FromRgb((byte)frame.Channel((int)place.X, (int)place.Y, RedChannel),
                (byte)frame.Channel((int)place.X, (int)place.Y, GreenChannel),
                (byte)frame.Channel((int)place.X, (int)place.Y, BlueChannel));

        private static void HoverCenter(Window window, TemplatedControl graph)
        {
            window.MouseMove(graph.TranslatePoint(new Rect(graph.Bounds.Size).Center, window)!.Value);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Render_FullBars_DrawsTheOutlineOverTheBars()
        {
            var editor = new EditorSteps { Steps = Full() };
            var window = Show(editor);
            var top = editor.TranslatePoint(new Point(editor.Bounds.Width / 2, 0), window)!.Value;
            var inside = editor.TranslatePoint(new Point(editor.Bounds.Width / 2, editor.Bounds.Height / 2), window)!.Value;

            var frame = InkFrame.Capture(window);

            Assert.NotEqual(ColorOf("OutlineInputBrush"), PixelAt(frame, inside));
            Assert.Equal(ColorOf("OutlineInputBrush"), PixelAt(frame, top));
        }

        [AvaloniaFact]
        public void Arrange_EitherGraph_PutsTheOutlineOnTheBoxWithTheCornersOfTheGraph()
        {
            var curve = new EditorCurve { Curve = CurveEdit.Identity() };
            var steps = new EditorSteps { Steps = Full() };
            Show(curve);
            Show(steps);

            foreach (var graph in new TemplatedControl[] { curve, steps })
            {
                Assert.Equal(new Rect(graph.Bounds.Size), Outline(graph).Bounds);
                Assert.Equal(graph.CornerRadius, Outline(graph).CornerRadius);
                Assert.False(Outline(graph).IsHitTestVisible);
            }
        }

        [AvaloniaFact]
        public void MouseMove_OntoTheSteps_LightsTheOutline()
        {
            var editor = new EditorSteps { Steps = Full() };
            var window = Show(editor);
            Assert.Equal(ColorOf("OutlineInputBrush"), OutlineColor(editor));

            HoverCenter(window, editor);

            Assert.True(editor.IsPointerOver);
            Assert.Equal(ColorOf("OutlineInputHoverBrush"), OutlineColor(editor));
        }

        [AvaloniaFact]
        public void MouseMove_OntoAnEditableCurve_LightsTheOutline()
        {
            var editor = new EditorCurve { Curve = CurveEdit.Identity() };
            var window = Show(editor);

            HoverCenter(window, editor);

            Assert.True(editor.IsPointerOver);
            Assert.Equal(ColorOf("OutlineInputHoverBrush"), OutlineColor(editor));
        }

        [AvaloniaFact]
        public void MouseMove_OntoAReadOnlyCurve_KeepsTheOutline()
        {
            var editor = new EditorCurve { Curve = CurveEdit.Identity(), IsReadOnly = true };
            var window = Show(editor);

            HoverCenter(window, editor);

            Assert.True(editor.IsPointerOver);
            Assert.Equal(ColorOf("OutlineInputBrush"), OutlineColor(editor));
        }
    }
}
