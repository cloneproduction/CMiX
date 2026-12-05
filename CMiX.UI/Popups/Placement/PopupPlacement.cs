// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;

namespace CMiX.UI.Popups.Placement
{
    // The one rule that places a card next to an anchor, for the tooltips and the panels. It has no UI in it, so a test can check numbers.
    // The card goes on the wanted side, Gap away from the anchor. When it does not fit there it goes on the opposite side. When it fits on
    // neither side it goes on the side with more room. Along the side, the card follows the point Along and stops at the margin.
    // The tip keeps pointing at Along, inside the inset of the corners.
    internal static class PopupPlacement
    {
        public static PlacementResult Place(PlacementRequest request)
        {
            var side = request.Side;
            var flipped = false;
            if (Room(request, side) < CrossSize(request, side))
            {
                var opposite = Opposite(side);
                if (Room(request, opposite) >= CrossSize(request, opposite) || Room(request, opposite) > Room(request, side))
                {
                    side = opposite;
                    flipped = true;
                }
            }

            var vertical = side is PopupSide.Top or PopupSide.Bottom;
            var anchor = request.Anchor;
            var card = request.Card;
            var bounds = request.Bounds;

            var cross = side switch
            {
                PopupSide.Bottom => anchor.Bottom + request.Gap,
                PopupSide.Top => anchor.Top - request.Gap - card.Height,
                PopupSide.Right => anchor.Right + request.Gap,
                _ => anchor.Left - request.Gap - card.Width,
            };
            cross = vertical
                ? Limit(cross, bounds.Top + request.Margin, bounds.Bottom - request.Margin - card.Height)
                : Limit(cross, bounds.Left + request.Margin, bounds.Right - request.Margin - card.Width);

            var length = vertical ? card.Width : card.Height;
            var target = request.Along ?? (vertical ? anchor.Center.X : anchor.Center.Y);
            var start = target - (request.AlignOffset ?? length / 2);
            start = vertical
                ? Limit(start, bounds.Left + request.Margin, bounds.Right - request.Margin - length)
                : Limit(start, bounds.Top + request.Margin, bounds.Bottom - request.Margin - length);

            var tip = TipAt(target - start, length, request.TipInset);

            var position = vertical ? new Point(start, cross) : new Point(cross, start);
            return new PlacementResult(position, side, tip, flipped);
        }

        // Places the card of a popup at one of the places. The tooltips use the rule above.
        public static PlacementResult Place(PopupPlace place, PlacementRequest request) => place switch
        {
            PopupPlace.UnderButton => PlaceUnderButton(request),
            PopupPlace.BesideEntry => PlaceBesideEntry(request),
            PopupPlace.CenterOfWindow => PlaceCenterOfWindow(request),
            _ => PlaceUnderCursor(request),
        };

        // The anchor is the window. The middle of the card goes on the middle of the window, as UnderCursor with the middle of the card
        // as the anchor entry.
        private static PlacementResult PlaceCenterOfWindow(PlacementRequest request) =>
            PlaceUnderCursor(request with { AnchorEntryOffset = Math.Min(request.Card.Height, InnerHeight(request)) / 2 });

        // The middle of the anchor entry goes on the point, the card is centered on it, then slides into the bounds. It never flips.
        // A point in the margin keeps the card on the point, so the cursor stays inside the card.
        private static PlacementResult PlaceUnderCursor(PlacementRequest request)
        {
            var point = request.Anchor.Center;
            var card = request.Card;
            var bounds = request.Bounds;
            var maxHeight = InnerHeight(request);
            var height = Math.Min(card.Height, maxHeight);

            var x = Limit(point.X - card.Width / 2, bounds.Left + request.Margin, bounds.Right - request.Margin - card.Width);
            var y = Limit(point.Y - request.AnchorEntryOffset, bounds.Top + request.Margin, bounds.Bottom - request.Margin - height);
            x = KeepOnPoint(x, card.Width, point.X, bounds.Left, bounds.Right);
            y = KeepOnPoint(y, height, point.Y, bounds.Top, bounds.Bottom);
            return new PlacementResult(new Point(x, y), PopupSide.Bottom, 0, false, maxHeight);
        }

        // Moves a card into the bounds, Margin away from each edge. When the card is larger than the bounds, its top left edge stays inside.
        public static Point KeepInside(Point position, Size card, Rect bounds, double margin) => new(
            Limit(position.X, bounds.Left + margin, bounds.Right - margin - card.Width),
            Limit(position.Y, bounds.Top + margin, bounds.Bottom - margin - card.Height));

        // Moves the start of a card that fits in the bounds, so the point is on the card. The card stays in the bounds.
        private static double KeepOnPoint(double start, double length, double point, double least, double greatest)
        {
            if (length > greatest - least)
                return start;

            return Limit(Limit(start, point - length, point), least, greatest - length);
        }

        // Below the button, or above it when there is no room below and more room above. The card slides sideways only.
        // The tip points at the middle of the button.
        private static PlacementResult PlaceUnderButton(PlacementRequest request)
        {
            var side = PopupSide.Bottom;
            if (request.LockedSide is PopupSide.Top or PopupSide.Bottom)
            {
                side = request.LockedSide.Value;
            }
            else if (Room(request, PopupSide.Bottom) < request.Card.Height && Room(request, PopupSide.Top) > Room(request, PopupSide.Bottom))
            {
                side = PopupSide.Top;
            }

            var anchor = request.Anchor;
            var card = request.Card;
            var bounds = request.Bounds;
            var maxHeight = Math.Max(0, Room(request, side));
            var height = Math.Min(card.Height, maxHeight);

            var y = anchor.Bottom + request.Gap;
            if (side == PopupSide.Top)
                y = anchor.Top - request.Gap - height;

            var x = anchor.Left;
            if (request.Alignment == PopupAlignment.End)
                x = anchor.Right - card.Width;
            x = Limit(x, bounds.Left + request.Margin, bounds.Right - request.Margin - card.Width);
            var tip = TipAt(anchor.Center.X - x, card.Width, request.TipInset);

            return new PlacementResult(new Point(x, y), side, tip, side != PopupSide.Bottom, maxHeight);
        }

        // On the right of the entry, or on the left when there is no room on the right and more on the left. The card slides vertically.
        // The top of the first entry of the card lines up with the top of the entry. The tip points at the middle of the entry.
        private static PlacementResult PlaceBesideEntry(PlacementRequest request)
        {
            var side = PopupSide.Right;
            if (request.LockedSide is PopupSide.Left or PopupSide.Right)
            {
                side = request.LockedSide.Value;
            }
            else if (Room(request, PopupSide.Right) < request.Card.Width && Room(request, PopupSide.Left) > Room(request, PopupSide.Right))
            {
                side = PopupSide.Left;
            }

            var anchor = request.Anchor;
            var card = request.Card;
            var bounds = request.Bounds;
            var maxHeight = InnerHeight(request);
            var height = Math.Min(card.Height, maxHeight);

            var x = anchor.Right + request.Gap;
            if (side == PopupSide.Left)
                x = anchor.Left - request.Gap - card.Width;
            x = Limit(x, bounds.Left + request.Margin, bounds.Right - request.Margin - card.Width);
            var y = Limit(anchor.Top - request.AnchorEntryOffset, bounds.Top + request.Margin, bounds.Bottom - request.Margin - height);
            var tip = TipAt(anchor.Center.Y - y, height, request.TipInset);

            return new PlacementResult(new Point(x, y), side, tip, side != PopupSide.Right, maxHeight);
        }

        // The offset of the tip along its edge, inside the inset of the corners of the edge.
        private static double TipAt(double offset, double length, double tipInset)
        {
            var inset = Math.Min(tipInset, length / 2);
            return Limit(offset, inset, length - inset);
        }

        // The height of the bounds inside the margins.
        private static double InnerHeight(PlacementRequest request) =>
            Math.Max(0, request.Bounds.Height - 2 * request.Margin);

        // The space between the anchor and the margin of the bounds, on one side, after the gap.
        private static double Room(PlacementRequest request, PopupSide side) => side switch
        {
            PopupSide.Bottom => request.Bounds.Bottom - request.Margin - (request.Anchor.Bottom + request.Gap),
            PopupSide.Top => request.Anchor.Top - request.Gap - (request.Bounds.Top + request.Margin),
            PopupSide.Right => request.Bounds.Right - request.Margin - (request.Anchor.Right + request.Gap),
            _ => request.Anchor.Left - request.Gap - (request.Bounds.Left + request.Margin),
        };

        // The size of the card across the anchor: its height above or below, its width at the side.
        private static double CrossSize(PlacementRequest request, PopupSide side) =>
            side is PopupSide.Top or PopupSide.Bottom ? request.Card.Height : request.Card.Width;

        private static PopupSide Opposite(PopupSide side) => side switch
        {
            PopupSide.Top => PopupSide.Bottom,
            PopupSide.Bottom => PopupSide.Top,
            PopupSide.Left => PopupSide.Right,
            _ => PopupSide.Left,
        };

        // A value between the least and the greatest. When the room is too small, the least wins.
        private static double Limit(double value, double least, double greatest) =>
            greatest < least ? least : Math.Min(Math.Max(value, least), greatest);
    }
}
