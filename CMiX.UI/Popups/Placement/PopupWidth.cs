// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.UI.Popups.Placement
{
    // The width options of a popup at a place. Set them on the Popup, the ContextMenu or the flyout that PopupAnchoring.Use gets.
    // PopupAnchoring gives the visible card its width:
    //     UnderButton: the content width, from LeastWidth (PopupMinWidth when it is not set) to PopupMaxWidth.
    //     UnderButton with MatchesButton: the button width.
    //     UnderCursor and BesideEntry: PopupMinWidth to PopupMaxWidth.
    //     CenterOfWindow: from PopupMinWidth, with no most width. The content sets its own size.
    public static class PopupWidth
    {
        // True: the card of an UnderButton popup is as wide as its button.
        public static readonly AttachedProperty<bool> MatchesButtonProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, bool>("MatchesButton", typeof(PopupWidth));

        public static void SetMatchesButton(AvaloniaObject host, bool value) => host.SetValue(MatchesButtonProperty, value);
        public static bool GetMatchesButton(AvaloniaObject host) => host.GetValue(MatchesButtonProperty);

        // The least width of the card of an UnderButton popup, from a token of the use. NaN gives PopupMinWidth.
        public static readonly AttachedProperty<double> LeastWidthProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, double>("LeastWidth", typeof(PopupWidth), double.NaN);

        public static void SetLeastWidth(AvaloniaObject host, double value) => host.SetValue(LeastWidthProperty, value);
        public static double GetLeastWidth(AvaloniaObject host) => host.GetValue(LeastWidthProperty);
    }
}
