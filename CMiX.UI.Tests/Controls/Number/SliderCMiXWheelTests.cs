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

namespace CMiX.UI.Tests.Controls.Number
{
    // Ctrl and the wheel step a SliderCMiX by a hundredth of its range once per wheel event. A plain wheel scrolls the panel around.
    public class SliderCMiXWheelTests
    {
        private const int Precision = 9;

        private static SliderCMiX Show(SliderCMiX slider)
        {
            slider.Width = 200;
            TestWindow.Show(slider, 300, 100);
            return slider;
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
        public void Wheel_CtrlUpAndDown_StepsAHundredthOfTheRange()
        {
            var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 2, Value = 1 });

            Wheel(slider, KeyModifiers.Control, 1);
            Assert.Equal(1.02, slider.Value, Precision);

            Wheel(slider, KeyModifiers.Control, -1);
            Wheel(slider, KeyModifiers.Control, -1);
            Assert.Equal(0.98, slider.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlWithADeltaOfThree_StepsOnce()
        {
            var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5 });

            Wheel(slider, KeyModifiers.Control, -3);

            Assert.Equal(0.49, slider.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlShift_StepsATenthOfTheStep()
        {
            var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5 });

            Wheel(slider, KeyModifiers.Control | KeyModifiers.Shift, 1);

            Assert.Equal(0.501, slider.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlAtTheMaximum_StaysAtTheMaximum()
        {
            var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.995 });

            Wheel(slider, KeyModifiers.Control, 1);

            Assert.Equal(1.0, slider.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlWhileEditing_KeepsTheValue()
        {
            var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5 });
            slider.IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            Wheel(slider, KeyModifiers.Control, 1);

            Assert.Equal(0.5, slider.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAReadOnlySlider_KeepsTheValue()
        {
            var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5, IsReadOnly = true });

            Wheel(slider, KeyModifiers.Control, 1);

            Assert.Equal(0.5, slider.Value, Precision);
        }

        [AvaloniaFact]
        public void Wheel_PlainOverTheSlider_KeepsTheValueAndScrollsThePanelAround()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5, Width = 200 };
            var scroll = new ScrollViewer
            {
                Content = new StackPanel { Children = { slider, new Border { Height = 1000 } } },
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            var window = TestWindow.ShowWithoutClips(scroll, 400, 200);
            TestWindow.Render();
            var point = slider.TranslatePoint(new Point(slider.Bounds.Width / 2, slider.Bounds.Height / 2), window)!.Value;

            window.MouseWheel(point, new Vector(0, -1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0.5, slider.Value, Precision);
            Assert.True(scroll.Offset.Y > 0);
        }
    }
}
