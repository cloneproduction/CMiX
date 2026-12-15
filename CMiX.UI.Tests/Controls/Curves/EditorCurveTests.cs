// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    // The curve editor: the graph keeps its aspect, a press adds or selects a point, and a drag moves the selection.
    public class EditorCurveTests
    {
        private const double EditorWidth = 300;
        private const float Near = 0.01f;

        private sealed record Shown(Window Window, EditorCurve Editor);

        // The editor is in a stack, as in a card. The window has room around it, so the mouse reaches the points at the edges.
        private static Shown Show(CurveEdit curve, CurveAxis axis)
        {
            var editor = new EditorCurve { Curve = curve, Axis = axis, Width = EditorWidth };
            var card = new StackPanel();
            card.Children.Add(editor);
            var window = TestWindow.Show(new Border { Padding = new Thickness(20), Child = card }, 340, 400);
            TestWindow.Render();
            return new Shown(window, editor);
        }

        private static Shown Show(CurveEdit curve) => Show(curve, CurveAxis.Value);

        // The place of a point of unit space in the window, with Y up.
        private static Point At(Shown shown, double x, double y)
        {
            var size = shown.Editor.Bounds.Size;
            return shown.Editor.TranslatePoint(new Point(x * size.Width, size.Height - y * size.Height), shown.Window)!.Value;
        }

        private static void Hold(Shown shown, Point at)
        {
            shown.Window.MouseMove(at);
            shown.Window.MouseDown(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static void MoveTo(Shown shown, Point to)
        {
            shown.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }

        private static void Release(Shown shown, Point at)
        {
            shown.Window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static CurveEdit WithMiddlePoint()
        {
            var curve = CurveEdit.Identity();
            curve.Add(0.5f, 0.5f);
            return curve;
        }

        [AvaloniaFact]
        public void Measure_ValueAxis_IsSquare()
        {
            var shown = Show(CurveEdit.Identity(), CurveAxis.Value);

            Assert.Equal(EditorWidth, shown.Editor.Bounds.Width);
            Assert.Equal(EditorWidth, shown.Editor.Bounds.Height);
        }

        [AvaloniaFact]
        public void Measure_TimeAxis_IsTwiceAsWideAsHigh()
        {
            var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

            Assert.Equal(EditorWidth, shown.Editor.Bounds.Width);
            Assert.Equal(EditorWidth / 2, shown.Editor.Bounds.Height);
        }

        [AvaloniaFact]
        public void Press_OnEmptySpace_AddsAPoint()
        {
            var curve = CurveEdit.Identity();
            var shown = Show(curve);

            PointerInput.Click(shown.Window, At(shown, 0.5, 0.25));

            Assert.Equal(3, curve.Points.Count);
            Assert.Equal(0.5f, curve.Points[1].X, Near);
            Assert.Equal(0.25f, curve.Points[1].Y, Near);
            Assert.Equal(new[] { 1 }, curve.Selection);
        }

        [AvaloniaFact]
        public void Drag_APoint_MovesIt()
        {
            var curve = WithMiddlePoint();
            var shown = Show(curve);

            Hold(shown, At(shown, 0.5, 0.5));
            MoveTo(shown, At(shown, 0.6, 0.6));
            MoveTo(shown, At(shown, 0.75, 0.75));
            Release(shown, At(shown, 0.75, 0.75));

            Assert.Equal(3, curve.Points.Count);
            Assert.Equal(0.75f, curve.Points[1].X, Near);
            Assert.Equal(0.75f, curve.Points[1].Y, Near);
        }

        [AvaloniaFact]
        public void RightPress_DuringADrag_PutsThePointBack()
        {
            var curve = WithMiddlePoint();
            var shown = Show(curve);

            Hold(shown, At(shown, 0.5, 0.5));
            MoveTo(shown, At(shown, 0.6, 0.6));
            MoveTo(shown, At(shown, 0.75, 0.75));
            Assert.Equal(0.75f, curve.Points[1].X, Near);
            var at = At(shown, 0.75, 0.75);
            shown.Window.MouseDown(at, MouseButton.Right);
            shown.Window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            MoveTo(shown, At(shown, 0.25, 0.25));
            Release(shown, At(shown, 0.25, 0.25));

            Assert.Equal(new CurvePoint(0.5f, 0.5f, CurvePointShape.Smooth, 0f), curve.Points[1]);
            Assert.Equal(new[] { 1 }, curve.Selection);
            Assert.NotEqual(true, shown.Editor.ContextMenu?.IsOpen);
        }

        [AvaloniaFact]
        public void ShiftPress_OnAPoint_AddsItToTheSelection()
        {
            var curve = CurveEdit.Identity();
            curve.Add(0.25f, 0.25f);
            curve.Add(0.75f, 0.75f);
            var points = curve.Points.ToArray();
            var shown = Show(curve);

            var at = At(shown, 0.25, 0.25);
            shown.Window.MouseMove(at, RawInputModifiers.Shift);
            shown.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Shift);
            shown.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { 1, 2 }, Sorted(curve.Selection));
            Assert.Equal(points, curve.Points);
        }

        private static int[] Sorted(IReadOnlyList<int> selection)
        {
            return selection.OrderBy(i => i).ToArray();
        }
    }
}
