// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Values
{
    // The drag of a DragValue, a SliderCMiX, a ColorPickerWheel and an EditorRamp through DragGesture: a click, a drag and a cancel.
    // With an undo host, a right press cancels the drag handle and opens no menu, and a release commits it.
    public class DragGestureTests
    {
        private sealed class Scene : IDisposable
        {
            private readonly Func<object?, IValueDrag?>? _saved = ValueDragSource.BeginDragHandler;
            private readonly CursorSpy _cursor = new();

            public Window Window { get; }
            public Point Press { get; }
            public IReadOnlyList<Point> Placed => _cursor.Placed;

            // The press is at the center of the part of the control that takes the drag.
            public Scene(Control control, string areaName)
            {
                ValueDragSource.BeginDragHandler = null;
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

            public void Escape()
            {
                Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                Dispatcher.UIThread.RunJobs();
            }

            public void Dispose()
            {
                ValueDragSource.BeginDragHandler = _saved;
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
        public void RightPress_WhileDragging_RestoresThePressValue()
        {
            var drag = NewDragValue();
            using var scene = new Scene(drag, "borderValueDisplay");
            var at = new Point(scene.Press.X + 40, scene.Press.Y);

            scene.Down();
            scene.Window.MouseMove(new Point(scene.Press.X + 20, scene.Press.Y), RawInputModifiers.LeftMouseButton);
            scene.Window.MouseMove(at, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.NotEqual(0, drag.Value);

            scene.Window.MouseDown(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            scene.Window.MouseUp(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            scene.Window.MouseMove(new Point(scene.Press.X + 60, scene.Press.Y), RawInputModifiers.LeftMouseButton);
            scene.Up(60);

            Assert.Equal(0, drag.Value);
            Assert.DoesNotContain(":pressed", drag.Classes);
            Assert.False(drag.IsEditing);
        }

        [AvaloniaFact]
        public void Escape_DuringADrag_RestoresThePressValue()
        {
            var drag = NewDragValue();
            using var scene = new Scene(drag, "borderValueDisplay");

            scene.Down();
            scene.MoveTo(20);
            scene.MoveTo(40);
            Assert.NotEqual(0, drag.Value);

            scene.Escape();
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
            var saved = ValueDragSource.BeginDragHandler;
            ValueDragSource.BeginDragHandler = null;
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
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        // The window has room around the editor, so the mouse goes far past the ends of the handles.
        private static (EditorRamp Editor, Window Window, Canvas Handles) ShowRamp()
        {
            var editor = new EditorRamp { Ramp = RampEdit.Default(), ResetCommand = new RelayCommand(() => { }) };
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
            var saved = ValueDragSource.BeginDragHandler;
            ValueDragSource.BeginDragHandler = null;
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
                Assert.Equal(0.5f, editor.Ramp!.Active.Position, 2);

                var at = OnHandles(window, handles, 0.5);
                window.MouseDown(at, MouseButton.Right);
                window.MouseUp(at, MouseButton.Right);
                window.MouseMove(OnHandles(window, handles, 0.25));
                window.MouseUp(OnHandles(window, handles, 0.25), MouseButton.Left);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(new[] { 0f, 1f }, editor.Ramp!.Stops.Select(stop => stop.Position).ToArray());
                Assert.Equal(1, editor.Ramp.ActiveIndex);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void Press_ARampStop_HidesTheCursorBeforeTheFirstMove()
        {
            using var cursor = new CursorSpy();
            var (_, window, handles) = ShowRamp();
            var press = OnHandles(window, handles, 1);

            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(StandardCursorType.None.ToString(), handles.Cursor?.ToString());

            window.MouseUp(press, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.NotEqual(StandardCursorType.None.ToString(), handles.Cursor?.ToString());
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
            Assert.Equal(0f, editor.Ramp!.Active.Position);

            window.MouseMove(new Point(start.X - 70, press.Y));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(10 / width, editor.Ramp!.Active.Position, 3);

            window.MouseUp(new Point(start.X - 70, press.Y), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        // An area that starts a drag with the cursor on a press and keeps the positions that it gets.
        private sealed class PositionArea : Border, IDragPositionTarget
        {
            public List<Point> Positions { get; } = new();
            public int Moves { get; private set; }

            protected override void OnPointerPressed(PointerPressedEventArgs e)
            {
                base.OnPointerPressed(e);
                DragGesture.StartWithCursor(this, this, this, e);
            }

            public void DragTo(Point position, KeyModifiers modifiers) => Positions.Add(position);

            public void DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers) => Moves++;

            public void Click()
            {
            }

            public void Restore()
            {
            }

            public Point CursorHome() => default;

            public void DragEnded()
            {
            }
        }

        [AvaloniaFact]
        public void StartWithCursor_ADrag_KeepsTheCursorShownAndGivesThePositions()
        {
            var area = new PositionArea { Name = "area", Width = 300, Height = 30, Background = global::Avalonia.Media.Brushes.Black };
            using var scene = new Scene(new Border { Child = area }, "area");
            var press = scene.Window.TranslatePoint(scene.Press, area)!.Value;

            scene.Down();
            Assert.Null(area.Cursor);
            scene.MoveTo(20);
            scene.MoveTo(40);
            Assert.Null(area.Cursor);
            scene.Up(40);

            Assert.Equal(new[] { new Point(press.X + 20, press.Y), new Point(press.X + 40, press.Y) }, area.Positions);
            Assert.Equal(0, area.Moves);
            Assert.Empty(scene.Placed);
        }

        // Like the real drag handle, Cancel puts back the value of the start, and a second end does nothing.
        private sealed class StartValueDrag : IValueDrag
        {
            private readonly NumberValue _model;
            private readonly double _start;
            private bool _ended;

            public StartValueDrag(NumberValue model)
            {
                _model = model;
                _start = model.Value;
            }

            public int Commits { get; private set; }
            public int Cancels { get; private set; }

            public void Dispose()
            {
                if (_ended)
                    return;

                _ended = true;
                Commits++;
            }

            public void Cancel()
            {
                if (_ended)
                    return;

                _ended = true;
                Cancels++;
                _model.Value = _start;
            }
        }

        // A control bound to a model, with an undo host that gives a StartValueDrag for each drag.
        private sealed class UndoScene : IDisposable
        {
            private readonly Func<object?, IValueDrag?>? _saved = ValueDragSource.BeginDragHandler;
            private readonly CursorSpy _cursor = new();

            public NumberValue Model { get; } = new(0.5);
            public StartValueDrag? Drag { get; private set; }
            public Window Window { get; private set; } = null!;
            public Point Last { get; private set; }
            public IReadOnlyList<Point> Placed => _cursor.Placed;

            public UndoScene()
            {
                ValueDragSource.BeginDragHandler = value =>
                {
                    Drag = new StartValueDrag((NumberValue)value!);
                    return Drag;
                };
            }

            public void Show(Control editor, Func<Control> pressedPart, AvaloniaProperty valueProperty)
            {
                editor.DataContext = Model;
                editor.Bind(valueProperty, new Binding(nameof(NumberValue.Value), BindingMode.TwoWay));
                Window = TestWindow.ShowWithoutClips(editor, 400, 200);
                var pressed = pressedPart();
                Last = pressed.TranslatePoint(new Point(pressed.Bounds.Width / 2, pressed.Bounds.Height / 2), Window)!.Value;
            }

            public void HoldAndMove()
            {
                Window.MouseMove(Last);
                Window.MouseDown(Last, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                for (var i = 0; i < 4; i++)
                    MoveBy(20);
            }

            public void MoveBy(double x)
            {
                Last = new Point(Last.X + x, Last.Y);
                Window.MouseMove(Last);
                Dispatcher.UIThread.RunJobs();
            }

            public void RightClick()
            {
                Window.MouseDown(Last, MouseButton.Right);
                Window.MouseUp(Last, MouseButton.Right);
                Dispatcher.UIThread.RunJobs();
            }

            public void Release()
            {
                Window.MouseUp(Last, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void Dispose()
            {
                ValueDragSource.BeginDragHandler = _saved;
                _cursor.Dispose();
            }
        }

        private static DragValue NewDragValueOfTheModel() => new() { Width = 300, Height = 30, Minimum = 0, Maximum = 10, IsReadOnly = false };

        private static SliderCMiX NewSliderOfTheModel() => new() { Width = 300, Height = 30, Minimum = 0, Maximum = 1, IsEditable = false };

        private static void ShowDragValue(UndoScene scene, DragValue drag)
        {
            drag.ResetCommand = scene.Model.ResetCommand;
            scene.Show(drag, () => Parts.Find<Border>(drag, "borderValueDisplay"), DragValue.ValueProperty);
        }

        [AvaloniaFact]
        public void DragValue_RightPressDuringADrag_PutsBackTheStartValueEndsTheDragAndOpensNoMenu()
        {
            using var scene = new UndoScene();
            var drag = NewDragValueOfTheModel();
            ShowDragValue(scene, drag);

            scene.HoldAndMove();
            Assert.NotEqual(0.5, drag.Value);
            scene.RightClick();
            scene.MoveBy(20);

            Assert.Equal(1, scene.Drag!.Cancels);
            Assert.Equal(0, scene.Drag.Commits);
            Assert.Equal(0.5, scene.Model.Value);
            Assert.Equal(0.5, drag.Value);
            Assert.DoesNotContain(":pressed", drag.Classes);
            Assert.NotEqual(true, drag.ContextMenu?.IsOpen);
            scene.Release();
            Assert.Equal(0.5, drag.Value);
        }

        [AvaloniaFact]
        public void DragValue_ReleaseAfterADrag_KeepsTheValue()
        {
            using var scene = new UndoScene();
            var drag = NewDragValueOfTheModel();
            ShowDragValue(scene, drag);

            scene.HoldAndMove();
            var dragged = drag.Value;
            scene.Release();

            Assert.NotEqual(0.5, dragged);
            Assert.Equal(1, scene.Drag!.Commits);
            Assert.Equal(0, scene.Drag.Cancels);
            Assert.Equal(dragged, scene.Model.Value);
        }

        [AvaloniaFact]
        public void DragValue_RightPressDuringADrag_PutsTheCursorBackOnceAsARelease()
        {
            using var scene = new UndoScene();
            var drag = NewDragValueOfTheModel();
            ShowDragValue(scene, drag);

            scene.HoldAndMove();
            scene.RightClick();
            scene.MoveBy(20);
            scene.Release();

            Assert.Single(scene.Placed);
        }

        [AvaloniaFact]
        public void SliderCMiX_RightPressDuringADrag_PutsBackTheStartValueEndsTheDragAndOpensNoMenu()
        {
            using var scene = new UndoScene();
            var slider = NewSliderOfTheModel();
            slider.ResetCommand = scene.Model.ResetCommand;
            scene.Show(slider, () => slider, RangeBase.ValueProperty);

            scene.HoldAndMove();
            Assert.NotEqual(0.5, slider.Value);
            scene.RightClick();
            scene.MoveBy(20);

            Assert.Equal(1, scene.Drag!.Cancels);
            Assert.Equal(0, scene.Drag.Commits);
            Assert.Equal(0.5, scene.Model.Value);
            Assert.Equal(0.5, slider.Value);
            Assert.DoesNotContain(":pressed", slider.Classes);
            Assert.NotEqual(true, slider.ContextMenu?.IsOpen);
            scene.Release();
            Assert.Equal(0.5, slider.Value);
        }

        [AvaloniaFact]
        public void SliderCMiX_RightPressDuringADrag_PutsTheCursorOnTheThumbAtTheStartValue()
        {
            using var scene = new UndoScene();
            var slider = NewSliderOfTheModel();
            scene.Show(slider, () => slider, RangeBase.ValueProperty);
            var track = Parts.Find<Border>(slider, "sliderBorder");
            var thumb = slider.PointToScreen(new Point(track.Bounds.Width * 0.5, track.Bounds.Height / 2));

            scene.HoldAndMove();
            scene.RightClick();
            scene.MoveBy(20);
            scene.Release();

            var placed = Assert.Single(scene.Placed);
            Assert.Equal(thumb.X, placed.X);
            Assert.Equal(thumb.Y, placed.Y);
        }

        [AvaloniaFact]
        public void SliderCMiX_ReleaseAfterADrag_KeepsTheValue()
        {
            using var scene = new UndoScene();
            var slider = NewSliderOfTheModel();
            scene.Show(slider, () => slider, RangeBase.ValueProperty);

            scene.HoldAndMove();
            var dragged = slider.Value;
            scene.Release();

            Assert.NotEqual(0.5, dragged);
            Assert.Equal(1, scene.Drag!.Commits);
            Assert.Equal(0, scene.Drag.Cancels);
            Assert.Equal(dragged, scene.Model.Value);
        }
    }
}
