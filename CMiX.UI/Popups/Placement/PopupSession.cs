// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Placement
{
    // One open popup at a place. It keeps the anchor, the bounds and the side of the open, and Dispose takes back all that it set.
    internal sealed class PopupSession : IDisposable
    {
        private readonly PopupSource source;
        private readonly PopupPlace place;
        private readonly PopupAnchor anchor;
        private readonly Control target;
        private readonly Rect anchorRect;
        private readonly Rect bounds;
        private readonly double gap;
        private readonly double margin;
        private readonly Thickness shadow;

        private PopupSide? lockedSide;
        private PlacementRequest? used;
        private double? settledOffset;
        private Popup? followed;
        private Control? followedChild;
        private Control? joinedButton;

        // The side that the popup, its child, its card and its button show. A new child shows the side again.
        private PopupSide? shownSide;

        // The position that the card keeps until the close: set when a popup UnderCursor settles, changed by a move of its title.
        private Point? keptAt;

        private PopupSession(PopupSource source, PopupPlace place, PopupAnchor anchor, Control target, Rect anchorRect, Rect bounds,
            double gap, double margin, Thickness shadow)
        {
            this.source = source;
            this.place = place;
            this.anchor = anchor;
            this.target = target;
            this.anchorRect = anchorRect;
            this.bounds = bounds;
            this.gap = gap;
            this.margin = margin;
            this.shadow = shadow;
        }

        // The last result. It is null before the popup is placed.
        public PlacementResult? Last { get; private set; }

        // The popup that shows the card. It is null until the popup has its content.
        public Popup? Popup => followed;

        // Reads the anchor, the bounds and the gap once, when the popup opens.
        public static PopupSession Open(PopupSource source, PopupPlace place, PopupAnchor anchor, Control target, double margin, Thickness shadow)
        {
            var anchorRect = AnchorRectOf(place, anchor, target);
            var bounds = PopupAnchoring.WorkingAreaOf(anchor.ScreenOf(target));
            var gap = GapOf(source, place, target);
            return new PopupSession(source, place, anchor, target, anchorRect, bounds, gap, margin, shadow);
        }

        // Places the card of a popup of a size. The side is chosen once, when the card has a size.
        public PlacementResult Place(Size popupSize)
        {
            var popup = source.Popup;
            var card = new Size(
                Math.Max(0, popupSize.Width - shadow.Left - shadow.Right),
                Math.Max(0, popupSize.Height - shadow.Top - shadow.Bottom));
            var request = new PlacementRequest(anchorRect, card, bounds, PopupSide.Bottom, gap, margin,
                AnchorEntryOffset: settledOffset ?? EntryOffset(popup?.Child, card), LockedSide: lockedSide,
                Alignment: PopupAnchoring.GetAlignment(source.Options));
            var result = PopupPlacement.Place(place, request);
            if (lockedSide == null && card.Height > 0)
                lockedSide = result.Side;

            if (keptAt is { } at)
                result = result with { Position = KeepInside(at, card, result) };
            else if (place == PopupPlace.UnderCursor && settledOffset != null)
                keptAt = result.Position;

            used = request;
            Last = result;
            Show(result);
            return result;
        }

        public void OnOpened()
        {
            if (Last is { } result)
                Show(result);

            SettleTheEntryOffset();
        }

        // Moves the open card by a distance in the coordinates of the window of the target, and places it again. The side does not change.
        // The move starts at the shown position, so a move back from an edge starts at once.
        public void MoveBy(Vector distance)
        {
            if (Last is not { } last || used is not { } request)
                return;

            keptAt = KeepInside(last.Position + distance, request.Card, last);
            if (followed != null)
                PlaceAgain(followed);
        }

        public void Dispose()
        {
            if (followed != null)
            {
                followed.ClearValue(PopupAnchoring.SideProperty);
                followed.ClearValue(PopupAnchoring.JoinedSideProperty);
            }

            if (followedChild != null)
            {
                followedChild.ClearValue(PopupAnchoring.SideProperty);
                followedChild.ClearValue(PopupAnchoring.JoinedSideProperty);
                followedChild.ClearValue(Layoutable.MaxHeightProperty);
                followedChild.ClearValue(Layoutable.MinWidthProperty);
                followedChild.ClearValue(Layoutable.MaxWidthProperty);
                if (PopupDecorations.CardOf(followedChild) is { } card)
                {
                    card.ClearValue(PopupAnchoring.SideProperty);
                    card.ClearValue(PopupAnchoring.JoinedSideProperty);
                }
            }

            if (joinedButton != null)
            {
                joinedButton.ClearValue(PopupAnchoring.JoinedSideProperty);
                joinedButton.Classes.Remove(TogglePopup.DropdownUpClass);
                joinedButton = null;
            }

            Unfollow();
            shownSide = null;
            lockedSide = null;
            used = null;
            settledOffset = null;
            keptAt = null;
            Last = null;
        }

        // The width and the title are set once on each child. The side is shown when it is new. The height and the tip follow each place.
        private void Show(PlacementResult result)
        {
            var popup = source.Popup;
            if (popup?.Child is Control child && child != followedChild)
                Follow(popup, child);

            if (shownSide != result.Side)
                ShowSide(result.Side);

            if (followedChild == null)
                return;

            // The most height goes to the child, so a ScrollViewer inside can scroll.
            var maxHeight = result.MaxHeight + shadow.Top + shadow.Bottom;
            if (!followedChild.MaxHeight.Equals(maxHeight))
                followedChild.MaxHeight = maxHeight;

            PopupDecorations.GiveTip(followedChild, result, source.Options);
        }

        private void Follow(Popup popup, Control child)
        {
            Unfollow();
            followed = popup;
            followedChild = child;
            child.LayoutUpdated += OnLayoutUpdated;
            PopupDecorations.ApplyWidth(child, place, anchorRect, source.Options, shadow);
            PopupDecorations.GiveTitle(child, source.Options);
            shownSide = null;
        }

        // Gives the side to the button, the popup, its child and its card. The button shows the join: the class DropdownUpClass while
        // the card is above it.
        private void ShowSide(PopupSide side)
        {
            var joined = JoinedSideOf(side);
            shownSide = side;
            joinedButton = target;
            PopupAnchoring.SetJoinedSide(target, joined);
            if (joined == PopupSide.Top)
                target.Classes.Add(TogglePopup.DropdownUpClass);
            else
                target.Classes.Remove(TogglePopup.DropdownUpClass);

            if (followed == null || followedChild == null)
                return;

            PopupAnchoring.SetSide(followed, side);
            PopupAnchoring.SetJoinedSide(followed, joined);
            PopupAnchoring.SetSide(followedChild, side);
            PopupAnchoring.SetJoinedSide(followedChild, joined);
            if (PopupDecorations.CardOf(followedChild) is { } card)
            {
                PopupAnchoring.SetSide(card, side);
                PopupAnchoring.SetJoinedSide(card, joined);
            }
        }

        private void Unfollow()
        {
            if (followedChild != null)
                followedChild.LayoutUpdated -= OnLayoutUpdated;

            followed = null;
            followedChild = null;
        }

        private void OnLayoutUpdated(object? sender, EventArgs e) => SettleTheEntryOffset();

        // The offset of the anchor entry is known only after the first arrange of the content. Then it is kept until the close, so a scroll,
        // a filter or a collapsed group moves the entries and not the card. A changed offset places the popup once more.
        // A popup UnderCursor then keeps its position, so a card that gets shorter does not move to the pointer.
        private void SettleTheEntryOffset()
        {
            if (settledOffset != null || used is not { } request || followed == null)
                return;

            if (followedChild is not { IsArrangeValid: true } child || request.Card.Height <= 0)
                return;

            settledOffset = EntryOffset(child, request.Card);
            child.LayoutUpdated -= OnLayoutUpdated;
            if (!settledOffset.Value.Equals(request.AnchorEntryOffset))
                PlaceAgain(followed);
            else if (place == PopupPlace.UnderCursor && keptAt == null && Last is { } last)
                keptAt = last.Position;
        }

        // Moves the card into the bounds, with the height that it shows.
        private Point KeepInside(Point position, Size card, PlacementResult result) =>
            PopupPlacement.KeepInside(position, new Size(card.Width, Math.Min(card.Height, result.MaxHeight)), bounds, margin);

        // The distance from the top of the card to the anchor entry: to its middle for UnderCursor, to the top of the first entry for BesideEntry.
        // The first entry of a BesideEntry card is a control with PopupPressDrag.IsEntry or a search field. The other places have no anchor entry.
        private double EntryOffset(Control? content, Size card)
        {
            if (content == null || place is PopupPlace.UnderButton or PopupPlace.CenterOfWindow)
                return 0;

            if (place == PopupPlace.BesideEntry)
            {
                var first = content.GetVisualDescendants().OfType<Control>().FirstOrDefault(entry => entry.IsVisible && (PopupPressDrag.GetIsEntry(entry) || entry is TextBox));
                if (first?.TranslatePoint(default, content) is { } top)
                    return top.Y - shadow.Top;

                return 0;
            }

            var anchorEntry = anchor.AnchorEntry ?? MenuAnchor.EntryIn(content);
            if (anchorEntry?.TranslatePoint(new Point(0, anchorEntry.Bounds.Height / 2), content) is { } middle)
                return middle.Y - shadow.Top;

            return card.Height / 2;
        }

        // Only UnderButton is joined to its button. A card with a tip is apart from its button, so it keeps all its corners.
        private PopupSide? JoinedSideOf(PopupSide side)
        {
            if (place == PopupPlace.UnderButton && !PopupDecorations.ShowsTip(source.Options))
                return side;

            return null;
        }

        // CenterOfWindow opens in the middle of the window of the anchor. The other places open at the anchor.
        private static Rect AnchorRectOf(PopupPlace place, PopupAnchor anchor, Control target)
        {
            if (place == PopupPlace.CenterOfWindow)
                return WindowAreaOf(anchor.ScreenOf(target));

            return anchor.RectFor(target);
        }

        // The client area of the window under a control, in the coordinates of the top level of the control. For a control in a popup,
        // it is the window that opened the popup.
        private static Rect WindowAreaOf(Visual visual)
        {
            var top = TopLevel.GetTopLevel(visual);
            var window = OutsideClick.WindowOf(top);
            if (top == null || window == null)
                return default;

            if (window == top)
                return new Rect(top.ClientSize);

            return new Rect(top.PointToClient(window.PointToScreen(default)), window.ClientSize);
        }

        // A card with a tip is the depth of the tip away from its anchor, so the tip touches the anchor. Else UnderButton is joined to its
        // button, and the other places touch their anchor.
        private static double GapOf(PopupSource source, PopupPlace place, Control target)
        {
            if (PopupDecorations.ShowsTip(source.Options))
                return PopupTip.Depth;

            if (place == PopupPlace.UnderButton)
                return ThemeResource.Get(target, "SpacingStitched", 0d);

            return 0;
        }

        // A change of the placement rectangle makes Avalonia call the placement callback. The custom placement does not read it.
        private static void PlaceAgain(Popup popup)
        {
            var rect = popup.PlacementRect;
            if (rect == null)
                popup.PlacementRect = default(Rect);
            else
                popup.PlacementRect = null;

            popup.PlacementRect = rect;
        }
    }
}
