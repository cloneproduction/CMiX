// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // SelectionWheel: Ctrl and the wheel over a control move its SelectedItem by one item. A plain wheel scrolls the panel around.
    public class SelectionWheelTests
    {
        private static readonly string[] Items = { "A", "B", "C", "D", "E" };

        private sealed record Screen(Button Picker, ScrollViewer Scroll);

        private static Screen Show()
        {
            var picker = new Button { Content = "pick", Width = 200 };
            SelectionWheel.SetItemsSource(picker, Items);
            SelectionWheel.SetSelectedItem(picker, "B");
            var panel = new StackPanel { Children = { picker, new Border { Height = 1000 } } };
            var scroll = new ScrollViewer { Content = panel, VerticalAlignment = VerticalAlignment.Stretch };
            TestWindow.Show(scroll, 400, 200);
            return new Screen(picker, scroll);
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
        public void Wheel_CtrlDown_SelectsTheNextItem()
        {
            var screen = Show();

            Wheel(screen.Picker, KeyModifiers.Control, -1);

            Assert.Equal("C", SelectionWheel.GetSelectedItem(screen.Picker));
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpWithADeltaOfThree_SelectsTheItemBefore()
        {
            var screen = Show();

            Wheel(screen.Picker, KeyModifiers.Control, 3);

            Assert.Equal("A", SelectionWheel.GetSelectedItem(screen.Picker));
        }

        [AvaloniaFact]
        public void Wheel_CtrlAtTheEnds_StopsAtTheFirstAndTheLastItem()
        {
            var screen = Show();
            SelectionWheel.SetSelectedItem(screen.Picker, "A");
            Wheel(screen.Picker, KeyModifiers.Control, 1);
            Assert.Equal("A", SelectionWheel.GetSelectedItem(screen.Picker));

            SelectionWheel.SetSelectedItem(screen.Picker, "E");
            Wheel(screen.Picker, KeyModifiers.Control, -1);
            Assert.Equal("E", SelectionWheel.GetSelectedItem(screen.Picker));
        }

        [AvaloniaFact]
        public void Wheel_CtrlWithNoSelection_SelectsTheFirstItem()
        {
            var screen = Show();
            SelectionWheel.SetSelectedItem(screen.Picker, null);

            Wheel(screen.Picker, KeyModifiers.Control, -1);

            Assert.Equal("A", SelectionWheel.GetSelectedItem(screen.Picker));
        }

        [AvaloniaFact]
        public void Wheel_Plain_KeepsTheSelectionAndScrollsThePanelAround()
        {
            var screen = Show();

            Wheel(screen.Picker, KeyModifiers.None, -1);

            Assert.Equal("B", SelectionWheel.GetSelectedItem(screen.Picker));
            Assert.True(screen.Scroll.Offset.Y > 0);
        }
    }
}
