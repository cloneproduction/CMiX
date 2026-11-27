// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Enum;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests
{
    // ListBoxCaptioned shows its items as a row of joined buttons and has the menu of a value editor.
    public class ListBoxCaptionedTests
    {
        private enum Mode { Add, Multiply, Divide }

        private static readonly Mode[] Modes = { Mode.Add, Mode.Multiply, Mode.Divide };

        private static ListBoxCaptioned Show(out Window window, object? selected = null)
        {
            var editor = new ListBoxCaptioned { Caption = "Mode", ItemsSource = Modes, SelectedItem = selected, ResetCommand = new RelayCommand(() => { }), Width = 300 };
            window = TestWindow.Show(editor, 400, 100);
            return editor;
        }

        private static ListBox Inner(ListBoxCaptioned editor) => editor.GetVisualDescendants().OfType<ListBox>().Single();

        private static Control ItemOf(ListBoxCaptioned editor, int index) => Inner(editor).ContainerFromIndex(index)!;

        private static MenuItem Row(Control editor, string header) =>
            editor.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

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
        public void Click_LeftOnAnItem_SelectsItInOneClick()
        {
            var editor = Show(out var window, Mode.Add);

            PointerInput.Click(window, ItemOf(editor, 1), MouseButton.Left);

            Assert.Equal(Mode.Multiply, editor.SelectedItem);
            Assert.Equal(Mode.Multiply, Inner(editor).SelectedItem);
        }

        [AvaloniaFact]
        public void Click_RightOnAnItemThatIsNotSelected_OpensTheMenuAndKeepsTheSelection()
        {
            var editor = Show(out var window, Mode.Add);
            var item = ItemOf(editor, 2);

            PointerInput.Click(window, item, MouseButton.Right);
            ContextMenuInput.Request(item);

            Assert.True(editor.ContextMenu!.IsOpen);
            Assert.Equal(Mode.Add, editor.SelectedItem);
            Assert.Equal(Mode.Add, Inner(editor).SelectedItem);
        }

        [AvaloniaFact]
        public void Reset_FromTheMenu_RunsTheResetCommand()
        {
            var editor = Show(out _, Mode.Divide);
            var runs = 0;
            editor.ResetCommand = new RelayCommand(() => runs++);

            Row(editor, "Reset").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, runs);
        }

        [AvaloniaFact]
        public void CopyAndPaste_AnEnum_UseTheNameOfTheItem()
        {
            var editor = Show(out _, Mode.Add);
            var text = (IValueText)editor;

            Assert.True(text.CanCopyValueText());
            Assert.Equal("Add", text.CopyValueText());

            text.PasteValueText("divide");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Mode.Divide, editor.SelectedItem);
            Assert.Equal(Mode.Divide, Inner(editor).SelectedItem);
            Assert.False(text.CanPasteValueText("Subtract"));
        }

        [AvaloniaFact]
        public void Wheel_CtrlDownAndUp_StepsTheSelection()
        {
            var editor = Show(out _, Mode.Multiply);

            Wheel(ItemOf(editor, 1), KeyModifiers.Control, -1);
            Assert.Equal(Mode.Divide, editor.SelectedItem);

            Wheel(ItemOf(editor, 2), KeyModifiers.Control, 1);
            Assert.Equal(Mode.Multiply, editor.SelectedItem);
        }

        [AvaloniaFact]
        public void ItemsSource_ArrivesAfterTheSelectedItem_KeepsTheSelection()
        {
            var editor = new ListBoxCaptioned { SelectedItem = Mode.Divide, Width = 300 };
            TestWindow.Show(editor, 400, 100);

            editor.ItemsSource = Modes;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Mode.Divide, editor.SelectedItem);
            Assert.Equal(Mode.Divide, Inner(editor).SelectedItem);
        }

        [AvaloniaFact]
        public void Position_MiddleOfAStack_GivesTheSharedBorderSquareCorners()
        {
            var editor = new ListBoxCaptioned { ItemsSource = Modes };
            var stack = new StackPanelPositioned { Width = 300, Children = { new Border(), editor, new Border() } };
            TestWindow.Show(stack, 400, 200);

            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusNone"), RoundedClip.GetCornerRadius(Parts.Find<Border>(editor, "borderContent")));
        }
    }
}
