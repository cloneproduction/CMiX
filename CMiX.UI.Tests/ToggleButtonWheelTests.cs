// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.ComponentModel;
using Xunit;

namespace CMiX.UI.Tests
{
    // ToggleButtonWheel: Ctrl and the wheel flip a ToggleButton once per wheel event. A plain wheel scrolls the panel around.
    public partial class ToggleButtonWheelTests
    {
        private sealed record Shown(ToggleButton Toggle, ScrollViewer Scroll);

        private static Shown Show(ToggleButton toggle)
        {
            toggle.Width = 200;
            var panel = new StackPanel { Children = { toggle, new Border { Height = 1000 } } };
            var scroll = new ScrollViewer { Content = panel, VerticalAlignment = VerticalAlignment.Stretch };
            TestWindow.Show(scroll, 400, 200);
            return new Shown(toggle, scroll);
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

        private partial class Holder : ObservableObject
        {
            [ObservableProperty]
            private bool _isOn;
        }

        [AvaloniaFact]
        public void Wheel_CtrlUp_FlipsTheToggle()
        {
            var shown = Show(new ToggleButton { IsChecked = false });

            Wheel(shown.Toggle, KeyModifiers.Control, 1);

            Assert.True(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlDown_FlipsTheToggle()
        {
            var shown = Show(new ToggleButton { IsChecked = true });

            Wheel(shown.Toggle, KeyModifiers.Control, -1);

            Assert.False(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlTwice_FlipsBack()
        {
            var shown = Show(new ToggleButton { IsChecked = false });

            Wheel(shown.Toggle, KeyModifiers.Control, -3);
            Assert.True(shown.Toggle.IsChecked);
            Wheel(shown.Toggle, KeyModifiers.Control, -3);

            Assert.False(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_Plain_LeavesTheToggleAndScrollsThePanel()
        {
            var shown = Show(new ToggleButton { IsChecked = false });

            Wheel(shown.Toggle, KeyModifiers.None, -1);

            Assert.False(shown.Toggle.IsChecked);
            Assert.True(shown.Scroll.Offset.Y > 0);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnADisabledToggle_LeavesIt()
        {
            var shown = Show(new ToggleButton { IsChecked = false, IsEnabled = false });

            Wheel(shown.Toggle, KeyModifiers.Control, -1);

            Assert.False(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAToggleInADisabledParent_LeavesIt()
        {
            var shown = Show(new ToggleButton { IsChecked = false });
            ((Control)shown.Toggle.Parent!).IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Wheel(shown.Toggle, KeyModifiers.Control, -1);

            Assert.False(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnABoundToggle_ChangesTheSource()
        {
            var holder = new Holder();
            var toggle = new ToggleButtonCMiX { DataContext = holder };
            toggle.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(Holder.IsOn), BindingMode.TwoWay));
            var shown = Show(toggle);

            Wheel(shown.Toggle, KeyModifiers.Control, -1);
            Assert.True(holder.IsOn);
            holder.IsOn = false;
            Dispatcher.UIThread.RunJobs();

            Assert.False(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAToggleButtonBox_FlipsIt()
        {
            var shown = Show(new ToggleButton { IsChecked = false, Theme = Tokens.Theme("ToggleButtonBox") });

            Wheel(shown.Toggle, KeyModifiers.Control, -1);

            Assert.True(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAToggleButtonCaptioned_FlipsIt()
        {
            var shown = Show(new ToggleButtonCaptioned { IsChecked = false, Caption = "On" });

            Wheel(shown.Toggle, KeyModifiers.Control, -1);

            Assert.True(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnToggleButtonPopupSurface_LeavesIt()
        {
            var shown = Show(new ToggleButton { IsChecked = false, Theme = Tokens.Theme("ToggleButtonPopupSurface") });

            Wheel(shown.Toggle, KeyModifiers.Control, -1);

            Assert.False(shown.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAToggleButtonPopup_LeavesItClosed()
        {
            var button = new ToggleButtonPopup { Caption = "Add", PopupContent = new TextBlock { Text = "Short" }, Width = 200 };
            TestWindow.Show(button, 400, 200);
            var toggle = button.FindControl<ToggleButton>("popupToggle")!;

            Wheel(toggle, KeyModifiers.Control, -1);

            Assert.False(toggle.IsChecked);
        }
    }
}
