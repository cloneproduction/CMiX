// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.UI.Popups.Placement
{
    // Where the card goes. Position is the top left corner of the card. Side is the side of the anchor where the card is, after a flip.
    // TipOffset is the distance from the start of the tip edge (the left or the top of the card) to the tip.
    // MaxHeight is the most height of the card that fits on the side. Infinity means no limit.
    public readonly record struct PlacementResult(Point Position, PopupSide Side, double TipOffset, bool Flipped, double MaxHeight = double.PositiveInfinity)
    {
        // The edge of the card where the tip is. It faces the anchor.
        public PopupSide TipEdge => Side switch
        {
            PopupSide.Bottom => PopupSide.Top,
            PopupSide.Top => PopupSide.Bottom,
            PopupSide.Right => PopupSide.Left,
            _ => PopupSide.Right,
        };
    }
}
