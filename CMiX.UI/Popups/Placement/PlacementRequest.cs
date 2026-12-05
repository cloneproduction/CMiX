// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.UI.Popups.Placement
{
    // What the rule needs to place a card, in the coordinates of the window, in device independent pixels.
    internal readonly record struct PlacementRequest(
        // What the card stays away from: a control or an entry.
        Rect Anchor,
        // The size of the visible card, without the room of the shadow.
        Size Card,
        // The room that the card may use, such as the working area of a screen.
        Rect Bounds,
        PopupSide Side,
        // The space between the anchor and the card.
        double Gap = 8,
        // The least space between the card and the edge of the bounds.
        double Margin = 8,
        // The x (top or bottom card) or the y (left or right card) on the anchor that the card and its tip follow. Null: the middle of the anchor.
        double? Along = null,
        // The distance from the start of the card to the point that lines up with Along. Null: the middle of the card.
        double? AlignOffset = null,
        // The least distance between the tip and a corner of the card.
        double TipInset = 6,
        // From the top of the card to the middle of the anchor entry (UnderCursor), or to the top of the first entry (BesideEntry).
        double AnchorEntryOffset = 0,
        // The side chosen on open. When it is set, the side is not chosen again.
        PopupSide? LockedSide = null,
        // The edge of the button that the card lines up with (UnderButton).
        PopupAlignment Alignment = PopupAlignment.Start);
}
