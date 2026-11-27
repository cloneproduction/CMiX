// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A right press on a focused field raises Escape on the field, twice while the field keeps the focus, and is handled. Any other press goes on.
    public class CancelOnRightClickTests
    {
        private sealed class Screen
        {
            public required Window Window { get; init; }
            public required TextBox Field { get; init; }
            public required Button Other { get; init; }
            public int Escapes { get; set; }
        }

        private static Screen Show()
        {
            var field = new TextBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var other = new Button();
            CancelOnRightClick.Install(field);
            var window = TestWindow.Show(new StackPanel { Children = { field, other } }, 400, 200);
            window.UpdateLayout();
            var screen = new Screen { Window = window, Field = field, Other = other };
            field.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                    screen.Escapes++;
            };
            return screen;
        }

        private static void Focus(Control control)
        {
            control.Focus();
            Dispatcher.UIThread.RunJobs();
        }

        // Raises a press on the text inside the field, as the pointer would. Tells if the part took it: the TextBox takes every press after it.
        private static bool Press(Screen screen, RawInputModifiers button, PointerUpdateKind kind)
        {
            var text = screen.Field.GetVisualDescendants().OfType<TextPresenter>().First();
            var handledByThePart = false;
            void Probe(object? sender, PointerPressedEventArgs e) => handledByThePart = e.Handled;
            text.AddHandler(InputElement.PointerPressedEvent, Probe, RoutingStrategies.Tunnel, handledEventsToo: true);
            var pressed = new PointerPressedEventArgs(text, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), screen.Window, new Point(5, 5), 0,
                new PointerPointProperties(button, kind), KeyModifiers.None);
            text.RaiseEvent(pressed);
            Dispatcher.UIThread.RunJobs();
            return handledByThePart;
        }

        // The field keeps the focus after the first Escape, so a second one follows: the first clears, the second ends the edit.
        [AvaloniaFact]
        public void RightPress_OnAFieldThatKeepsTheFocus_RaisesEscapeTwiceAndIsHandled()
        {
            var screen = Show();
            Focus(screen.Field);

            var handled = Press(screen, RawInputModifiers.RightMouseButton, PointerUpdateKind.RightButtonPressed);

            Assert.True(handled);
            Assert.Equal(2, screen.Escapes);
        }

        [AvaloniaFact]
        public void RightPress_OnAFieldThatGivesUpTheFocusOnEscape_RaisesEscapeOnce()
        {
            var screen = Show();
            screen.Field.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                    screen.Other.Focus();
            };
            Focus(screen.Field);

            Press(screen, RawInputModifiers.RightMouseButton, PointerUpdateKind.RightButtonPressed);

            Assert.Equal(1, screen.Escapes);
            Assert.True(screen.Other.IsFocused);
        }

        // SelectOnFocus takes this press and gives the focus to the field, as before.
        [AvaloniaFact]
        public void RightPress_OnAFieldWithoutTheFocus_IsNotTaken()
        {
            var screen = Show();
            Focus(screen.Other);
            Assert.False(screen.Field.IsFocused);

            Press(screen, RawInputModifiers.RightMouseButton, PointerUpdateKind.RightButtonPressed);

            Assert.Equal(0, screen.Escapes);
            Assert.True(screen.Field.IsFocused);
        }

        [AvaloniaFact]
        public void LeftPress_OnTheFocusedField_IsNotTaken()
        {
            var screen = Show();
            Focus(screen.Field);

            var handled = Press(screen, RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

            Assert.False(handled);
            Assert.Equal(0, screen.Escapes);
            Assert.True(screen.Field.IsFocused);
        }
    }
}
