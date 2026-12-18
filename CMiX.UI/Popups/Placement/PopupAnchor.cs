// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Popups.Placement
{
    // What a popup opens at: a point, a button, or an entry of a card. PopupAnchoring reads the rectangle once, when the popup opens.
    // The rectangle is in the coordinates of the window, in device independent pixels.
    public sealed class PopupAnchor
    {
        private readonly Point? point;
        private readonly Control? control;
        private readonly Control? card;

        private PopupAnchor(Point? point, Control? control, Control? card, Control? anchorEntry)
        {
            this.point = point;
            this.control = control;
            this.card = card;
            AnchorEntry = anchorEntry;
        }

        // The entry of the popup that goes on the point (UnderCursor). When it is null, the entry of MenuAnchor is used.
        public Control? AnchorEntry { get; }

        // The button or the entry that the popup opens at. It is null for a point without a target.
        public Control? Target => control;

        // A point in the coordinates of the window of the placement target, such as the pointer of a right press.
        public static PopupAnchor Point(Point point, Control? anchorEntry) => new(point, null, null, anchorEntry);

        // A point with the control that a flyout opens at. The target gives the screen of the popup. The card still goes on the point.
        public static PopupAnchor Point(Point point, Control? anchorEntry, Control target) => new(point, target, null, anchorEntry);

        public static PopupAnchor Button(Control button) => new(null, button, null, null);

        // The anchor is as tall as the entry and as wide as the card that holds the entry.
        public static PopupAnchor Entry(Control entry, Control card) => new(null, entry, card, null);

        // The rectangle of the anchor. A point anchor uses the window of the target.
        public Rect RectFor(Visual target)
        {
            if (point is { } at)
                return new Rect(at, default(Size));

            var rect = PopupAnchoring.RectOf(control!);
            if (card is null)
                return rect;

            var cardRect = PopupAnchoring.RectOf(card);
            return new Rect(cardRect.Left, rect.Top, cardRect.Width, rect.Height);
        }

        // The control whose screen gives the bounds of the popup.
        internal Visual ScreenOf(Visual target)
        {
            if (control is not null)
                return control;

            return target;
        }
    }
}
