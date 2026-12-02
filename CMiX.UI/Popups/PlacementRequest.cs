// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.UI.Popups
{
    // What the rule needs to place a card. Every value is in the same coordinates, in device independent pixels.
    // Anchor is what the card stays away from: a control or a row. Card is the size of the visible card, without the room of the shadow.
    // Bounds is the room that the card may use, such as the working area of a screen. Gap is the space between the anchor and the card.
    // Margin is the least space between the card and the edge of the bounds.
    // Along is the point on the anchor that the card and its tip follow: for a bottom or top card it is an x, for a left or right card
    // it is a y. When it is null, the middle of the anchor is used (the pointer gives a value for a tooltip).
    // AlignOffset is the distance from the start of the card to the point of the card that lines up with Along. When it is null,
    // the middle of the card lines up. TipInset is the least distance between the tip and a corner of the card.
    // AnchorRowOffset is the distance from the top of the card to the middle of the anchor row (UnderCursor), or to the top of
    // the first row (BesideRow).
    // LockedSide is the side chosen on open. When it is set, the side is not chosen again. Alignment is the edge of the button
    // that the card lines up with (UnderButton).
    public readonly record struct PlacementRequest(
        Rect Anchor,
        Size Card,
        Rect Bounds,
        PopupSide Side,
        double Gap = 8,
        double Margin = 8,
        double? Along = null,
        double? AlignOffset = null,
        double TipInset = 6,
        double AnchorRowOffset = 0,
        PopupSide? LockedSide = null,
        PopupAlignment Alignment = PopupAlignment.Start);
}
