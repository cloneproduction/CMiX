// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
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
    // A right press during the drag of a DragValue or a SliderCMiX cancels the drag and opens no menu. A release keeps the value.
    public class DragNumericTests
    {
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

        private sealed class Scene : IDisposable
        {
            private readonly Func<object?, IValueDrag?>? _saved = InteractionHost.BeginDragHandler;
            private readonly CursorSpy _cursor = new();

            public NumberValue Model { get; } = new(0.5);
            public StartValueDrag? Drag { get; private set; }
            public Window Window { get; private set; } = null!;
            public Point Last { get; private set; }
            public IReadOnlyList<Point> Placed => _cursor.Placed;

            public Scene()
            {
                InteractionHost.BeginDragHandler = value =>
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
                InteractionHost.BeginDragHandler = _saved;
                _cursor.Dispose();
            }
        }

        private static DragValue NewDragValue() => new() { Width = 300, Height = 30, Minimum = 0, Maximum = 10, IsReadOnly = false };

        private static SliderCMiX NewSlider() => new() { Width = 300, Height = 30, Minimum = 0, Maximum = 1, IsEditable = false };

        private static void ShowDragValue(Scene scene, DragValue drag)
        {
            drag.ResetCommand = scene.Model.ResetCommand;
            scene.Show(drag, () => Parts.Find<Border>(drag, "borderValueDisplay"), DragValue.ValueProperty);
        }

        [AvaloniaFact]
        public void DragValue_RightPressDuringADrag_PutsBackTheStartValueEndsTheDragAndOpensNoMenu()
        {
            using var scene = new Scene();
            var drag = NewDragValue();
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
            using var scene = new Scene();
            var drag = NewDragValue();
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
            using var scene = new Scene();
            var drag = NewDragValue();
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
            using var scene = new Scene();
            var slider = NewSlider();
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
            using var scene = new Scene();
            var slider = NewSlider();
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
            using var scene = new Scene();
            var slider = NewSlider();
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
