// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // Ctrl and the wheel step a DragValue once per wheel event. A plain wheel scrolls the panel around.
    public class DragValueWheelTests
    {
        private const int Precision = 9;

        private static DragValue Show(DragValue drag)
        {
            drag.Width = 200;
            TestWindow.Show(drag, 300, 100);
            return drag;
        }

        private static void Wheel(Control target, KeyModifiers modifiers, double delta)
        {
            target.RaiseEvent(new PointerWheelEventArgs(
                target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(target)!,
                new Point(20, 10), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                modifiers, new Vector(0, delta))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void WheelChange_Default_IsAHundredthAndOneForAnInteger()
        {
            Assert.Equal(0.01, new DragValue().WheelChange);
            Assert.Equal(1.0, new DragValueInteger().WheelChange);
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpAndDown_StepsByWheelChange()
        {
            var drag = Show(new DragValue { Value = 0.5 });

            Wheel(drag, KeyModifiers.Control, 1);
            Assert.Equal(0.51, drag.Value, Precision);

            Wheel(drag, KeyModifiers.Control, -1);
            Wheel(drag, KeyModifiers.Control, -1);
            Assert.Equal(0.49, drag.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlWithADeltaOfThree_StepsOnce()
        {
            var drag = Show(new DragValue { Value = 0.5 });

            Wheel(drag, KeyModifiers.Control, 3);

            Assert.Equal(0.51, drag.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlShift_StepsATenthOfWheelChange()
        {
            var drag = Show(new DragValue { Value = 0.5 });

            Wheel(drag, KeyModifiers.Control | KeyModifiers.Shift, 1);

            Assert.Equal(0.501, drag.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlAtTheMaximum_StaysAtTheMaximum()
        {
            var drag = Show(new DragValue { Minimum = 0, Maximum = 1, Value = 0.995 });

            Wheel(drag, KeyModifiers.Control, 1);

            Assert.Equal(1.0, drag.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlWhileEditing_KeepsTheValue()
        {
            var drag = Show(new DragValue { Value = 0.5 });
            drag.IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            Wheel(drag, KeyModifiers.Control, 1);

            Assert.Equal(0.5, drag.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAReadOnlyValue_KeepsTheValue()
        {
            var drag = Show(new DragValue { Value = 0.5, IsReadOnly = true });

            Wheel(drag, KeyModifiers.Control, 1);

            Assert.Equal(0.5, drag.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAnInteger_StepsOneAlsoWithShift()
        {
            var integer = Show(new DragValueInteger { Value = 4 });
            Wheel(integer, KeyModifiers.Control, 1);
            Wheel(integer, KeyModifiers.Control | KeyModifiers.Shift, 1);
            Assert.Equal(6.0, integer.Value);

            var isInteger = Show(new DragValue { IsInteger = true, Value = 4 });
            Wheel(isInteger, KeyModifiers.Control, -1);
            Wheel(isInteger, KeyModifiers.Control | KeyModifiers.Shift, -1);
            Assert.Equal(2.0, isInteger.Value);
        }

        [AvaloniaFact]
        public void Wheel_PlainOverTheValue_KeepsTheValueAndScrollsThePanelAround()
        {
            var drag = new DragValue { Value = 0.5, Width = 200 };
            var scroll = new ScrollViewer
            {
                Content = new StackPanel { Children = { drag, new Border { Height = 1000 } } },
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            var window = TestWindow.ShowWithoutClips(scroll, 400, 200);
            TestWindow.Render();
            var point = drag.TranslatePoint(new Point(drag.Bounds.Width / 2, drag.Bounds.Height / 2), window)!.Value;

            window.MouseWheel(point, new Vector(0, -1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0.5, drag.Value, Precision);
            Assert.True(scroll.Offset.Y > 0);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOverTheValue_StepsAndKeepsThePanelAround()
        {
            var drag = new DragValue { Value = 0.5, Width = 200 };
            var scroll = new ScrollViewer
            {
                Content = new StackPanel { Children = { drag, new Border { Height = 1000 } } },
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            var window = TestWindow.ShowWithoutClips(scroll, 400, 200);
            TestWindow.Render();
            var point = drag.TranslatePoint(new Point(drag.Bounds.Width / 2, drag.Bounds.Height / 2), window)!.Value;

            window.MouseWheel(point, new Vector(0, -1), RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0.49, drag.Value, Precision);
            Assert.Equal(0, scroll.Offset.Y);
        }
    }
}
