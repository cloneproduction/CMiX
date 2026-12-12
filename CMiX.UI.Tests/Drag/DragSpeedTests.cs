// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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
    // Shift slows a drag down by DragStepRules.FineFactor, and Ctrl speeds it up by DragStepRules.CoarseFactor.
    public class DragSpeedTests
    {
        private const double FineFactor = DragStepRules.FineFactor;
        private const double CoarseFactor = DragStepRules.CoarseFactor;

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

        // A drag of 20 pixels from the press point. The change stays inside the range also with Ctrl.
        private static void DragBy20(Window window, Point press, RawInputModifiers modifiers)
        {
            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(new Point(press.X + 10, press.Y), modifiers);
            window.MouseMove(new Point(press.X + 20, press.Y), modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        private static double SliderGainWith(RawInputModifiers modifiers)
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0, Width = 300, Height = 30, IsEditable = false };
            var window = TestWindow.ShowWithoutClips(slider, 1500, 400);
            var press = slider.TranslatePoint(new Point(150, 15), window)!.Value;

            DragBy20(window, press, modifiers);
            var value = slider.Value;
            window.MouseUp(new Point(press.X + 20, press.Y), MouseButton.Left);

            return value;
        }

        private static double DragValueGainWith(RawInputModifiers modifiers)
        {
            var drag = new DragValue { Value = 0, Width = 300, Height = 30 };
            var window = TestWindow.ShowWithoutClips(drag, 1500, 400);
            var border = drag.GetVisualDescendants().OfType<Border>().First(b => b.Name == "borderValueDisplay");
            var press = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

            DragBy20(window, press, modifiers);
            var value = drag.Value;
            window.MouseUp(new Point(press.X + 20, press.Y), MouseButton.Left);

            return value;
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
        public void Drag_ASliderWithShiftOrCtrl_ChangesTheSpeed()
        {
            var normal = SliderGainWith(RawInputModifiers.None);
            var fine = SliderGainWith(RawInputModifiers.Shift);
            var fast = SliderGainWith(RawInputModifiers.Control);

            // The thumb moves as far as the cursor: 20 pixels of a track of 300.
            Assert.InRange(normal, 0.05, 0.1);
            Assert.InRange(fine / normal, FineFactor * 0.99, FineFactor * 1.01);
            Assert.InRange(fast / normal, CoarseFactor * 0.99, CoarseFactor * 1.01);
        }

        [AvaloniaFact]
        public void Drag_ADragValueWithShiftOrCtrl_ChangesTheSpeed()
        {
            var normal = DragValueGainWith(RawInputModifiers.None);
            var fine = DragValueGainWith(RawInputModifiers.Shift);
            var fast = DragValueGainWith(RawInputModifiers.Control);

            // One pixel of mouse move is one LargeChange.
            Assert.Equal(20 * DragValue.DefaultLargeChange, normal, 6);
            Assert.InRange(fine / normal, FineFactor * 0.99, FineFactor * 1.01);
            Assert.InRange(fast / normal, CoarseFactor * 0.99, CoarseFactor * 1.01);
        }
    }
}
