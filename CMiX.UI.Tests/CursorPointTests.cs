// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The point of a popup under the cursor: the press, else the pointer of a shortcut, else the focused control, else the fallback.
    public class CursorPointTests
    {
        private sealed class Scene
        {
            public Window Window { get; init; } = null!;
            public Border Reference { get; init; } = null!;
            public Button Focusable { get; init; } = null!;
            public Border Fallback { get; init; } = null!;
        }

        // The reference is at 40, 30 in the window. The button and the fallback are under it.
        private static Scene Show()
        {
            var reference = new Border
            {
                Width = 200, Height = 100, Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(40, 30, 0, 0),
            };
            var focusable = new Button { Content = "Focus", Width = 80, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
            var fallback = new Border { Width = 60, Height = 20, HorizontalAlignment = HorizontalAlignment.Left };
            var panel = new StackPanel { Children = { reference, focusable, fallback } };
            var window = TestWindow.Show(panel);
            TestWindow.Render();
            return new Scene { Window = window, Reference = reference, Focusable = focusable, Fallback = fallback };
        }

        private static Point MiddleOf(Control control, Window window) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

        [AvaloniaFact]
        public void Of_ARightPress_GivesThePositionOfThePress()
        {
            var screen = Show();
            Point? point = null;
            screen.Reference.ContextRequested += (_, e) => point = CursorPoint.Of(e, screen.Reference, screen.Fallback);
            var press = new Point(90, 70);

            screen.Window.MouseDown(press, MouseButton.Right);
            screen.Window.MouseUp(press, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(press, point);
        }

        [AvaloniaFact]
        public void Of_AKeyWithAFocusedControl_GivesTheMiddleOfTheFocusedControl()
        {
            var screen = Show();
            screen.Focusable.Focus();
            Point? point = null;
            screen.Focusable.ContextRequested += (_, e) => point = CursorPoint.Of(e, screen.Reference, screen.Fallback);

            ContextMenuInput.Request(screen.Focusable);

            Assert.Equal(MiddleOf(screen.Focusable, screen.Window), point);
        }

        [AvaloniaFact]
        public void Of_AKeyWithNoFocusedControl_GivesTheMiddleOfTheFallback()
        {
            var screen = Show();
            screen.Window.FocusManager!.ClearFocus();
            Point? point = null;
            screen.Reference.ContextRequested += (_, e) => point = CursorPoint.Of(e, screen.Reference, screen.Fallback);

            ContextMenuInput.Request(screen.Reference);

            Assert.Equal(MiddleOf(screen.Fallback, screen.Window), point);
        }

        [AvaloniaFact]
        public void OfFocus_NoFocusedControlAndNoFallback_GivesTheMiddleOfTheReference()
        {
            var screen = Show();
            screen.Window.FocusManager!.ClearFocus();

            Assert.Equal(MiddleOf(screen.Reference, screen.Window), CursorPoint.OfFocus(screen.Reference, null));
        }

        [AvaloniaFact]
        public void OfPointer_APointInTheReference_GivesThePointInTheWindow()
        {
            var screen = Show();

            Assert.Equal(new Point(50, 45), CursorPoint.OfPointer(new Point(10, 15), screen.Reference));
        }
    }
}
