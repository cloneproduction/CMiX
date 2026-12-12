// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Drag;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Drag
{
    // Shift slows a drag down by DragStepRules.FineFactor, and Ctrl snaps the value of the drag to a step.
    public class DragSpeedTests
    {
        private const double FineFactor = DragStepRules.FineFactor;

        // The saturation of the wheel after a press at the given local point and the moves that follow.
        private static double SaturationAfter(Point pressAt, params (Point At, KeyModifiers Modifiers)[] moves)
        {
            var (wheel, window, _) = ColorWheelHost.Show();
            var pointer = PointerInput.NewPointer();
            var origin = wheel.TranslatePoint(new Point(0, 0), window)!.Value;
            Point InWindow(Point local) => new(origin.X + local.X, origin.Y + local.Y);

            PointerInput.Press(wheel, pointer, InWindow(pressAt), window);
            foreach (var move in moves)
                PointerInput.Move(wheel, pointer, InWindow(move.At), window, move.Modifiers);

            return wheel.Color.HsvSaturation;
        }

        // Presses at the point and moves to each offset on the right of it. Gives the value after each move.
        private static List<double> DragTo(Window window, Point press, Func<double> value, RawInputModifiers modifiers, params double[] offsets)
        {
            var values = new List<double>();
            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            foreach (var offset in offsets)
            {
                window.MouseMove(new Point(press.X + offset, press.Y), modifiers);
                Dispatcher.UIThread.RunJobs();
                values.Add(value());
            }

            window.MouseUp(new Point(press.X + offsets[^1], press.Y), MouseButton.Left);
            return values;
        }

        // A slider from 0 to 1 on a track of 300.
        private static List<double> SliderValuesWith(RawInputModifiers modifiers, params double[] offsets)
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0, Width = 300, Height = 30, IsEditable = false };
            var window = TestWindow.ShowWithoutClips(slider, 1500, 400);
            var press = slider.TranslatePoint(new Point(150, 15), window)!.Value;

            return DragTo(window, press, () => slider.Value, modifiers, offsets);
        }

        private static List<double> DragValueValuesWith(DragValue drag, RawInputModifiers modifiers, params double[] offsets)
        {
            drag.Width = 300;
            drag.Height = 30;
            var window = TestWindow.ShowWithoutClips(drag, 1500, 400);
            var border = drag.GetVisualDescendants().OfType<Border>().First(b => b.Name == "borderValueDisplay");
            var press = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

            return DragTo(window, press, () => drag.Value, modifiers, offsets);
        }

        private static double DragValueGainWith(RawInputModifiers modifiers) =>
            DragValueValuesWith(new DragValue { Value = 0 }, modifiers, 10, 20)[^1];

        private static void AssertOnMultiplesOf(double step, IEnumerable<double> values)
        {
            foreach (var value in values)
                Assert.Equal(Math.Round(value / step) * step, value, 9);
        }

        [AvaloniaFact]
        public void Drag_AWheelWithShift_MovesTheIndicatorByAFractionOfTheMouse()
        {
            var press = new Point(130, 100);
            var to = new Point(170, 100);
            var start = SaturationAfter(press);

            var normal = SaturationAfter(press, (to, KeyModifiers.None)) - start;
            var fine = SaturationAfter(press, (to, KeyModifiers.Shift)) - start;

            Assert.True(normal > 0.3);
            Assert.InRange(fine / normal, FineFactor * 0.9, FineFactor * 1.1);
        }

        [AvaloniaFact]
        public void Drag_AWheelWhenShiftIsLetGo_DoesNotJump()
        {
            var (wheel, window, _) = ColorWheelHost.Show();
            var pointer = PointerInput.NewPointer();
            var origin = wheel.TranslatePoint(new Point(0, 0), window)!.Value;
            Point InWindow(double x, double y) => new(origin.X + x, origin.Y + y);

            PointerInput.Press(wheel, pointer, InWindow(130, 100), window);
            var start = wheel.Color.HsvSaturation;
            PointerInput.Move(wheel, pointer, InWindow(170, 100), window, KeyModifiers.Shift);
            var slowed = wheel.Color.HsvSaturation;
            var radius = (wheel.Height - 12) / 2;
            Assert.InRange(slowed - start, 0, 40 * FineFactor / radius + 0.001);

            // Shift is let go and the mouse has not moved: the indicator stays where it is.
            PointerInput.Move(wheel, pointer, InWindow(170, 100), window);
            Assert.Equal(slowed, wheel.Color.HsvSaturation, 9);

            // And it follows the mouse at full speed again.
            PointerInput.Move(wheel, pointer, InWindow(180, 100), window);
            Assert.Equal(slowed + 10 / radius, wheel.Color.HsvSaturation, 3);
        }

        [AvaloniaFact]
        public void Drag_ASliderWithShift_MovesByAFractionOfTheMouse()
        {
            var normal = SliderValuesWith(RawInputModifiers.None, 10, 20)[^1];
            var fine = SliderValuesWith(RawInputModifiers.Shift, 10, 20)[^1];

            // The thumb moves as far as the cursor: 20 pixels of a track of 300.
            Assert.InRange(normal, 0.05, 0.1);
            Assert.InRange(fine / normal, FineFactor * 0.99, FineFactor * 1.01);
        }

        [AvaloniaFact]
        public void Drag_ASliderWithCtrl_LandsOnATenthOfTheRange()
        {
            // 20 pixels of a track of 300 is 0.067: Ctrl shows 0.1.
            var values = SliderValuesWith(RawInputModifiers.Control, 10, 20, 50);

            AssertOnMultiplesOf(0.1, values);
            Assert.Equal(0.1, values[1], 9);
            Assert.Equal(0.2, values[2], 9);
        }

        [AvaloniaFact]
        public void Drag_ASliderWithCtrlInSmallMoves_ReachesTheNextStep()
        {
            // Moves of 1 pixel are 0.0033 each: together they reach the step of 0.1.
            var offsets = Enumerable.Range(1, 30).Select(i => (double)i).ToArray();
            var values = SliderValuesWith(RawInputModifiers.Control, offsets);

            AssertOnMultiplesOf(0.1, values);
            Assert.Equal(0.1, values[^1], 9);
        }

        [AvaloniaFact]
        public void Drag_ADragValueWithShift_MovesByAFractionOfTheMouse()
        {
            var normal = DragValueGainWith(RawInputModifiers.None);
            var fine = DragValueGainWith(RawInputModifiers.Shift);

            // One pixel of mouse move is one LargeChange.
            Assert.Equal(20 * DragValue.DefaultLargeChange, normal, 6);
            Assert.InRange(fine / normal, FineFactor * 0.99, FineFactor * 1.01);
        }

        [AvaloniaFact]
        public void Drag_ADecimalDragValueWithCtrl_LandsOnWholeNumbers()
        {
            // 0.07 per pixel: 20 pixels is 1.4, 40 pixels is 2.8.
            var values = DragValueValuesWith(new DragValue { Value = 0, LargeChange = 0.07 }, RawInputModifiers.Control, 20, 40);

            AssertOnMultiplesOf(1, values);
            Assert.Equal(1, values[0], 9);
            Assert.Equal(3, values[1], 9);
        }

        [AvaloniaFact]
        public void Drag_AnIntegerDragValueWithCtrl_LandsOnMultiplesOfTen()
        {
            // 1 per pixel: 14 pixels is 14, 26 pixels is 26.
            var drag = new DragValue { Value = 0, LargeChange = 1, IsInteger = true };
            var values = DragValueValuesWith(drag, RawInputModifiers.Control, 14, 26);

            AssertOnMultiplesOf(10, values);
            Assert.Equal(10, values[0], 9);
            Assert.Equal(30, values[1], 9);
        }

        [AvaloniaFact]
        public void Drag_ADragValueWithCtrlInSmallMoves_ReachesTheNextStep()
        {
            // Moves of 1 pixel are 0.1 each: together they reach the step of 1.
            var offsets = Enumerable.Range(1, 8).Select(i => (double)i).ToArray();
            var values = DragValueValuesWith(new DragValue { Value = 0, LargeChange = 0.1 }, RawInputModifiers.Control, offsets);

            AssertOnMultiplesOf(1, values);
            Assert.Equal(0, values[0], 9);
            Assert.Equal(1, values[^1], 9);
        }

        [AvaloniaFact]
        public void Drag_ADragValueWhenCtrlIsLetGo_GoesOnFromTheMovesOfTheDrag()
        {
            var drag = new DragValue { Value = 0, LargeChange = 0.07, Width = 300, Height = 30 };
            var window = TestWindow.ShowWithoutClips(drag, 1500, 400);
            var border = drag.GetVisualDescendants().OfType<Border>().First(b => b.Name == "borderValueDisplay");
            var press = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(new Point(press.X + 20, press.Y), RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, drag.Value, 9);

            // Ctrl is let go and the mouse has not moved: the value is the sum of the moves, 1.4.
            window.MouseMove(new Point(press.X + 20, press.Y));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1.4, drag.Value, 6);

            window.MouseUp(new Point(press.X + 20, press.Y), MouseButton.Left);
        }

        [AvaloniaFact]
        public void Drag_AnIntegerDragValueWithShift_ChangesNothingComparedToNoKey()
        {
            var normal = DragValueValuesWith(new DragValue { Value = 0, LargeChange = 1, IsInteger = true }, RawInputModifiers.None, 10, 20);
            var shift = DragValueValuesWith(new DragValue { Value = 0, LargeChange = 1, IsInteger = true }, RawInputModifiers.Shift, 10, 20);

            Assert.Equal(normal, shift);
            Assert.Equal(20, shift[^1], 6);
        }
    }
}
