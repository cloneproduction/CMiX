using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Drag;
using CMiX.UI.Tests.Support;
using CMiX.UI.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.Drag
{
    // A drag goes on when the cursor reaches the edge of the window: the cursor is placed near the opposite edge,
    // and the control sees one continuous movement, like the continuous grab of Blender.
    // Most tests use a screen as big as the window, so the edges of the two are the same.
    public class DragCursorWrapTests
    {
        private const double FineFactor = DragStepRules.FineFactor;

        // The mouse move of a wheel test. With Shift the indicator moves 85 pixels: it stays inside the disc of radius 94,
        // and the cursor wraps at least twice on a screen of 400.
        private const int Travel = 850;

        private static PixelRect ScreenOf(Window window)
        {
            var topLeft = window.PointToScreen(new Point(0, 0));
            return new PixelRect(topLeft.X, topLeft.Y, 400, 400);
        }

        // A wheel pressed at one pixel from its center. With Shift, the indicator is at (1 + FineFactor * moved) / radius.
        private static (ColorPickerWheel Wheel, FakeMouse Mouse, CursorSpy Spy, FakeScreen Screen) WheelDrag()
        {
            var spy = new CursorSpy();
            var (wheel, window, _) = ColorWheelHost.Show();
            var bounds = ScreenOf(window);
            var screen = new FakeScreen(bounds);
            var pointer = PointerInput.NewPointer();
            var origin = wheel.TranslatePoint(new Point(0, 0), window)!.Value;
            var press = new Point(origin.X + 101, origin.Y + 100);

            PointerInput.Press(wheel, pointer, press, window);

            var cursor = window.PointToScreen(press);
            return (wheel, new FakeMouse(window, wheel, pointer, spy, bounds, cursor), spy, screen);
        }

        private static double Radius(ColorPickerWheel wheel) => (wheel.Height - 12) / 2;

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(5)]
        public void Drag_AWheelWithShiftPastTheRightEdge_KeepsMoving(int staleMoves)
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;
            mouse.StaleMoves = staleMoves;

            for (var i = 0; i < Travel / 20; i++)
                mouse.Move(20, 0);

            Assert.True(mouse.Placements >= 2, "placements: " + mouse.Placements);
            var expected = (1 + FineFactor * mouse.MovedX) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, expected - 0.01, expected + 0.01);
            Assert.InRange(wheel.Color.HsvSaturation, 0.5, 1.0);
        }

        // A fast mouse moves far in one event, so the first move after a placement is far from the new place.
        [AvaloniaTheory]
        [InlineData(90, 0, true)]
        [InlineData(90, 3, true)]
        [InlineData(90, 0, false)]
        [InlineData(150, 2, false)]
        public void Drag_AFastWheelWithShiftAtTheEdge_DoesNotStutter(int step, int staleMoves, bool reportsPlacement)
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;
            mouse.StaleMoves = staleMoves;
            mouse.ReportsPlacement = reportsPlacement;
            var last = wheel.Color.HsvSaturation;
            var biggest = 0.0;

            for (var i = 0; i < Travel / step; i++)
            {
                mouse.Move(step, 0);
                biggest = Math.Max(biggest, Math.Abs(wheel.Color.HsvSaturation - last));
                last = wheel.Color.HsvSaturation;
            }

            Assert.True(mouse.Placements >= 2, "placements: " + mouse.Placements);
            // One event moves the indicator by step * FineFactor / radius at most, and nothing else.
            Assert.True(biggest <= step * FineFactor / Radius(wheel) + 0.001, "biggest step: " + biggest);
            var expected = (1 + FineFactor * mouse.MovedX) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, expected - 0.01, expected + 0.01);
        }

        [AvaloniaFact]
        public void Drag_AWheelWithShiftPastTheLeftEdge_KeepsMoving()
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;

            for (var i = 0; i < Travel / 20; i++)
                mouse.Move(-20, 0);

            Assert.True(mouse.Placements >= 2, "placements: " + mouse.Placements);
            // The indicator went through the center and out on the other side.
            var expected = Math.Abs(1 + FineFactor * mouse.MovedX) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, expected - 0.01, expected + 0.01);
            Assert.InRange(wheel.Color.HsvHue, 179, 181);
        }

        [AvaloniaFact]
        public void Drag_AWheelWithShiftPastTheTopAndTheBottomEdges_KeepsMoving()
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;

            for (var i = 0; i < Travel / 20; i++)
                mouse.Move(0, 20);

            Assert.True(mouse.Placements >= 2, "placements: " + mouse.Placements);
            var expected = Math.Sqrt(1 + Math.Pow(FineFactor * mouse.MovedY, 2)) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, expected - 0.01, expected + 0.01);

            for (var i = 0; i < Travel / 20; i++)
                mouse.Move(0, -20);

            Assert.True(mouse.Placements >= 4, "placements: " + mouse.Placements);
            var back = Math.Sqrt(1 + Math.Pow(FineFactor * mouse.MovedY, 2)) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, back - 0.01, back + 0.01);
        }

        [AvaloniaFact]
        public void Drag_AWheelWithShiftOnBothAxes_KeepsMoving()
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;
            mouse.StaleMoves = 2;

            // A move of (17, 11) is 20 pixels long.
            for (var i = 0; i < Travel / 20; i++)
                mouse.Move(17, 11);

            Assert.True(mouse.Placements >= 2, "placements: " + mouse.Placements);
            var expected = Math.Sqrt(Math.Pow(1 + FineFactor * mouse.MovedX, 2) + Math.Pow(FineFactor * mouse.MovedY, 2)) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, expected - 0.01, expected + 0.01);
        }

        // Two screens side by side. A fast move can land on the second screen before the cursor is placed back.
        [AvaloniaTheory]
        [InlineData(90)]
        [InlineData(150)]
        public void Drag_AFastWheelWithShiftNextToAnotherScreen_StaysOnTheScreenOfTheDrag(int step)
        {
            var spy = new CursorSpy();
            var (wheel, window, _) = ColorWheelHost.Show();
            var first = ScreenOf(window);
            var second = new PixelRect(first.Right, first.Y, first.Width, first.Height);
            using var keepSpy = spy;
            using var screen = new FakeScreen(first);
            CursorWin32.ScreenBoundsAt = (_, point) => first.Contains(point) ? first : second;

            var pointer = PointerInput.NewPointer();
            var origin = wheel.TranslatePoint(new Point(0, 0), window)!.Value;
            var press = new Point(origin.X + 101, origin.Y + 100);
            PointerInput.Press(wheel, pointer, press, window);

            var both = new PixelRect(first.X, first.Y, first.Width * 2, first.Height);
            var mouse = new FakeMouse(window, wheel, pointer, spy, both, window.PointToScreen(press)) { ReportsPlacement = false };

            for (var i = 0; i < 300; i++)
            {
                mouse.Move(step, 0);
                Assert.True(first.Contains(mouse.Cursor), "the cursor left the screen of the drag: " + mouse.Cursor);
            }

            Assert.True(mouse.Placements >= 8, "placements: " + mouse.Placements);
        }

        // The window is a small part of the screen, as the Studio docked on the right edge. The cursor must not go over
        // another window, where the release can go to that window.
        [AvaloniaTheory]
        [InlineData(20, 0)]
        [InlineData(-20, 0)]
        [InlineData(0, 20)]
        [InlineData(0, -20)]
        [InlineData(90, 13)]
        public void Position_AWheelInAWindowSmallerThanTheScreen_KeepsTheCursorOverTheWindow(int dx, int dy)
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;
            var window = ScreenOf((Window)TopLevel.GetTopLevel(wheel)!);
            var bigScreen = new PixelRect(window.X - 800, window.Y - 300, 2000, 1200);
            CursorWin32.ScreenBoundsAt = (_, _) => bigScreen;
            var big = new FakeMouse((Window)TopLevel.GetTopLevel(wheel)!, wheel, mouse.Pointer, spy, bigScreen, mouse.Cursor) { StaleMoves = 2 };

            for (var i = 0; i < Travel / Math.Max(Math.Abs(dx), Math.Abs(dy)); i++)
            {
                big.Move(dx, dy);
                Assert.True(window.Contains(big.Cursor), "the cursor left the window: " + big.Cursor);
            }

            Assert.True(big.Placements >= 2, "placements: " + big.Placements);
            var expected = Math.Sqrt(Math.Pow(1 + FineFactor * big.MovedX, 2) + Math.Pow(FineFactor * big.MovedY, 2)) / Radius(wheel);
            Assert.InRange(wheel.Color.HsvSaturation, expected - 0.01, expected + 0.01);
        }

        [AvaloniaFact]
        public void Drag_FarFromTheEdges_LeavesTheCursorInPlace()
        {
            var (_, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;

            for (var i = 0; i < 5; i++)
                mouse.Move(10, 10);

            Assert.Equal(0, mouse.Placements);
        }

        [AvaloniaFact]
        public void Drag_WithoutKnownScreens_LeavesTheCursorInPlace()
        {
            var (_, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;
            CursorWin32.ScreenBoundsAt = (_, _) => null;

            for (var i = 0; i < 100; i++)
                mouse.Move(20, 0);

            Assert.Equal(0, mouse.Placements);
        }

        [AvaloniaFact]
        public void Drag_WhenThePlacementDoesNotWork_DoesNotJump()
        {
            var (wheel, mouse, spy, screen) = WheelDrag();
            using var keepSpy = spy;
            using var keepScreen = screen;
            mouse.HonorsPlacement = false;

            for (var i = 0; i < 60; i++)
                mouse.Move(20, 0);
            var atTheEdge = wheel.Color.HsvSaturation;

            // The cursor stays on the edge and the mouse keeps sending moves from there.
            for (var i = 0; i < 40; i++)
                mouse.Move(5, 0);

            Assert.InRange(wheel.Color.HsvSaturation, atTheEdge - 0.02, atTheEdge + 0.02);
        }

        [AvaloniaFact]
        public void Drag_ASliderWithShiftPastTheRightEdge_KeepsMoving()
        {
            using var spy = new CursorSpy();
            // The track is wider than the screen, so the move of 4000 pixels stays inside it with Shift.
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.1, Width = 1500, Height = 30, IsEditable = false };
            var window = TestWindow.ShowWithoutClips(slider, 1600, 400);
            var bounds = ScreenOf(window);
            using var screen = new FakeScreen(bounds);
            var real = PointerInput.WatchPressedPointer(slider);
            var center = slider.TranslatePoint(new Point(150, 15), window)!.Value;

            window.MouseMove(center);
            window.MouseDown(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            var mouse = new FakeMouse(window, slider, real()!, spy, bounds, window.PointToScreen(center)) { StaleMoves = 2 };

            // The first move after the press only starts the drag.
            mouse.Move(2, 0);
            var placementsBefore = mouse.Placements;
            var movedBefore = mouse.MovedX;
            for (var i = 0; i < 200; i++)
                mouse.Move(20, 0);

            Assert.True(mouse.Placements - placementsBefore >= 8, "placements: " + (mouse.Placements - placementsBefore));
            var track = slider.GetVisualDescendants().OfType<Border>().First(b => b.Name == "sliderBorder").Bounds.Width;
            var expected = 0.1 + FineFactor * (mouse.MovedX - movedBefore + 2) / track;
            Assert.InRange(slider.Value, expected - 0.01, expected + 0.01);
        }

        [AvaloniaTheory]
        [InlineData(20)]
        [InlineData(90)]
        public void Drag_ADragValueWithShiftPastTheRightEdge_KeepsMoving(int step)
        {
            using var spy = new CursorSpy();
            var drag = new DragValue { Width = 300, Height = 30, Value = 0 };
            var window = TestWindow.ShowWithoutClips(drag, 400, 400);
            var bounds = ScreenOf(window);
            using var screen = new FakeScreen(bounds);
            var border = drag.GetVisualDescendants().OfType<Border>().First(b => b.Name == "borderValueDisplay");
            var real = PointerInput.WatchPressedPointer(border);
            var center = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

            window.MouseMove(center);
            window.MouseDown(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            var mouse = new FakeMouse(window, border, real()!, spy, bounds, window.PointToScreen(center)) { ReportsPlacement = false };

            // The first moves only pass the click threshold.
            mouse.Move(10, 0);
            var movedBefore = mouse.MovedX;
            for (var i = 0; i < 300; i++)
                mouse.Move(step, 0);

            Assert.True(mouse.Placements >= 8, "placements: " + mouse.Placements);
            var expected = (mouse.MovedX - movedBefore) * drag.LargeChange * FineFactor;
            Assert.InRange(drag.Value, expected * 0.98, expected * 1.02);
        }

        // The cursor of a drag in the popup wraps at the edges of the window that shows the control. For a popup with
        // its own window, that is the popup: the popup holds the mouse, and over the window that opened it the drag can
        // lose the mouse. The headless platform shows a popup in the window itself, so this cannot check a popup with
        // its own window: it checks that the bounds come from the top level of the control itself.
        [AvaloniaFact]
        public void WindowBoundsAt_ControlsInThePopup_IsTheClientAreaOfTheirOwnTopLevel()
        {
            var (_, _, _, popup) = SelectorColorHost.ShowOpen(300, 1000, 600);

            foreach (var control in new Control[]
                     {
                         popup.Child!.GetVisualDescendants().OfType<SliderCMiX>().First(),
                         popup.Child!.GetVisualDescendants().OfType<ColorPickerWheel>().Single()
                     })
            {
                var topLevel = TopLevel.GetTopLevel(control)!;
                var topLeft = topLevel.PointToScreen(new Point(0, 0));
                var size = topLevel.ClientSize;

                Assert.Equal(new PixelRect(topLeft.X, topLeft.Y, (int)size.Width, (int)size.Height), CursorWin32.WindowBoundsAt(control));
            }
        }
    }
}
