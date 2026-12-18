// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Menus;

namespace CMiX.UI.Popups.Placement
{
    internal sealed class UnderCursorStrategy : PopupPlaceStrategy
    {
        public override PlacementResult Place(PlacementRequest request) => PopupPlacement.PlaceUnderCursor(request);

        public override Point? PositionToKeep(Point position) => position;

        public override bool OpensAtThePress => true;

        public override PopupAnchor AnchorOfPopup(Control target) => AnchorAtThePress(target);

        public override PopupAnchor AnchorOfFlyout(Control target) => AnchorAtThePress(target);

        public override bool MovesByItsTitle => true;

        public override Control? AnchorEntryOf(Control content, PopupAnchor anchor) => anchor.AnchorEntry ?? MenuAnchor.EntryIn(content);

        // The middle of the anchor entry. With no anchor entry, the middle of the card.
        public override double EntryOffset(Control? entry, Control content, Size card, Thickness shadow)
        {
            if (entry?.TranslatePoint(new Point(0, entry.Bounds.Height / 2), content) is { } middle)
                return middle.Y - shadow.Top;

            return card.Height / 2;
        }

        // The press on the target, else the middle of the focused control.
        private static PopupAnchor AnchorAtThePress(Control target) => PopupAnchor.Point(PopupAnchoring.TakePressPoint(target), null, target);
    }
}
