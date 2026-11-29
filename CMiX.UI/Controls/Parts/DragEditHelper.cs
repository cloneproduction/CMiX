// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Interaction;

namespace CMiX.UI.Controls.Parts
{
    // The app is Windows only, so the cursor wrap keeps using user32.
    // All coordinates here are physical screen pixels.
    internal static class DragEditHelper
    {
        [DllImport("User32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(ref Win32Point pt);

        [StructLayout(LayoutKind.Sequential)]
        private struct Win32Point { public Int32 X; public Int32 Y; }

        public static Point GetMousePosition()
        {
            Win32Point w32Mouse = new Win32Point();
            GetCursorPos(ref w32Mouse);
            return new Point(w32Mouse.X, w32Mouse.Y);
        }

        // What places the cursor. A test replaces it, to see where the cursor goes and to leave the real cursor alone.
        internal static Action<Point> CursorPlacer { get; set; } = point => SetCursorPos((int)point.X, (int)point.Y);

        public static void PlaceCursorAt(Point screenPoint) => CursorPlacer(screenPoint);

        // The point is in the coordinates of the visual.
        public static void PlaceCursorAt(Visual visual, Point point)
        {
            var onScreen = visual.PointToScreen(point);
            CursorPlacer(new Point(onScreen.X, onScreen.Y));
        }

        // The bounds of the screen that has the given point, or nothing when the window does not know its screens.
        // A test replaces it.
        internal static Func<Visual, PixelPoint, PixelRect?> ScreenBoundsAt { get; set; } = (visual, point) =>
            (TopLevel.GetTopLevel(visual) as WindowBase)?.Screens.ScreenFromPoint(point)?.Bounds;

        [DllImport("user32.dll")]
        private static extern IntPtr GetCapture();

        // False when Windows gave the mouse to another window during a drag, for example to the window that got the
        // release. Avalonia 11.2 does not see this, and its capture stays on the control. A test replaces it.
        internal static Func<Visual, bool> HoldsMouse { get; set; } = visual =>
        {
            var handle = TopLevel.GetTopLevel(visual)?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            return handle == IntPtr.Zero || GetCapture() == handle;
        };

        // Gives up the pointer when the window of the visual no longer holds the mouse. The control then ends its
        // drag in its capture lost handler. Call it on each move of a drag.
        public static bool LostTheMouse(Visual visual, PointerEventArgs e)
        {
            if (HoldsMouse(visual))
                return false;

            e.Pointer.Capture(null);
            return true;
        }

        // The client area of the window that shows the visual, in screen pixels. For a visual in a popup, it is the
        // popup itself: the popup holds the mouse during the drag, and the cursor must stay over it. Over the window
        // that opened the popup, the drag can lose the mouse, and the popup then closes. Nothing when the visual is
        // not shown. A test replaces it.
        internal static Func<Visual, PixelRect?> WindowBoundsAt { get; set; } = visual =>
        {
            var topLevel = TopLevel.GetTopLevel(visual);
            if (topLevel == null)
                return null;

            return ScreenOf.ClientArea(topLevel);
        };

        // How much of the mouse movement counts while Shift is held, for the fine adjustment of a slider or a color wheel.
        public const double FineSpeed = 0.01;
    }
}
