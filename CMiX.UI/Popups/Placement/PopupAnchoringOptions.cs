// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Popups.Placement
{
    // The attached properties of PopupAnchoring. The XAML and the code use them through PopupAnchoring.
    internal static class PopupAnchoringOptions
    {
        // The side of the anchor where the card of a popup is, on the popup and on its child. A frame and a toggle read it.
        public static readonly AttachedProperty<PopupSide> SideProperty =
            AvaloniaProperty.RegisterAttached<Control, PopupSide>("Side", typeof(PopupAnchoringOptions), PopupSide.Bottom);

        public static void SetSide(Control control, PopupSide value) => control.SetValue(SideProperty, value);
        public static PopupSide GetSide(Control control) => control.GetValue(SideProperty);

        // The side of the button where an UnderButton card is joined, on the popup, its child and the button. A frame and a toggle read it.
        // It is null for the other places and while the popup is closed.
        public static readonly AttachedProperty<PopupSide?> JoinedSideProperty =
            AvaloniaProperty.RegisterAttached<Control, PopupSide?>("JoinedSide", typeof(PopupAnchoringOptions));

        public static void SetJoinedSide(Control control, PopupSide? value) => control.SetValue(JoinedSideProperty, value);
        public static PopupSide? GetJoinedSide(Control control) => control.GetValue(JoinedSideProperty);

        // The place of a popup or of a flyout, for a style setter or the XAML of a view. The anchor is the placement target, as a button.
        // A flyout UnderCursor opens on the point of the press on its button. A key gives no press, so it opens on the middle of the focused control.
        public static readonly AttachedProperty<PopupPlace?> PlaceProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, PopupPlace?>("Place", typeof(PopupAnchoringOptions));

        public static void SetPlace(AvaloniaObject host, PopupPlace? value) => host.SetValue(PlaceProperty, value);
        public static PopupPlace? GetPlace(AvaloniaObject host) => host.GetValue(PlaceProperty);

        // The edge of the button that an UnderButton card lines up with. Set it on the popup, the flyout or the context menu.
        public static readonly AttachedProperty<PopupAlignment> AlignmentProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, PopupAlignment>("Alignment", typeof(PopupAnchoringOptions));

        public static void SetAlignment(AvaloniaObject host, PopupAlignment value) => host.SetValue(AlignmentProperty, value);
        public static PopupAlignment GetAlignment(AvaloniaObject host) => host.GetValue(AlignmentProperty);
    }
}
