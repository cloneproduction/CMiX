// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Placement
{
    // The behavior of one popup place.
    internal abstract class PopupPlaceStrategy
    {
        private static readonly PopupPlaceStrategy UnderCursor = new UnderCursorStrategy();
        private static readonly PopupPlaceStrategy UnderButton = new UnderButtonStrategy();
        private static readonly PopupPlaceStrategy BesideEntry = new BesideEntryStrategy();
        private static readonly PopupPlaceStrategy CenterOfWindow = new CenterOfWindowStrategy();

        public static PopupPlaceStrategy Of(PopupPlace place) => place switch
        {
            PopupPlace.UnderButton => UnderButton,
            PopupPlace.BesideEntry => BesideEntry,
            PopupPlace.CenterOfWindow => CenterOfWindow,
            _ => UnderCursor,
        };

        // The card joins its button and shows the join, when it has no tip.
        public virtual bool JoinsItsButton => false;

        public abstract PlacementResult Place(PlacementRequest request);

        // The rectangle that the card opens at.
        public virtual Rect AnchorRectOf(PopupAnchor anchor, Control target) => anchor.RectFor(target);

        // The gap between the card and its anchor, for a card with no tip.
        public virtual double GapOf(Control target) => 0;

        // The position that the card keeps until the close, when the open is complete.
        public virtual Point? PositionToKeep(Point position) => null;

        // The entry that the card puts on its anchor.
        public virtual Control? AnchorEntryOf(Control content, PopupAnchor anchor) => null;

        // The distance from the top of the card to the anchor entry.
        public virtual double EntryOffset(Control? entry, Control content, Size card, Thickness shadow) => 0;

        // The width of the card, from PopupMinWidth to PopupMaxWidth (see PopupWidth).
        public virtual PopupWidthLimits WidthLimitsOf(Control child, Rect? anchor, AvaloniaObject? options) =>
            new(ThemeResource.Get(child, "PopupMinWidth", 0d), ThemeResource.Get(child, "PopupMaxWidth", double.PositiveInfinity));

        // The card opens at the press on its button.
        public virtual bool OpensAtThePress => false;

        // The anchor of a popup that the use gives no anchor.
        public virtual PopupAnchor AnchorOfPopup(Control target) => PopupAnchor.Button(target);

        // The anchor of a flyout on its open.
        public virtual PopupAnchor AnchorOfFlyout(Control target) => PopupAnchor.Button(target);

        // A drag of the title moves the card.
        public virtual bool MovesByItsTitle => false;
    }
}
