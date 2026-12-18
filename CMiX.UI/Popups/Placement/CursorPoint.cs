// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Popups.Placement
{
    // The point of a popup that opens under the cursor, in the coordinates of the window of the reference control.
    // Give the point to PopupAnchor.Point.
    public static class CursorPoint
    {
        // A press of the pointer gives its position. A key gives the middle of the focused control, else of the fallback.
        public static Point Of(ContextRequestedEventArgs e, Control reference, Visual? fallback)
        {
            if (e.TryGetPosition(reference, out var pointer))
                return OfPointer(pointer, reference);

            return OfFocus(reference, fallback);
        }

        // The pointer of a shortcut, in the coordinates of the reference control. Give it only while the pointer is over that control.
        public static Point OfPointer(Point pointer, Visual reference)
        {
            if (TopLevel.GetTopLevel(reference) is { } window && reference.TranslatePoint(pointer, window) is { } inWindow)
                return inWindow;

            return pointer;
        }

        // A shortcut with no pointer: the middle of the focused control, else of the fallback, else of the reference control.
        public static Point OfFocus(Visual reference, Visual? fallback)
        {
            if (TopLevel.GetTopLevel(reference) is not { } window)
                return default;

            if (window.FocusManager?.GetFocusedElement() is Visual focused && focused != window && MiddleOf(focused, window) is { } atFocus)
                return atFocus;

            if (fallback is not null && MiddleOf(fallback, window) is { } atFallback)
                return atFallback;

            return MiddleOf(reference, window) ?? default;
        }

        private static Point? MiddleOf(Visual visual, TopLevel window) =>
            visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), window);
    }
}
