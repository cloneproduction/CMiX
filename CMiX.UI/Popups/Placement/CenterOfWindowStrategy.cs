// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Popups.Input;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Placement
{
    internal sealed class CenterOfWindowStrategy : PopupPlaceStrategy
    {
        public override PlacementResult Place(PlacementRequest request) => PopupPlacement.PlaceCenterOfWindow(request);

        // The card sets its own size and has no most width.
        public override PopupWidthLimits WidthLimitsOf(Control child, Rect? anchor, AvaloniaObject? options) =>
            new(ThemeResource.Get(child, "PopupMinWidth", 0d), double.PositiveInfinity);

        // The middle of the window of the anchor.
        public override Rect AnchorRectOf(PopupAnchor anchor, Control target) => WindowAreaOf(anchor.ScreenOf(target));

        // The client area of the window under a control, in the coordinates of the top level of the control. For a control in a popup,
        // it is the window that opened the popup.
        private static Rect WindowAreaOf(Visual visual)
        {
            var top = TopLevel.GetTopLevel(visual);
            var window = PopupSessions.WindowOf(top);
            if (top is null || window is null)
                return default;

            if (window == top)
                return new Rect(top.ClientSize);

            return new Rect(top.PointToClient(window.PointToScreen(default)), window.ClientSize);
        }
    }
}
