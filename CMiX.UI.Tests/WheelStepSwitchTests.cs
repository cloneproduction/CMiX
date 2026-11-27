// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // WheelStepSwitch.Follow: the wheel handler is on the control while IsSteppable is true, once.
    public class WheelStepSwitchTests
    {
        // A property only for these tests. The handler counts its calls in the Tag of the Border.
        private static readonly AttachedProperty<bool> IsSteppableProperty =
            AvaloniaProperty.RegisterAttached<Border, bool>("IsSteppable", typeof(WheelStepSwitchTests), false);

        static WheelStepSwitchTests() => WheelStepSwitch.Follow<Border>(IsSteppableProperty, OnWheel, RoutingStrategies.Tunnel);

        private static void OnWheel(object? sender, PointerWheelEventArgs e)
        {
            var border = (Border)sender!;
            border.Tag = (int)border.Tag! + 1;
        }

        private static Border Show()
        {
            var border = new Border { Tag = 0, Width = 100, Height = 100 };
            TestWindow.Show(border, 200, 200);
            return border;
        }

        private static void Wheel(Control target)
        {
            target.RaiseEvent(new PointerWheelEventArgs(
                target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(target)!,
                new Point(10, 10), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                KeyModifiers.Control, new Vector(0, -1))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Follow_IsSteppableTrue_AddsTheHandler()
        {
            var border = Show();
            border.SetValue(IsSteppableProperty, true);

            Wheel(border);

            Assert.Equal(1, border.Tag);
        }

        [AvaloniaFact]
        public void Follow_IsSteppableFalseAfterTrue_RemovesTheHandler()
        {
            var border = Show();
            border.SetValue(IsSteppableProperty, true);
            border.SetValue(IsSteppableProperty, false);

            Wheel(border);

            Assert.Equal(0, border.Tag);
        }

        [AvaloniaFact]
        public void Follow_IsSteppableTrueTwice_AddsTheHandlerOnce()
        {
            var border = Show();
            border.SetValue(IsSteppableProperty, true);
            border.SetValue(IsSteppableProperty, true, Avalonia.Data.BindingPriority.Style);

            Wheel(border);

            Assert.Equal(1, border.Tag);
        }
    }
}
