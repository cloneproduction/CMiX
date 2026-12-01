// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Number;
using CMiX.UI.Interaction;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests
{
    // The drag of a DragValue, a SliderCMiX, a ColorPickerWheel and an EditorRamp through DragGesture: a click, a drag and a cancel.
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

        // The window has room around the editor, so the mouse goes far past the ends of the handles.
        private static (EditorRamp Editor, Window Window, Canvas Handles) ShowRamp()
        {
            var editor = new EditorRamp { Stops = Ramp.Default(), ResetCommand = new RelayCommand(() => { }) };
            var window = TestWindow.Show(new Border { Padding = new Thickness(100), Child = editor }, 540, 400);
            TestWindow.Render();
            return (editor, window, Parts.Find<Canvas>(editor, "PART_Handles"));
        }

        // The point over the handles where the center of a handle at that position is.
        private static Point OnHandles(Window window, Canvas handles, double position)
        {
            var size = handles.Children[0].Bounds.Width;
            return handles.TranslatePoint(new Point(size / 2 + (handles.Bounds.Width - size) * position, handles.Bounds.Height * 0.75), window)!.Value;
        }

        [AvaloniaFact]
        public void RightPress_DuringARampStopDrag_PutsBackTheStartPositionWithoutAnUndoHost()
        {
            var saved = InteractionHost.BeginDragHandler;
            InteractionHost.BeginDragHandler = null;
            using var cursor = new CursorSpy();
            try
            {
                var (editor, window, handles) = ShowRamp();
                var press = OnHandles(window, handles, 1);

                window.MouseMove(press);
                window.MouseDown(press, MouseButton.Left);
                window.MouseMove(OnHandles(window, handles, 0.75));
                window.MouseMove(OnHandles(window, handles, 0.5));
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(0.5f, editor.Stops!.Active.Position, 2);

                var at = OnHandles(window, handles, 0.5);
                window.MouseDown(at, MouseButton.Right);
                window.MouseUp(at, MouseButton.Right);
                window.MouseMove(OnHandles(window, handles, 0.25));
                window.MouseUp(OnHandles(window, handles, 0.25), MouseButton.Left);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(new[] { 0f, 1f }, editor.Stops!.Stops.Select(stop => stop.Position).ToArray());
                Assert.Equal(1, editor.Stops.ActiveIndex);
            }
            finally
            {
                InteractionHost.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void Drag_FarPastTheStartOfTheRampAndBack_MovesTheStopAtOnce()
        {
            using var cursor = new CursorSpy();
            var (editor, window, handles) = ShowRamp();
            var press = OnHandles(window, handles, 1);
            var start = OnHandles(window, handles, 0);
            var size = handles.Children[0].Bounds.Width;
            var width = handles.Bounds.Width - size;

            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            window.MouseMove(new Point(start.X - 80, press.Y));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0f, editor.Stops!.Active.Position);

            window.MouseMove(new Point(start.X - 70, press.Y));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(10 / width, editor.Stops!.Active.Position, 3);

            window.MouseUp(new Point(start.X - 70, press.Y), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
    }
}
