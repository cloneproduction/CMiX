// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Enum;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // ComboBoxWheel: Ctrl and the wheel move the selection of a closed ComboBox by one item. A plain wheel scrolls the panel around.
    public class ComboBoxWheelTests
    {
        private static readonly string[] Items = { "A", "B", "C", "D", "E" };

        private static (ComboBox Combo, ScrollViewer Scroll) Show()
        {
            var combo = new ComboBox { ItemsSource = Items, SelectedIndex = 1, Width = 200 };
            var panel = new StackPanel { Children = { combo, new Border { Height = 1000 } } };
            var scroll = new ScrollViewer { Content = panel, VerticalAlignment = VerticalAlignment.Stretch };
            TestWindow.Show(scroll, 400, 200);
            return (combo, scroll);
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
        public void Wheel_CtrlDown_MovesOneItem()
        {
            var (combo, _) = Show();

            Wheel(combo, KeyModifiers.Control, -1);

            Assert.Equal(2, combo.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpWithADeltaOfThree_MovesOneItem()
        {
            var (combo, _) = Show();
            combo.SelectedIndex = 3;

            Wheel(combo, KeyModifiers.Control, 3);

            Assert.Equal(2, combo.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_CtrlAtTheEnds_StopsAtTheFirstAndTheLastItem()
        {
            var (combo, _) = Show();
            combo.SelectedIndex = 0;
            Wheel(combo, KeyModifiers.Control, 1);
            Assert.Equal(0, combo.SelectedIndex);

            combo.SelectedIndex = Items.Length - 1;
            Wheel(combo, KeyModifiers.Control, -1);
            Assert.Equal(Items.Length - 1, combo.SelectedIndex);
        }

        [AvaloniaFact]
        public void Wheel_PlainOnAFocusedComboBox_KeepsTheSelectionAndScrollsThePanelAround()
        {
            var (combo, scroll) = Show();
            combo.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.True(combo.IsFocused);

            Wheel(combo, KeyModifiers.None, -1);

            Assert.Equal(1, combo.SelectedIndex);
            Assert.True(scroll.Offset.Y > 0);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAnOpenDropDown_KeepsTheSelection()
        {
            var (combo, _) = Show();
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Wheel(combo, KeyModifiers.Control, -1);

            Assert.Equal(1, combo.SelectedIndex);
            combo.IsDropDownOpen = false;
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnAComboBoxCaptioned_MovesItsSelectedItem()
        {
            var captioned = new ComboBoxCaptioned { ItemsSource = Items, SelectedItem = "B", Width = 300, Height = 30 };
            TestWindow.Show(captioned, 400, 100);
            var inner = captioned.GetVisualDescendants().OfType<ComboBox>().Single();

            Wheel(inner, KeyModifiers.Control, -1);

            Assert.Equal("C", captioned.SelectedItem);
        }
    }
}
