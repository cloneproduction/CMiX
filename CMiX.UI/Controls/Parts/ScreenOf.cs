// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace CMiX.UI.Controls.Parts
{
    // The screen pixels of a visual and of the pointer.
    internal static class ScreenOf
    {
        // The screen rectangle of the bounds of the visual.
        public static PixelRect Rect(Visual visual) =>
            new PixelRect(
                visual.PointToScreen(new Point(0, 0)),
                visual.PointToScreen(new Point(visual.Bounds.Width, visual.Bounds.Height)));

        // The screen rectangle of the client area of the top level.
        public static PixelRect ClientArea(TopLevel topLevel) =>
            new PixelRect(
                topLevel.PointToScreen(new Point(0, 0)),
                topLevel.PointToScreen(new Point(topLevel.ClientSize.Width, topLevel.ClientSize.Height)));

        // The screen point of the pointer, through the visual.
        public static PixelPoint Pointer(PointerEventArgs e, Visual visual) => visual.PointToScreen(e.GetPosition(visual));
    }
}
