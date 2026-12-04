// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Diagnostics;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.VisualTree;
using PositionerAnchor = Avalonia.Controls.Primitives.PopupPositioning.PopupAnchor;

namespace CMiX.UI.Popups
{
    // Puts a tooltip, a popup or a context menu where PopupPlacement says. The popup asks for its place with a callback of Avalonia.
    // The callback gets the size of the popup and the control it belongs to. This class turns them into a PlacementRequest, runs the rule,
    // and gives the corner of the card back to Avalonia. Avalonia does no flip and no slide itself.
    // A popup has the room of a shadow around its card (see PopupFrame), so the card goes Shadow further in than the popup.
    // The coordinates of the rule are the coordinates of the window that holds the control, in device independent pixels.
    // Avalonia calls the callback again when an offset of the tooltip or of the popup changes. A tooltip that follows the pointer
    // changes Along, then changes its horizontal offset by a small step.
    public sealed class PopupAnchoring
    {
        // The side of the anchor where the card goes, before a flip.
        public PopupSide Side { get; set; } = PopupSide.Bottom;

        public double Gap { get; set; } = 8;

        public double Margin { get; set; } = 8;

        // The point on the anchor that the card and its tip follow, in the coordinates of the window. See PlacementRequest.Along.
        public double? Along { get; set; }

        // The distance from the start of the card to the point that lines up with Along. See PlacementRequest.AlignOffset.
        public double? AlignOffset { get; set; }

        // The room around the card inside the popup. A tooltip and a panel use the shadow room of the popup frame.
        public Thickness Shadow { get; set; } = PopupFrame.ShadowMargin;

        // The anchor, in the coordinates of the window. When it is null, the anchor is the control that the popup belongs to.
        public Rect? Anchor { get; set; }

        // The room that the card may use, in the coordinates of the window. When it is null, it is the working area of the screen
        // of the control.
        public Rect? Bounds { get; set; }

        // The last result. It is null before the popup is placed.
        public PlacementResult? Last { get; private set; }

        // Raised each time the popup is placed, so the card can move its tip.
        public event Action<PlacementResult>? Placed;

        // Makes a tooltip of a control use this rule.
        public static PopupAnchoring Use(Control control, PopupAnchoring? anchoring = null)
        {
            anchoring ??= new PopupAnchoring();
            ToolTip.SetPlacement(control, PlacementMode.Custom);
            ToolTip.SetCustomPopupPlacementCallback(control, anchoring.Place);
            return anchoring;
        }

        // The rectangle of a control in the coordinates of its window. It is empty when the control is not in a window.
        public static Rect RectOf(Visual visual)
        {
            var top = TopLevel.GetTopLevel(visual);
            var origin = top == null ? null : visual.TranslatePoint(default, top);
            return origin is { } point ? new Rect(point, visual.Bounds.Size) : default;
        }

        // The working area of the screen of a control, in the coordinates of its window. A screen that is not the one of the window
        // can have negative coordinates. Without a screen, it is the client area of the window.
        public static Rect WorkingAreaOf(Visual visual)
        {
            var top = TopLevel.GetTopLevel(visual);
            if (top == null)
                return default;

            if (top.Screens?.ScreenFromVisual(visual) is { } screen)
            {
                var area = screen.WorkingArea;
                var from = top.PointToClient(area.TopLeft);
                var to = top.PointToClient(area.BottomRight);
                return new Rect(from, to);
            }

            return new Rect(top.ClientSize);
        }

        private void Place(CustomPopupPlacement placement)
        {
            if (placement.Target is not Visual target)
                return;

            var anchor = Anchor ?? RectOf(target);
            var bounds = Bounds ?? WorkingAreaOf(target);
            var card = new Size(
                Math.Max(0, placement.PopupSize.Width - Shadow.Left - Shadow.Right),
                Math.Max(0, placement.PopupSize.Height - Shadow.Top - Shadow.Bottom));

            var result = PopupPlacement.Place(new PlacementRequest(anchor, card, bounds, Side, Gap, Margin, Along, AlignOffset));

            // The popup starts Shadow before the card. The rectangle is one point, and the popup hangs from it to the bottom right.
            var corner = new Point(result.Position.X - Shadow.Left, result.Position.Y - Shadow.Top);
            placement.AnchorRectangle = new Rect(corner, new Size(1, 1));
            placement.Anchor = PositionerAnchor.TopLeft;
            placement.Gravity = PopupGravity.BottomRight;
            placement.Offset = default;
            placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.None;

            Last = result;
            Placed?.Invoke(result);
        }

        // The side of the anchor where the card of a popup is, on the popup and on its child. A frame and a toggle read it.
        public static readonly AttachedProperty<PopupSide> SideProperty =
            AvaloniaProperty.RegisterAttached<Control, PopupSide>("Side", typeof(PopupAnchoring), PopupSide.Bottom);

        public static void SetSide(Control control, PopupSide value) => control.SetValue(SideProperty, value);
        public static PopupSide GetSide(Control control) => control.GetValue(SideProperty);

        // The side of the button where an UnderButton card is joined, on the popup, its child and the button. A frame and a toggle read it.
        // It is null for the other places and while the popup is closed.
        public static readonly AttachedProperty<PopupSide?> JoinedSideProperty =
            AvaloniaProperty.RegisterAttached<Control, PopupSide?>("JoinedSide", typeof(PopupAnchoring));

        public static void SetJoinedSide(Control control, PopupSide? value) => control.SetValue(JoinedSideProperty, value);
        public static PopupSide? GetJoinedSide(Control control) => control.GetValue(JoinedSideProperty);

        // The place of a popup or of a flyout, for a style setter or the XAML of a view. The anchor is the placement target, as a button.
        // A flyout UnderCursor opens on the point of the press on its button. A key gives no press, so it opens on the middle of the focused control.
        public static readonly AttachedProperty<PopupPlace?> PlaceProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, PopupPlace?>("Place", typeof(PopupAnchoring));

        public static void SetPlace(AvaloniaObject host, PopupPlace? value) => host.SetValue(PlaceProperty, value);
        public static PopupPlace? GetPlace(AvaloniaObject host) => host.GetValue(PlaceProperty);

        // The point of the press on a button whose flyout has a place, in the coordinates of the window. It is null without a press.
        private static readonly AttachedProperty<Point?> PressPointProperty =
            AvaloniaProperty.RegisterAttached<Button, Point?>("PressPoint", typeof(PopupAnchoring));

        // The edge of the button that an UnderButton card lines up with. Set it on the popup, the flyout or the context menu.
        public static readonly AttachedProperty<PopupAlignment> AlignmentProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, PopupAlignment>("Alignment", typeof(PopupAnchoring));

        public static void SetAlignment(AvaloniaObject host, PopupAlignment value) => host.SetValue(AlignmentProperty, value);
        public static PopupAlignment GetAlignment(AvaloniaObject host) => host.GetValue(AlignmentProperty);

        // The one rule of a place on each host. A new Use replaces it.
        private static readonly ConditionalWeakTable<AvaloniaObject, PopupAnchoring> placed = new();

        private readonly PopupPlace place;
        private readonly PopupAnchor? anchor;
        private readonly Func<Popup?> popupOf;

        // The object that holds the PopupWidth options: the popup, the flyout or the context menu.
        private readonly AvaloniaObject? options;

        // The state of one open popup: the frozen anchor, the locked side, and the last request.
        private Rect? frozenAnchor;
        private Rect frozenBounds;
        private double frozenGap;
        private PopupSide? lockedSide;
        private PlacementRequest? used;
        private Popup? followed;
        private Control? followedChild;
        private Control? joinedButton;

        // The distance from the place of the rule to the moved card, in the coordinates of the window of the target.
        private Vector moved;

        static PopupAnchoring()
        {
            PlaceProperty.Changed.AddClassHandler<Popup>((popup, _) => FollowPlace(popup));
            PlaceProperty.Changed.AddClassHandler<PopupFlyoutBase>((flyout, _) => FollowPlace(flyout));
            InputElement.PointerPressedEvent.AddClassHandler<Button>(OnButtonPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<Button>((button, _) => button.ClearValue(PressPointProperty),
                RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        public PopupAnchoring()
        {
            popupOf = () => null;
        }

        private PopupAnchoring(PopupPlace place, PopupAnchor? anchor, Func<Popup?> popupOf, AvaloniaObject options)
        {
            this.place = place;
            this.anchor = anchor;
            this.popupOf = popupOf;
            this.options = options;
        }

        // Makes a popup open at a place.
        public static PopupAnchoring Use(Popup popup, PopupPlace place, PopupAnchor anchor) => Attach(popup, place, anchor);

        // Makes a flyout open at a place.
        public static PopupAnchoring Use(PopupFlyoutBase flyout, PopupPlace place, PopupAnchor anchor)
        {
            Release(flyout);
            var anchoring = new PopupAnchoring(place, anchor, () => HostedPopup(flyout), flyout);
            placed.Add(flyout, anchoring);
            flyout.Placement = PlacementMode.Custom;
            flyout.CustomPopupPlacementCallback = anchoring.PlaceAtThePlace;
            flyout.Opened += anchoring.OnOpened;
            flyout.Closed += anchoring.OnClosed;
            PopupClose.Attach(flyout);
            return anchoring;
        }

        // Makes a context menu open at a place.
        public static PopupAnchoring Use(ContextMenu menu, PopupPlace place, PopupAnchor anchor)
        {
            Release(menu);
            var anchoring = new PopupAnchoring(place, anchor, () => menu.Parent as Popup, menu);
            placed.Add(menu, anchoring);
            menu.Placement = PlacementMode.Custom;
            menu.CustomPopupPlacementCallback = anchoring.PlaceAtThePlace;
            menu.Opened += anchoring.OnOpened;
            menu.Closed += anchoring.OnClosed;
            PopupClose.Attach(menu);
            return anchoring;
        }

        // A popup without an anchor opens at its placement target, as a button.
        private static PopupAnchoring Attach(Popup popup, PopupPlace place, PopupAnchor? anchor)
        {
            Release(popup);
            var anchoring = new PopupAnchoring(place, anchor, () => popup, popup);
            placed.Add(popup, anchoring);
            popup.Placement = PlacementMode.Custom;
            popup.CustomPopupPlacementCallback = anchoring.PlaceAtThePlace;
            popup.Opened += anchoring.OnOpened;
            popup.Closed += anchoring.OnClosed;
            PopupClose.Attach(popup);
            return anchoring;
        }

        private static void FollowPlace(Popup popup)
        {
            if (Release(popup))
            {
                popup.ClearValue(Popup.PlacementProperty);
                popup.ClearValue(Popup.CustomPopupPlacementCallbackProperty);
            }

            if (GetPlace(popup) is { } place)
                Attach(popup, place, null);
        }

        // A flyout gets its button only when it opens, so the place is used on each open.
        private static void FollowPlace(PopupFlyoutBase flyout)
        {
            flyout.Opening -= OnPlacedFlyoutOpening;
            if (Release(flyout))
            {
                flyout.ClearValue(PopupFlyoutBase.PlacementProperty);
                flyout.ClearValue(PopupFlyoutBase.CustomPopupPlacementCallbackProperty);
            }

            if (GetPlace(flyout) != null)
                flyout.Opening += OnPlacedFlyoutOpening;
        }

        private static void OnPlacedFlyoutOpening(object? sender, EventArgs e)
        {
            if (sender is not PopupFlyoutBase flyout || flyout.Target is not { } target || GetPlace(flyout) is not { } place)
                return;

            Use(flyout, place, AnchorOnOpen(place, target));
        }

        // UnderCursor opens on the press, else on the middle of the focused control. The other places open at the button.
        private static PopupAnchor AnchorOnOpen(PopupPlace place, Control target)
        {
            if (place != PopupPlace.UnderCursor)
                return PopupAnchor.Button(target);

            var point = target.GetValue(PressPointProperty) ?? CursorPoint.OfFocus(target, target);
            target.ClearValue(PressPointProperty);
            return PopupAnchor.Point(point, null, target);
        }

        private static void OnButtonPressed(Button button, PointerPressedEventArgs e)
        {
            if (button.Flyout is PopupFlyoutBase flyout && GetPlace(flyout) != null)
                button.SetValue(PressPointProperty, CursorPoint.OfPointer(e.GetPosition(button), button));
        }

        // Takes the rule of a place off a host: its handlers, its close rule and its state. It returns false when the host has no such rule.
        private static bool Release(AvaloniaObject host)
        {
            if (!placed.TryGetValue(host, out var old))
                return false;

            switch (host)
            {
                case Popup popup:
                    popup.Opened -= old.OnOpened;
                    popup.Closed -= old.OnClosed;
                    break;

                case PopupFlyoutBase flyout:
                    flyout.Opened -= old.OnOpened;
                    flyout.Closed -= old.OnClosed;
                    break;

                case ContextMenu menu:
                    menu.Opened -= old.OnOpened;
                    menu.Closed -= old.OnClosed;
                    break;
            }

            old.OnClosed(host, EventArgs.Empty);
            placed.Remove(host);
            PopupClose.Detach(host);
            return true;
        }

        // The popup of a flyout, while the flyout is open.
        private static Popup? HostedPopup(PopupFlyoutBase flyout) =>
            (flyout as IPopupHostProvider)?.PopupHost?.Presenter?.Child?.Parent as Popup;

        // The anchor and the bounds are read once, on open. The side is chosen once, when the card has a size.
        private void PlaceAtThePlace(CustomPopupPlacement placement)
        {
            if (placement.Target is not Control target)
                return;

            if (frozenAnchor == null)
            {
                var opened = anchor ?? AnchorAtTarget(target);
                frozenAnchor = AnchorRectOf(opened, target);
                frozenBounds = WorkingAreaOf(opened.ScreenOf(target));
                frozenGap = GapOf(target);
            }

            var popup = popupOf();
            var card = new Size(
                Math.Max(0, placement.PopupSize.Width - Shadow.Left - Shadow.Right),
                Math.Max(0, placement.PopupSize.Height - Shadow.Top - Shadow.Bottom));
            var request = new PlacementRequest(frozenAnchor.Value, card, frozenBounds, PopupSide.Bottom, frozenGap, Margin,
                AnchorRowOffset: RowOffset(popup?.Child, card), LockedSide: lockedSide, Alignment: AlignmentOf());
            var result = PopupPlacement.Place(place, request);
            if (lockedSide == null && card.Height > 0)
                lockedSide = result.Side;

            if (moved != default)
                result = MovedResult(result, card);

            var corner = new Point(result.Position.X - Shadow.Left, result.Position.Y - Shadow.Top);
            placement.AnchorRectangle = new Rect(corner, new Size(1, 1));
            placement.Anchor = PositionerAnchor.TopLeft;
            placement.Gravity = PopupGravity.BottomRight;
            placement.Offset = default;
            placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.None;

            used = request;
            Last = result;
            JoinButton(target, result);
            Publish(popup, result);
            Placed?.Invoke(result);
        }

        // The place of the rule, as UnderCursor.
        internal PopupPlace PlaceUsed => place;

        // The rule of a place that holds an open popup: the popup of a popup, a context menu or a flyout. It is null for another popup.
        internal static PopupAnchoring? Of(Popup popup)
        {
            foreach (var pair in placed)
            {
                if (pair.Value.followed == popup)
                    return pair.Value;
            }

            return null;
        }

        // Moves the open card by a distance in the coordinates of the window of the target, and places it again. The side does not change.
        internal void MoveBy(Vector distance)
        {
            moved += distance;
            if (followed != null)
                PlaceAgain(followed);
        }

        // The card moves by the distance and stays inside the bounds. The kept distance is the real move, so a move back starts at once.
        private PlacementResult MovedResult(PlacementResult result, Size card)
        {
            var shown = new Size(card.Width, Math.Min(card.Height, result.MaxHeight));
            var position = PopupPlacement.KeepInside(result.Position + moved, shown, frozenBounds, Margin);
            moved = position - result.Position;
            return result with { Position = position };
        }

        // A popup with no anchor opens at its placement target. A target row in a popup card gives a BesideRow anchor the width of that card.
        private PopupAnchor AnchorAtTarget(Control target)
        {
            if (place == PopupPlace.BesideRow && CardAround(target) is { } card)
                return PopupAnchor.Row(target, card);

            return PopupAnchor.Button(target);
        }

        // CenterOfWindow opens in the middle of the window of the anchor. The other places open at the anchor.
        private Rect AnchorRectOf(PopupAnchor opened, Control target)
        {
            if (place == PopupPlace.CenterOfWindow)
                return WindowAreaOf(opened.ScreenOf(target));

            return opened.RectFor(target);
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

        // The visible card of the popup that holds the control: the fill of its PopupSurface, without the room of the shadow.
        public static Control? CardAround(Control control) =>
            control.GetVisualAncestors().OfType<Control>().FirstOrDefault(part => part.Name == "PART_Surface" && part.TemplatedParent is PopupSurface);

        // Only UnderButton is joined to its button. A card with a tip is apart from its button, so it keeps all its corners.
        private PopupSide? JoinedSideOf(PlacementResult result)
        {
            if (place == PopupPlace.UnderButton && !ShowsTip())
                return result.Side;

            return null;
        }

        private bool ShowsTip() => options != null && PopupTip.GetShows(options);

        // The button shows the join: the class DropdownUpClass while the card is above it.
        private void JoinButton(Control button, PlacementResult result)
        {
            var joined = JoinedSideOf(result);
            joinedButton = button;
            SetJoinedSide(button, joined);
            if (joined == PopupSide.Top)
                button.Classes.Add(TogglePopup.DropdownUpClass);
            else
                button.Classes.Remove(TogglePopup.DropdownUpClass);
        }

        private PopupAlignment AlignmentOf()
        {
            if (options == null)
                return PopupAlignment.Start;

            return GetAlignment(options);
        }

        // A card with a tip is the depth of the tip away from its anchor, so the tip touches the anchor. Else UnderButton is joined to its
        // button, and the other places touch their anchor.
        private double GapOf(Control target)
        {
            if (ShowsTip())
                return PopupTip.Depth;

            if (place == PopupPlace.UnderButton)
                return ThemeResource.Get(target, "SpacingStitched", 0d);

            return 0;
        }

        // The distance from the top of the card to the anchor row: to its middle for UnderCursor, to the top of the first row for BesideRow.
        // The first row of a BesideRow card is a control with PopupPressDrag.IsRow or a search field. The other places have no anchor row.
        private double RowOffset(Control? content, Size card)
        {
            if (content == null || place is PopupPlace.UnderButton or PopupPlace.CenterOfWindow)
                return 0;

            if (place == PopupPlace.BesideRow)
            {
                var first = content.GetVisualDescendants().OfType<Control>().FirstOrDefault(row => row.IsVisible && (PopupPressDrag.GetIsRow(row) || row is TextBox));
                if (first?.TranslatePoint(default, content) is { } top)
                    return top.Y - Shadow.Top;

                return 0;
            }

            var anchorRow = anchor?.AnchorRow ?? MenuAnchor.RowIn(content);
            if (anchorRow?.TranslatePoint(new Point(0, anchorRow.Bounds.Height / 2), content) is { } middle)
                return middle.Y - Shadow.Top;

            return card.Height / 2;
        }

        // Gives the side to the popup and its child, and the most height to the child, so a ScrollViewer inside can scroll.
        private void Publish(Popup? popup, PlacementResult result)
        {
            if (popup == null)
                return;

            var joined = JoinedSideOf(result);
            SetSide(popup, result.Side);
            SetJoinedSide(popup, joined);
            if (popup.Child is not Control child)
                return;

            SetSide(child, result.Side);
            SetJoinedSide(child, joined);
            if (CardOf(child) is { } card)
            {
                SetSide(card, result.Side);
                SetJoinedSide(card, joined);
            }

            var maxHeight = result.MaxHeight + Shadow.Top + Shadow.Bottom;
            if (!child.MaxHeight.Equals(maxHeight))
                child.MaxHeight = maxHeight;

            ApplyWidth(child);
            GiveTitle(child);
            GiveTip(child, result);

            if (followedChild != child)
            {
                Unfollow();
                followed = popup;
                followedChild = child;
                child.LayoutUpdated += OnLayoutUpdated;
            }
        }

        // The content of a flyout is a card inside the presenter of the flyout. It reads the side itself, as a PopupCard does.
        private static Control? CardOf(Control child) => (child as FlyoutPresenter)?.Content as Control;

        // Gives the card the width of its place (see PopupWidth). The child holds the room of the shadow around the card.
        private void ApplyWidth(Control child)
        {
            var least = ThemeResource.Get(child, "PopupMinWidth", 0d);
            var most = ThemeResource.Get(child, "PopupMaxWidth", double.PositiveInfinity);
            if (place == PopupPlace.UnderButton && frozenAnchor is { } button && options != null)
            {
                var leastWidth = PopupWidth.GetLeastWidth(options);
                if (!double.IsNaN(leastWidth))
                    least = leastWidth;

                most = Math.Max(most, least);
                if (PopupWidth.GetMatchesButton(options))
                {
                    least = button.Width;
                    most = button.Width;
                }
            }

            var room = Shadow.Left + Shadow.Right;
            if (!child.MinWidth.Equals(least + room))
                child.MinWidth = least + room;
            if (!child.MaxWidth.Equals(most + room))
                child.MaxWidth = most + room;
        }

        // A flyout is not a control, so its presenter shows the title that the use sets on the flyout (see PopupTitle).
        private void GiveTitle(Control child)
        {
            if (options is not PopupFlyoutBase flyout || !flyout.IsSet(PopupTitle.TextProperty))
                return;

            var title = PopupTitle.GetText(flyout);
            if (PopupTitle.GetText(child) != title)
                PopupTitle.SetText(child, title);
        }

        // A flyout shows its tip on its PopupCard, a menu on its frame. An open without PopupTip.Shows hides the tip of the last open.
        private void GiveTip(Control child, PlacementResult result)
        {
            if (CardOf(child) is PopupCard card)
            {
                if (ShowsTip())
                    card.Place(result);
                else
                    card.HideTip();
                return;
            }

            var frame = child as PopupFrame ?? child.GetVisualDescendants().OfType<PopupFrame>().FirstOrDefault();
            if (frame == null)
                return;

            if (ShowsTip())
                frame.Place(result);
            else
                frame.HideTip();
        }

        private void OnOpened(object? sender, EventArgs e)
        {
            // Avalonia opens the ContextMenu of a key request with the placement Bottom, so the place is set again.
            if (options is ContextMenu && popupOf() is { } keyed && keyed.Placement != PlacementMode.Custom)
                keyed.Placement = PlacementMode.Custom;

            if (Last is { } result)
                Publish(popupOf(), result);

            PlaceAgainWhenTheRowMoved();
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            if (followed != null)
            {
                followed.ClearValue(SideProperty);
                followed.ClearValue(JoinedSideProperty);
            }

            if (followedChild != null)
            {
                followedChild.ClearValue(SideProperty);
                followedChild.ClearValue(JoinedSideProperty);
                followedChild.ClearValue(Layoutable.MaxHeightProperty);
                followedChild.ClearValue(Layoutable.MinWidthProperty);
                followedChild.ClearValue(Layoutable.MaxWidthProperty);
                if (CardOf(followedChild) is { } card)
                {
                    card.ClearValue(SideProperty);
                    card.ClearValue(JoinedSideProperty);
                }
            }

            if (joinedButton != null)
            {
                joinedButton.ClearValue(JoinedSideProperty);
                joinedButton.Classes.Remove(TogglePopup.DropdownUpClass);
                joinedButton = null;
            }

            Unfollow();
            frozenAnchor = null;
            lockedSide = null;
            used = null;
            moved = default;
            Last = null;
        }

        private void Unfollow()
        {
            if (followedChild != null)
                followedChild.LayoutUpdated -= OnLayoutUpdated;

            followed = null;
            followedChild = null;
        }

        private void OnLayoutUpdated(object? sender, EventArgs e) => PlaceAgainWhenTheRowMoved();

        // The offset of the anchor row is known only after the content is arranged. A change of the offset places the popup again.
        private void PlaceAgainWhenTheRowMoved()
        {
            if (used is not { } request || followed == null)
                return;

            if (RowOffset(followedChild, request.Card).Equals(request.AnchorRowOffset))
                return;

            PlaceAgain(followed);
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
