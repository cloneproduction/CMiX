// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The headless mouse on a popup opener and on the entries of its popup. A point is the middle of the control.
    // A point in a popup is taken through the screen, so it is right also when the popup has its own top level.
    internal static class PopupMouse
    {
        // The middle of the control, in the window.
        public static Point PointOf(Window window, Control control) =>
            window.PointToClient(control.PointToScreen(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2)));

        public static void Press(Window window, Control control, MouseButton button)
        {
            var point = PointOf(window, control);
            TreeDragMouse.Render(window);
            window.MouseMove(point);
            window.MouseDown(point, button);
            window.Settle();
        }

        // Moves the pointer with the button held. The second move reads the scene that the first move rendered.
        public static void MoveTo(Window window, Control control, MouseButton held)
        {
            var point = PointOf(window, control);
            var modifiers = HeldModifier(held);
            window.MouseMove(point, modifiers);
            TreeDragMouse.Render(window);
            window.MouseMove(point, modifiers);
            window.Settle();
        }

        public static void Release(Window window, Control control, MouseButton button)
        {
            window.MouseUp(PointOf(window, control), button);
            window.Settle();
        }

        // A press and a release on the spot.
        public static void Click(Window window, Control control, MouseButton button)
        {
            Press(window, control, button);
            Release(window, control, button);
        }

        // A left click on an entry, in the top level that holds the entry.
        public static void ClickEntry(Control entry)
        {
            var host = TopLevel.GetTopLevel(entry)!;
            var point = entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), host)!.Value;
            host.MouseMove(point);
            host.MouseDown(point, MouseButton.Left);
            host.MouseUp(point, MouseButton.Left);
            if (host is Window window)
                window.Settle();
            else
                TestServiceProviderFactory.Pump();
        }

        private static RawInputModifiers HeldModifier(MouseButton button)
        {
            if (button == MouseButton.Right)
                return RawInputModifiers.RightMouseButton;
            return RawInputModifiers.LeftMouseButton;
        }
    }
}
