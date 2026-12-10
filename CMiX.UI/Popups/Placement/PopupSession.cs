// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Placement
{
    // One open popup at a place. It keeps the anchor, the bounds and the side of the open, and the close rules (the options are in
    // PopupClose). Dispose takes back all that it set.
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
        private readonly CloseRules closeRules;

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
            closeRules = new CloseRules(source);
        }

        // The last result. It is null before the popup is placed.
        public PlacementResult? Last { get; private set; }

        // The popup that shows the card. It is null until the popup has its content.
        public Popup? Popup => followed;

        // The place of the session, as UnderCursor.
        public PopupPlace PlaceUsed => place;

        // The host that holds the options of the place: the Popup, the flyout or the context menu.
        public AvaloniaObject Options => source.Options;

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
            closeRules.Start();
            if (closeRules.Hosted is { } hosted)
                PopupSessions.Link(hosted, this);
        }

        // The popup closed: its child popups close too, and the focus goes back to its opener.
        public void OnClosed()
        {
            var hosted = closeRules.Hosted;
            ClearPlacement();
            closeRules.OnClosed();
            Unlink(hosted);
        }

        // Closes the popup through its host: a flyout hides, a menu closes.
        public void Close() => source.Close();

        public void StartPointerAway() => closeRules.StartPointerAway();

        // A press outside ended an edit of the popup (see OutsideClick). Only the next press outside closes the popup.
        public void StopPointerAway() => closeRules.StopPointerAway();

        // Moves the open card by a distance in the coordinates of the window of the target, and places it again. The side does not change.
        // The move starts at the shown position, so a move back from an edge starts at once.
        public void MoveBy(Vector distance)
        {
            if (Last is not { } last || used is not { } request)
                return;

            SettleAsShown();
            keptAt = KeepInside(last.Position + distance, request.Card, last);
            if (followed != null)
                PlaceAgain(followed);
        }

        public void Dispose()
        {
            var hosted = closeRules.Hosted;
            ClearPlacement();
            closeRules.Stop();
            Unlink(hosted);
        }

        private void Unlink(Popup? hosted)
        {
            if (hosted != null)
                PopupSessions.Unlink(hosted, this);
        }

        private void ClearPlacement()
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
            child.AddHandler(InputElement.PointerWheelChangedEvent, StopWheel, RoutingStrategies.Bubble);
            StartFollowing(child);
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
            {
                StopFollowing(followedChild);
                followedChild.RemoveHandler(InputElement.PointerWheelChangedEvent, StopWheel);
            }

            followed = null;
            followedChild = null;
        }

        // A wheel that the popup does not use stops at the popup, so the panel behind it does not scroll.
        private static void StopWheel(object? sender, PointerWheelEventArgs e) => e.Handled = true;

        private void OnLayoutUpdated(object? sender, EventArgs e) => SettleTheEntryOffset();

        private void OnUserInput(object? sender, RoutedEventArgs e) => SettleAsShown();

        private void StartFollowing(Control child)
        {
            child.LayoutUpdated += OnLayoutUpdated;
            child.AddHandler(InputElement.PointerPressedEvent, OnUserInput, RoutingStrategies.Tunnel, handledEventsToo: true);
            child.AddHandler(InputElement.PointerWheelChangedEvent, OnUserInput, RoutingStrategies.Tunnel, handledEventsToo: true);
            child.AddHandler(InputElement.KeyDownEvent, OnUserInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        private void StopFollowing(Control child)
        {
            child.LayoutUpdated -= OnLayoutUpdated;
            child.RemoveHandler(InputElement.PointerPressedEvent, OnUserInput);
            child.RemoveHandler(InputElement.PointerWheelChangedEvent, OnUserInput);
            child.RemoveHandler(InputElement.KeyDownEvent, OnUserInput);
        }

        // The offset of the anchor entry is kept when the open is complete. Then a scroll, a filter or a collapsed group moves the entries
        // and not the card. A changed offset places the popup once more. Until then the card follows the anchor entry.
        // A popup UnderCursor then keeps its position, so a card that gets shorter does not move to the pointer.
        private void SettleTheEntryOffset()
        {
            if (settledOffset != null || used is not { } request || followed == null || followedChild is not { } child)
                return;

            if (!IsOpenComplete(child, request))
            {
                if (!EntryOffset(child, request.Card).Equals(request.AnchorEntryOffset))
                    PlaceAgain(followed);

                return;
            }

            settledOffset = EntryOffset(child, request.Card);
            StopFollowing(child);
            if (!settledOffset.Value.Equals(request.AnchorEntryOffset))
                PlaceAgain(followed);
            else if (place == PopupPlace.UnderCursor && keptAt == null && Last is { } last)
                keptAt = last.Position;
        }

        // A press, a scroll, a key or a move of the user ends the open: the card keeps the offset and the position that it shows.
        private void SettleAsShown()
        {
            if (settledOffset != null || used is not { } request)
                return;

            settledOffset = request.AnchorEntryOffset;
            if (followedChild != null)
                StopFollowing(followedChild);

            if (place == PopupPlace.UnderCursor && keptAt == null && Last is { } last)
                keptAt = last.Position;
        }

        // The open is complete when the popup has the size of the last place, and the anchor entry and its parents have their layout.
        private bool IsOpenComplete(Control child, PlacementRequest request)
        {
            if (request.Card.Height <= 0 || followed?.Host is not Visual host)
                return false;

            var placedWidth = request.Card.Width + shadow.Left + shadow.Right;
            var placedHeight = request.Card.Height + shadow.Top + shadow.Bottom;
            if (Math.Abs(host.Bounds.Width - placedWidth) > 0.5 || Math.Abs(host.Bounds.Height - placedHeight) > 0.5)
                return false;

            var laidOut = AnchorEntryOf(child)?.GetSelfAndVisualAncestors().TakeWhile(part => part != child) ?? Enumerable.Empty<Visual>();
            return laidOut.Append(child).OfType<Layoutable>().All(part => part.IsMeasureValid && part.IsArrangeValid);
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

            var anchorEntry = AnchorEntryOf(content);
            if (place == PopupPlace.BesideEntry)
            {
                if (anchorEntry?.TranslatePoint(default, content) is { } top)
                    return top.Y - shadow.Top;

                return 0;
            }

            if (anchorEntry?.TranslatePoint(new Point(0, anchorEntry.Bounds.Height / 2), content) is { } middle)
                return middle.Y - shadow.Top;

            return card.Height / 2;
        }

        // The entry that the card puts on its anchor: the first entry for BesideEntry, the anchor entry for UnderCursor. The other places have none.
        private Control? AnchorEntryOf(Control content)
        {
            if (place == PopupPlace.BesideEntry)
                return content.GetVisualDescendants().OfType<Control>().FirstOrDefault(entry => entry.IsVisible && (PopupPressDrag.GetIsEntry(entry) || entry is TextBox));

            if (place == PopupPlace.UnderCursor)
                return anchor.AnchorEntry ?? MenuAnchor.EntryIn(content);

            return null;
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
            var window = PopupSessions.WindowOf(top);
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

        // The close rules of the open popup: the pointer away, a pick, Escape, a click in another application, and the child popups.
        private sealed class CloseRules
        {
            private readonly PopupSource source;
            private readonly AvaloniaObject host;
            private readonly PointerAwayCloser closer;
            private readonly List<CloseRules> children = new();
            private CloseRules? parent;
            private Control? openedBy;
            private Control? watchedContent;
            private Window? watchedWindow;

            // A ContextMenu is not IsOpen yet when it raises Opened, so the rules keep their own state.
            private bool watching;

            public CloseRules(PopupSource source)
            {
                this.source = source;
                host = source.Options;
                closer = new PointerAwayCloser(() => PopupClose.GetPointerAwayDistance(host), () => PopupClose.GetClosesOnPointerAway(host),
                    () => source.Content, () => openedBy, Close, NearParts);
            }

            public Popup? Hosted { get; private set; }

            public void Start()
            {
                watching = true;
                openedBy = source.Opener;
                Hosted = source.Popup;
                parent = ParentOf(openedBy);
                parent?.children.Add(this);
                WatchContent();
                StartPointerAway();
                WatchWindow();
            }

            public void OnClosed()
            {
                foreach (var child in children.ToList())
                    child.Close();

                // The user types in the parent popup, such as a search field: the focus stays there.
                var parentHasFocus = parent?.source.Content is { IsKeyboardFocusWithin: true };
                Stop();
                if (!parentHasFocus)
                    FocusOpener();

                openedBy = null;
            }

            public void Stop()
            {
                watching = false;
                closer.Stop();
                UnwatchContent();
                UnwatchWindow();
                parent?.children.Remove(this);
                parent = null;
                Hosted = null;
            }

            public void StartPointerAway()
            {
                if (!watching)
                    return;

                var source = openedBy ?? host as Visual;
                closer.Start(source == null ? null : TopLevel.GetTopLevel(source));
            }

            public void StopPointerAway() => closer.Stop();

            // The children close first, so the focus ends on the opener of this popup.
            private void Close()
            {
                foreach (var child in children.ToList())
                    child.Close();

                if (source.IsOpen)
                    source.Close();
            }

            // The root is read now: a menu closes itself on a click before the posted close runs, and then it has no parent.
            private void PostCloseChain()
            {
                var root = this;
                while (root.parent != null)
                    root = root.parent;

                Dispatcher.UIThread.Post(root.Close);
            }

            // The rules of the nearest open popup that holds the opener.
            private CloseRules? ParentOf(Control? control)
            {
                if (control == null)
                    return null;

                foreach (var popup in control.GetSelfAndLogicalAncestors().OfType<Popup>())
                {
                    if (RulesOf(popup) is { } found && found != this)
                        return found;
                }

                // An entry of the dropdown of a menu bar has the bar item as its logical parent. The popup that shows the entry is the parent.
                if (ShownBy(control) is { } shown && RulesOf(shown) is { } host && host != this)
                    return host;

                return null;
            }

            private static CloseRules? RulesOf(Popup popup) => PopupSessions.Of(popup)?.closeRules;

            // The popup whose host holds the control, or null when the control is not in a popup.
            private static Popup? ShownBy(Control control)
            {
                if (control.GetVisualAncestors().OfType<IPopupHost>().FirstOrDefault() is StyledElement { Parent: Popup popup })
                    return popup;

                return null;
            }

            private IEnumerable<Control?> ChildContents() =>
                children.SelectMany(child => child.ChildContents().Prepend(child.source.Content));

            private IEnumerable<Control?> NearParts() => ChildContents().Append(source.Bar);

            private void WatchContent()
            {
                UnwatchContent();
                watchedContent = source.Content;
                if (watchedContent == null)
                    return;

                watchedContent.AddHandler(Button.ClickEvent, OnClick);
                watchedContent.AddHandler(MenuItem.ClickEvent, OnMenuItemClick, RoutingStrategies.Bubble, handledEventsToo: true);
                watchedContent.AddHandler(PopupClose.PickedEvent, OnPicked);
                watchedContent.AddHandler(InputElement.KeyDownEvent, OnKeyDown);
                watchedContent.PointerEntered += OnPointerEntered;
            }

            private void UnwatchContent()
            {
                if (watchedContent == null)
                    return;

                watchedContent.RemoveHandler(Button.ClickEvent, OnClick);
                watchedContent.RemoveHandler(MenuItem.ClickEvent, OnMenuItemClick);
                watchedContent.RemoveHandler(PopupClose.PickedEvent, OnPicked);
                watchedContent.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
                watchedContent.PointerEntered -= OnPointerEntered;
                watchedContent = null;
            }

            // A press, a drag and a release on an entry also raise the click (see PopupPressDrag).
            private void OnClick(object? sender, RoutedEventArgs e)
            {
                if (e.Source is Button and not ToggleButton and not RepeatButton)
                    PostCloseOnClick();
            }

            private void OnMenuItemClick(object? sender, RoutedEventArgs e)
            {
                if (e.Source is MenuItem { HasSubMenu: false, StaysOpenOnClick: false })
                    PostCloseOnClick();
            }

            // A click closes the chain up to the first popup that keeps open on a click (PopupClose.ClosesOnClick false).
            private void PostCloseOnClick()
            {
                CloseRules? last = null;
                for (var rules = this; rules != null && PopupClose.GetClosesOnClick(rules.host); rules = rules.parent)
                    last = rules;

                if (last != null)
                    Dispatcher.UIThread.Post(last.Close);
            }

            private void OnPicked(object? sender, RoutedEventArgs e) => PostCloseChain();

            private void OnKeyDown(object? sender, KeyEventArgs e)
            {
                if (e.Handled || e.Key != Key.Escape)
                    return;

                e.Handled = true;
                Close();
            }

            // The pointer is back in the content, so the pointer going away closes the popup again.
            private void OnPointerEntered(object? sender, PointerEventArgs e) => StartPointerAway();

            // A popup is a window of its own on top of every other. A click in another application must not leave it above that application.
            private void WatchWindow()
            {
                UnwatchWindow();
                var source = openedBy ?? host as Visual;
                var topLevel = source == null ? null : TopLevel.GetTopLevel(source);
                while (topLevel is PopupRoot { ParentTopLevel: { } below })
                    topLevel = below;

                watchedWindow = topLevel as Window;
                if (watchedWindow != null)
                    watchedWindow.Deactivated += OnWindowDeactivated;
            }

            private void UnwatchWindow()
            {
                if (watchedWindow != null)
                    watchedWindow.Deactivated -= OnWindowDeactivated;

                watchedWindow = null;
            }

            private void OnWindowDeactivated(object? sender, EventArgs e) => Close();

            private void FocusOpener()
            {
                if (openedBy is { IsEffectivelyVisible: true } control && TopLevel.GetTopLevel(control) != null && control.Focus())
                    return;

                var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
                mainWindow?.Focus();
            }
        }
    }
}
