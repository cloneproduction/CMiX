// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Wheel;
using Xunit;

namespace CMiX.UI.Tests.Wheel
{
    // SelectingItemsControlWheel: Ctrl and the wheel over an item move the selection by one item. The control inside an item wins.
    public class SelectingItemsControlWheelTests
    {
        private static readonly string[] Items = { "A", "B", "C", "D", "E" };

        private static ListBox ShowList(int selectedIndex)
        {
            var list = new ListBox { ItemsSource = Items, SelectedIndex = selectedIndex, Theme = Tokens.Theme("ListBoxInline"), Width = 300 };
            SelectingItemsControlWheel.SetIsSteppable(list, true);
            TestWindow.Show(list, 400, 100);
            return list;
        }

        private static TabControl ShowTabs(out Border content)
        {
            content = new Border { Height = 100 };
            var tabs = new TabControl
            {
                SelectedIndex = 0,
                Items =
                {
                    new TabItem { Header = "One", Content = content },
                    new TabItem { Header = "Two", Content = new Border { Height = 100 } },
                    new TabItem { Header = "Three", Content = new Border { Height = 100 } }
                }
            };
            SelectingItemsControlWheel.SetIsSteppable(tabs, true);
            TestWindow.Show(tabs, 400, 300);
            return tabs;
        }

        private static Control ItemOf(SelectingItemsControl control, int index) => control.ContainerFromIndex(index)!;

        private static void Wheel(Control target, KeyModifiers modifiers, double delta)
        {
            target.RaiseEvent(new PointerWheelEventArgs(
                target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(target)!,
                new Point(10, 10), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                modifiers, new Vector(0, delta))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Wheel_CtrlDownOnAListBox_MovesOneItem()
        {
            var list = ShowList(1);

            Wheel(ItemOf(list, 1), KeyModifiers.Control, -1);

            Assert.Equal(2, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpWithADeltaOfThreeOnAListBox_MovesOneItem()
        {
            var list = ShowList(3);

            Wheel(ItemOf(list, 3), KeyModifiers.Control, 3);

            Assert.Equal(2, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlAtTheEndsOfAListBox_StopsAtTheFirstAndTheLastItem()
        {
            var list = ShowList(0);
            Wheel(ItemOf(list, 0), KeyModifiers.Control, 1);
            Assert.Equal(0, list.SelectedIndex);

            list.SelectedIndex = Items.Length - 1;
            Wheel(ItemOf(list, 0), KeyModifiers.Control, -1);
            Assert.Equal(Items.Length - 1, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAListBoxWithoutASelection_SelectsTheFirstItem()
        {
            var list = ShowList(-1);

            Wheel(ItemOf(list, 2), KeyModifiers.Control, -1);

            Assert.Equal(0, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_PlainOnAListBox_LeavesTheSelection()
        {
            var list = ShowList(1);

            Wheel(ItemOf(list, 1), KeyModifiers.None, -1);

            Assert.Equal(1, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnADisabledListBox_LeavesTheSelection()
        {
            var list = ShowList(1);
            list.IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Wheel(ItemOf(list, 1), KeyModifiers.Control, -1);

            Assert.Equal(1, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnASliderInAnItem_StepsTheSliderAndLeavesTheSelection()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 2, Value = 1, Width = 200 };
            var list = new ListBox { Items = { new ListBoxItem { Content = slider }, new ListBoxItem { Content = "B" } } };
            SelectingItemsControlWheel.SetIsSteppable(list, true);
            TestWindow.Show(list, 400, 200);
            list.SelectedIndex = 0;

            Wheel(slider, KeyModifiers.Control, -1);

            Assert.Equal(0, list.SelectedIndex);
            Assert.True(slider.Value < 1);
        }

        [AvaloniaFact]
        public void Wheel_CtrlDownOnATabHeader_MovesOneTab()
        {
            var tabs = ShowTabs(out _);

            Wheel(ItemOf(tabs, 0), KeyModifiers.Control, -1);

            Assert.Equal(1, tabs.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpOnATabHeader_MovesOneTabBack()
        {
            var tabs = ShowTabs(out _);
            tabs.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();

            Wheel(ItemOf(tabs, 2), KeyModifiers.Control, 1);

            Assert.Equal(1, tabs.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOverTheContentOfATab_LeavesTheTab()
        {
            var tabs = ShowTabs(out var content);

            Wheel(content, KeyModifiers.Control, -1);

            Assert.Equal(0, tabs.SelectedIndex);
        }

        [AvaloniaTheory]
        [InlineData(null)]
        [InlineData("TabControlVertical")]
        [InlineData("TabControlMain")]
        public void Wheel_CtrlDownOnATabHeaderOfATheme_MovesOneTab(string? themeKey)
        {
            var tabs = new TabControl { Items = { new TabItem { Header = "One" }, new TabItem { Header = "Two" } } };
            if (themeKey is not null)
                tabs.Theme = Tokens.Theme(themeKey);
            TestWindow.Show(tabs, 400, 300);
            tabs.SelectedIndex = 0;

            Wheel(ItemOf(tabs, 0), KeyModifiers.Control, -1);

            Assert.Equal(1, tabs.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlDownOnAListBoxInlineItem_MovesOneItem()
        {
            var list = new ListBox { ItemsSource = Items, Theme = Tokens.Theme("ListBoxInline"), Width = 300 };
            TestWindow.Show(list, 400, 100);
            list.SelectedIndex = 1;

            Wheel(ItemOf(list, 1), KeyModifiers.Control, -1);

            Assert.Equal(2, list.SelectedIndex);
        }

        [AvaloniaFact]
        public void IsSteppable_OnAPlainListBox_IsFalse()
        {
            var list = new ListBox { ItemsSource = Items };
            TestWindow.Show(list, 400, 200);

            Assert.False(SelectingItemsControlWheel.GetIsSteppable(list));
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnADisabledTabControl_LeavesTheTab()
        {
            var tabs = ShowTabs(out _);
            tabs.IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Wheel(ItemOf(tabs, 0), KeyModifiers.Control, -1);

            Assert.Equal(0, tabs.SelectedIndex);
        }
    }
}
