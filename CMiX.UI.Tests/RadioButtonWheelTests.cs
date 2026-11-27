// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Wheel;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.ComponentModel;
using Xunit;

namespace CMiX.UI.Tests
{
    // RadioButtonWheel: Ctrl and the wheel check the next or the previous RadioButton of the group. A plain wheel leaves it.
    public partial class RadioButtonWheelTests
    {
        private static RadioButton[] Show(int checkedIndex)
        {
            var radios = Enumerable.Range(0, 3).Select(i => new RadioButton { Content = $"R{i}" }).ToArray();
            var panel = new StackPanel();
            panel.Children.AddRange(radios);
            TestWindow.Show(panel, 400, 300);
            if (checkedIndex >= 0)
                radios[checkedIndex].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            return radios;
        }

        private static int CheckedIndex(RadioButton[] radios) => System.Array.FindIndex(radios, radio => radio.IsChecked == true);

        private static void Wheel(Control target, KeyModifiers modifiers, double delta)
        {
            target.RaiseEvent(new PointerWheelEventArgs(
                target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(target)!,
                new Point(10, 10), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                modifiers, new Vector(0, delta))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            Dispatcher.UIThread.RunJobs();
        }

        private partial class Holder : ObservableObject
        {
            [ObservableProperty]
            private bool? _isLast;
        }

        [AvaloniaFact]
        public void IsSteppable_FromTheTheme_IsTrue()
        {
            var radios = Show(0);

            Assert.True(RadioButtonWheel.GetIsSteppable(radios[0]));
        }

        [AvaloniaFact]
        public void Wheel_CtrlDown_ChecksTheNextButton()
        {
            var radios = Show(0);

            Wheel(radios[0], KeyModifiers.Control, -1);

            Assert.Equal(1, CheckedIndex(radios));
            Assert.False(radios[0].IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_CtrlUp_ChecksThePreviousButton()
        {
            var radios = Show(2);

            Wheel(radios[2], KeyModifiers.Control, 3);

            Assert.Equal(1, CheckedIndex(radios));
        }

        [AvaloniaFact]
        public void Wheel_CtrlAtTheEnds_StopsAtTheFirstAndTheLastButton()
        {
            var radios = Show(0);
            Wheel(radios[0], KeyModifiers.Control, 1);
            Assert.Equal(0, CheckedIndex(radios));

            radios[2].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Wheel(radios[2], KeyModifiers.Control, -1);
            Assert.Equal(2, CheckedIndex(radios));
        }

        [AvaloniaFact]
        public void Wheel_CtrlWithNoneChecked_ChecksTheFirstButton()
        {
            var radios = Show(-1);

            Wheel(radios[1], KeyModifiers.Control, -1);

            Assert.Equal(0, CheckedIndex(radios));
        }

        [AvaloniaFact]
        public void Wheel_Plain_LeavesTheGroup()
        {
            var radios = Show(0);

            Wheel(radios[0], KeyModifiers.None, -1);

            Assert.Equal(0, CheckedIndex(radios));
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnADisabledButton_LeavesTheGroup()
        {
            var radios = Show(0);
            radios[0].IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Wheel(radios[0], KeyModifiers.Control, -1);

            Assert.Equal(0, CheckedIndex(radios));
        }

        [AvaloniaFact]
        public void Wheel_CtrlInTwoGroupsOfOneParent_StepsOnlyTheGroupOfTheButton()
        {
            var first = Enumerable.Range(0, 2).Select(i => new RadioButton { Content = $"A{i}", GroupName = "a" }).ToArray();
            var second = Enumerable.Range(0, 2).Select(i => new RadioButton { Content = $"B{i}", GroupName = "b" }).ToArray();
            var panel = new StackPanel();
            panel.Children.AddRange(first);
            panel.Children.AddRange(second);
            TestWindow.Show(panel, 400, 300);
            first[1].IsChecked = true;
            second[0].IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Wheel(second[0], KeyModifiers.Control, -1);

            Assert.Equal(1, CheckedIndex(first));
            Assert.Equal(1, CheckedIndex(second));
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnABoundButton_ChangesTheSource()
        {
            var holder = new Holder { IsLast = false };
            var radios = Show(0);
            radios[1].DataContext = holder;
            radios[1].Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(Holder.IsLast), BindingMode.TwoWay));
            Dispatcher.UIThread.RunJobs();

            Wheel(radios[0], KeyModifiers.Control, -1);

            Assert.True(holder.IsLast);
        }
    }
}
