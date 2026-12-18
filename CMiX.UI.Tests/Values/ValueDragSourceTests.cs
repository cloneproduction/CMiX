using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values
{
    // The value editors open one drag per gesture, through the ValueDragSource.
    public class ValueDragSourceTests
    {
        private sealed class Counter
        {
            public int Begun;
            public int Ended;
            public object? LastValue;
        }

        private sealed class CountingScope : IValueDrag
        {
            private readonly Counter _counter;
            private bool _ended;

            public CountingScope(Counter counter) => _counter = counter;

            // Like the real drag handle, a second dispose of the same handle ends nothing.
            public void Dispose()
            {
                if (_ended)
                    return;

                _ended = true;
                _counter.Ended++;
            }

            public void Cancel() => Dispose();
        }

        private static Counter Install()
        {
            var counter = new Counter();
            ValueDragSource.BeginDragHandler = value =>
            {
                counter.Begun++;
                counter.LastValue = value;
                return new CountingScope(counter);
            };
            return counter;
        }

        private static void Press(Window window, Control target) =>
            PointerInput.Click(window, target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value);

        // Presses a DragValue with this DataContext and gives the counter of the handler.
        private static Counter PressWith(object? dataContext)
        {
            var saved = ValueDragSource.BeginDragHandler;
            try
            {
                var counter = Install();
                var drag = new DragValue { Minimum = 0, Maximum = 10 };
                if (dataContext is not null)
                    drag.DataContext = dataContext;
                var window = TestWindow.ShowWithoutClips(drag, 300, 100);
                var border = drag.GetVisualDescendants().OfType<Border>()
                    .Single(b => b.Name == "borderValueDisplay" && b.TemplatedParent == drag);

                Press(window, border);

                return counter;
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void Drag_WithoutAHandler_OpensNoScope()
        {
            var saved = ValueDragSource.BeginDragHandler;
            try
            {
                ValueDragSource.BeginDragHandler = null;

                Assert.Null(ValueDragSource.BeginDrag(null));
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void DragValue_Drag_OpensOneScopeAndEndsItOnRelease()
        {
            var saved = ValueDragSource.BeginDragHandler;
            try
            {
                var counter = Install();
                var drag = new DragValue { Minimum = 0, Maximum = 10 };
                var window = TestWindow.ShowWithoutClips(drag, 300, 100);
                var border = drag.GetVisualDescendants().OfType<Border>()
                    .Single(b => b.Name == "borderValueDisplay" && b.TemplatedParent == drag);

                Press(window, border);

                Assert.Equal(1, counter.Begun);
                Assert.Equal(1, counter.Ended);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void SliderCMiX_Drag_OpensOneScopeAndEndsItOnRelease()
        {
            var saved = ValueDragSource.BeginDragHandler;
            try
            {
                var counter = Install();
                var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Width = 200, Height = 20 };
                var window = TestWindow.ShowWithoutClips(slider, 300, 100);

                Press(window, slider);

                Assert.Equal(1, counter.Begun);
                Assert.Equal(1, counter.Ended);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        // Presses the editor with the headless mouse and keeps the button down.
        private static void Hold(Window window, Control target)
        {
            var at = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
            window.MouseMove(at);
            window.MouseDown(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Drag_WhenTheDragValueLeavesTheTree_EndsTheDrag()
        {
            var saved = ValueDragSource.BeginDragHandler;
            try
            {
                var counter = Install();
                var drag = new DragValue { Minimum = 0, Maximum = 10 };
                var panel = new StackPanel { Children = { drag } };
                var window = TestWindow.ShowWithoutClips(panel, 300, 100);
                var border = drag.GetVisualDescendants().OfType<Border>()
                    .Single(b => b.Name == "borderValueDisplay" && b.TemplatedParent == drag);

                Hold(window, border);
                Assert.Equal(1, counter.Begun);
                Assert.Equal(0, counter.Ended);

                panel.Children.Remove(drag);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, counter.Ended);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void Drag_WhenTheSliderLeavesTheTree_EndsTheDrag()
        {
            var saved = ValueDragSource.BeginDragHandler;
            try
            {
                var counter = Install();
                var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Width = 200, Height = 20 };
                var panel = new StackPanel { Children = { slider } };
                var window = TestWindow.ShowWithoutClips(panel, 300, 100);

                Hold(window, slider);
                Assert.Equal(1, counter.Begun);
                Assert.Equal(0, counter.Ended);

                panel.Children.Remove(slider);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, counter.Ended);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void Drag_OfAnEditor_HandsItsDataContextToTheHost()
        {
            var context = new object();

            var counter = PressWith(context);

            Assert.Same(context, counter.LastValue);
        }

        [AvaloniaFact]
        public void Drag_OfAnEditorWithoutDataContext_HandsNull()
        {
            var counter = PressWith(null);

            Assert.Null(counter.LastValue);
            Assert.Equal(1, counter.Begun);
        }
    }
}
