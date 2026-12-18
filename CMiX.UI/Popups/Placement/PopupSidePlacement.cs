// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Popups.Placement
{
    // The place of a card on one side of its anchor.
    internal abstract class PopupSidePlacement
    {
        private static readonly PopupSidePlacement Top = new PopupSidePlacementTop();
        private static readonly PopupSidePlacement Bottom = new PopupSidePlacementBottom();
        private static readonly PopupSidePlacement Left = new PopupSidePlacementLeft();
        private static readonly PopupSidePlacement Right = new PopupSidePlacementRight();

        public static PopupSidePlacement Of(PopupSide side) => side switch
        {
            PopupSide.Top => Top,
            PopupSide.Bottom => Bottom,
            PopupSide.Right => Right,
            _ => Left,
        };

        // The space between the anchor and the margin of the bounds on this side, after the gap.
        public abstract double Room(PlacementRequest request);

        // Where the card starts across the anchor, for a card of this length across the anchor.
        public abstract double CardStart(PlacementRequest request, double length);

        private sealed class PopupSidePlacementTop : PopupSidePlacement
        {
            public override double Room(PlacementRequest request) =>
                request.Anchor.Top - request.Gap - (request.Bounds.Top + request.Margin);

            public override double CardStart(PlacementRequest request, double length) =>
                request.Anchor.Top - request.Gap - length;
        }

        private sealed class PopupSidePlacementBottom : PopupSidePlacement
        {
            public override double Room(PlacementRequest request) =>
                request.Bounds.Bottom - request.Margin - (request.Anchor.Bottom + request.Gap);

            public override double CardStart(PlacementRequest request, double length) =>
                request.Anchor.Bottom + request.Gap;
        }

        private sealed class PopupSidePlacementLeft : PopupSidePlacement
        {
            public override double Room(PlacementRequest request) =>
                request.Anchor.Left - request.Gap - (request.Bounds.Left + request.Margin);

            public override double CardStart(PlacementRequest request, double length) =>
                request.Anchor.Left - request.Gap - length;
        }

        private sealed class PopupSidePlacementRight : PopupSidePlacement
        {
            public override double Room(PlacementRequest request) =>
                request.Bounds.Right - request.Margin - (request.Anchor.Right + request.Gap);

            public override double CardStart(PlacementRequest request, double length) =>
                request.Anchor.Right + request.Gap;
        }
    }
}
