// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Interaction;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The drag of a DragValue, a SliderCMiX and a ColorPickerWheel through DragGesture: a click, a drag and a cancel.
    public class DragGestureTests
    {
        private sealed class Scene : IDisposable
        {
            private readonly Func<object?, IValueDrag?>? _saved = InteractionHost.BeginDragHandler;
            private readonly CursorSpy _cursor = new();

            public Window Window { get; }
            public Point Press { get; }

            // The press is at the center of the part of the control that takes the drag.
            public Scene(Control control, string areaName)
            {
                InteractionHost.BeginDragHandler = null;
                Window = TestWindow.ShowWithoutClips(control, 400, 200);
                var border = Parts.Find<Border>(control, areaName);
                Press = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), Window)!.Value;
            }

            public void Down()
            {
                Window.MouseMove(Press);
                Window.MouseDown(Press, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void MoveTo(double x)
            {
                Window.MouseMove(new Point(Press.X + x, Press.Y));
                Dispatcher.UIThread.RunJobs();
            }

            public void Up(double x)
            {
                Window.MouseUp(new Point(Press.X + x, Press.Y), MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void RightClick(double x)
            {
                Window.MouseDown(new Point(Press.X + x, Press.Y), MouseButton.Right);
                Window.MouseUp(new Point(Press.X + x, Press.Y), MouseButton.Right);
                Dispatcher.UIThread.RunJobs();
            }

            public void Dispose()
            {
                InteractionHost.BeginDragHandler = _saved;
                _cursor.Dispose();
            }
        }

        private static DragValue NewDragValue() => new() { Width = 300, Height = 30, Minimum = -10, Maximum = 10, Value = 0, LargeChange = 0.01 };

        private static SliderCMiX NewSlider() => new() { Width = 300, Height = 30, Minimum = 0, Maximum = 1, Value = 0.5 };

        [AvaloniaFact]
        public void Release_WithoutAMove_StartsTheEdit()
        {
            var drag = NewDragValue();
            using var scene = new Scene(drag, "borderValueDisplay");

            scene.Down();
            scene.Up(0);

            Assert.True(drag.IsEditing);
            Assert.Equal(0, drag.Value);
            Assert.DoesNotContain(":pressed", drag.Classes);
        }

        [AvaloniaFact]
        public void Release_WithoutAMoveOnASlider_StartsTheEdit()
        {
            var slider = NewSlider();
            using var scene = new Scene(slider, "sliderBorder");

            scene.Down();
            scene.Up(0);

            Assert.True(slider.IsEditing);
            Assert.Equal(0.5, slider.Value);
            Assert.DoesNotContain(":pressed", slider.Classes);
        }

        [AvaloniaFact]
        public void Drag_PastTheThreshold_ChangesTheValueByTheWholeMove()
        {
            var drag = NewDragValue();
            using var scene = new Scene(drag, "borderValueDisplay");
            var scaling = TopLevel.GetTopLevel(drag)?.RenderScaling ?? 1;

            scene.Down();
            scene.MoveTo(10);
            scene.MoveTo(30);
            scene.Up(30);

            Assert.Equal(30 * scaling * 0.01, drag.Value, 9);
            Assert.False(drag.IsEditing);
        }

        [AvaloniaFact]
        public void RightPress_DuringADrag_PutsBackTheStartValueWithoutAnUndoHost()
        {
            var drag = NewDragValue();
            using var scene = new Scene(drag, "borderValueDisplay");

            scene.Down();
            scene.MoveTo(20);
            scene.MoveTo(40);
            Assert.NotEqual(0, drag.Value);

            scene.RightClick(40);
            scene.MoveTo(60);
            scene.Up(60);

            Assert.Equal(0, drag.Value);
            Assert.DoesNotContain(":pressed", drag.Classes);
            Assert.False(drag.IsEditing);
        }

        [AvaloniaFact]
        public void RightPress_DuringASliderDrag_PutsBackTheStartValueWithoutAnUndoHost()
        {
            var slider = NewSlider();
            using var scene = new Scene(slider, "sliderBorder");

            scene.Down();
            scene.MoveTo(20);
            scene.MoveTo(40);
            Assert.NotEqual(0.5, slider.Value);

            scene.RightClick(40);
            scene.MoveTo(60);
            scene.Up(60);

            Assert.Equal(0.5, slider.Value);
            Assert.DoesNotContain(":pressed", slider.Classes);
            Assert.False(slider.IsEditing);
        }

        [AvaloniaFact]
        public void RightPress_DuringAWheelDrag_PutsBackTheColorOfThePressWithoutAnUndoHost()
        {
            var saved = InteractionHost.BeginDragHandler;
            InteractionHost.BeginDragHandler = null;
            using var cursor = new CursorSpy();
            try
            {
                var (wheel, window, _) = ColorWheelHost.Show();
                var press = wheel.TranslatePoint(new Point(150, 100), window)!.Value;

                window.MouseMove(press);
                window.MouseDown(press, MouseButton.Left);
                window.MouseMove(new Point(press.X - 40, press.Y + 20));
                window.MouseMove(new Point(press.X - 80, press.Y + 40));
                Dispatcher.UIThread.RunJobs();
                Assert.NotEqual(global::Avalonia.Media.Colors.Red, wheel.SelectedColor);

                window.MouseDown(new Point(press.X - 80, press.Y + 40), MouseButton.Right);
                window.MouseUp(new Point(press.X - 80, press.Y + 40), MouseButton.Right);
                window.MouseMove(new Point(press.X - 100, press.Y));
                window.MouseUp(new Point(press.X - 100, press.Y), MouseButton.Left);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(global::Avalonia.Media.Colors.Red, wheel.SelectedColor);
                Assert.DoesNotContain(":dragging", wheel.Classes);
            }
            finally
            {
                InteractionHost.BeginDragHandler = saved;
            }
        }
    }
}
