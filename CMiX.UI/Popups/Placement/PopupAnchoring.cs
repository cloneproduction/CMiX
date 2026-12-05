// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.VisualTree;
using PositionerAnchor = Avalonia.Controls.Primitives.PopupPositioning.PopupAnchor;

namespace CMiX.UI.Popups.Placement
{
    // Puts a tooltip, a popup or a context menu where PopupPlacement says (the rule is in docs/DEVELOPMENT.md).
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
        public PlacementResult? Last
        {
            get
            {
                if (session != null)
                    return session.Last;

                return lastOfToolTip;
            }
        }

        // Raised each time the popup is placed, so the card can move its tip.
        public event Action<PlacementResult>? Placed;

        // Makes a tooltip of a control use a new rule.
        public static PopupAnchoring Use(Control control) => UseWith(control, new PopupAnchoring());

        // Makes a tooltip of a control use this rule.
        public static PopupAnchoring UseWith(Control control, PopupAnchoring anchoring)
        {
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
            PutAt(placement, result);
            lastOfToolTip = result;
            Placed?.Invoke(result);
        }

        // The popup starts Shadow before the card. The rectangle is one point, and the popup hangs from it to the bottom right.
        private void PutAt(CustomPopupPlacement placement, PlacementResult result)
        {
            var corner = new Point(result.Position.X - Shadow.Left, result.Position.Y - Shadow.Top);
            placement.AnchorRectangle = new Rect(corner, new Size(1, 1));
            placement.Anchor = PositionerAnchor.TopLeft;
            placement.Gravity = PopupGravity.BottomRight;
            placement.Offset = default;
            placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.None;
        }

        // The attached properties of PopupAnchoringOptions, under the name that the XAML and the code use.
        public static readonly AttachedProperty<PopupSide> SideProperty = PopupAnchoringOptions.SideProperty;

        public static void SetSide(Control control, PopupSide value) => PopupAnchoringOptions.SetSide(control, value);
        public static PopupSide GetSide(Control control) => PopupAnchoringOptions.GetSide(control);

        public static readonly AttachedProperty<PopupSide?> JoinedSideProperty = PopupAnchoringOptions.JoinedSideProperty;

        public static void SetJoinedSide(Control control, PopupSide? value) => PopupAnchoringOptions.SetJoinedSide(control, value);
        public static PopupSide? GetJoinedSide(Control control) => PopupAnchoringOptions.GetJoinedSide(control);

        public static readonly AttachedProperty<PopupPlace?> PlaceProperty = PopupAnchoringOptions.PlaceProperty;

        public static void SetPlace(AvaloniaObject host, PopupPlace? value) => PopupAnchoringOptions.SetPlace(host, value);
        public static PopupPlace? GetPlace(AvaloniaObject host) => PopupAnchoringOptions.GetPlace(host);

        public static readonly AttachedProperty<PopupAlignment> AlignmentProperty = PopupAnchoringOptions.AlignmentProperty;

        public static void SetAlignment(AvaloniaObject host, PopupAlignment value) => PopupAnchoringOptions.SetAlignment(host, value);
        public static PopupAlignment GetAlignment(AvaloniaObject host) => PopupAnchoringOptions.GetAlignment(host);

        // The point of the press on a button whose flyout has a place or that is the target of a popup UnderCursor, in the coordinates of the
        // window. It is null without a press.
        private static readonly AttachedProperty<Point?> PressPointProperty =
            AvaloniaProperty.RegisterAttached<Button, Point?>("PressPoint", typeof(PopupAnchoring));

        // The one rule of a place on each host. A new Use replaces it.
        private static readonly ConditionalWeakTable<AvaloniaObject, PopupAnchoring> placed = new();

        private readonly PopupPlace place;
        private readonly PopupAnchor? anchor;

        // The host of the popup. It is null for the rule of a tooltip.
        private readonly PopupSource? source;

        // The open popup. It is null while the popup is closed.
        private PopupSession? session;

        private PlacementResult? lastOfToolTip;

        static PopupAnchoring()
        {
            PlaceProperty.Changed.AddClassHandler<Popup>((popup, _) => FollowPlace(popup));
            PlaceProperty.Changed.AddClassHandler<PopupFlyoutBase>((flyout, _) => FollowPlace(flyout));
            PopupClose.ClosesOnPointerAwayProperty.Changed.AddClassHandler<AvaloniaObject>((host, _) => RuleOf(host)?.session?.StartPointerAway());
            InputElement.PointerPressedEvent.AddClassHandler<Button>(OnButtonPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<Button>((button, _) => button.ClearValue(PressPointProperty),
                RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        public PopupAnchoring()
        {
        }

        private PopupAnchoring(PopupPlace place, PopupAnchor? anchor, PopupSource source)
        {
            this.place = place;
            this.anchor = anchor;
            this.source = source;
        }

        // Makes a popup open at a place.
        public static PopupAnchoring Use(Popup popup, PopupPlace place, PopupAnchor anchor) => Attach(new PopupSourcePopup(popup), place, anchor);

        // Makes a flyout open at a place.
        public static PopupAnchoring Use(PopupFlyoutBase flyout, PopupPlace place, PopupAnchor anchor) =>
            Attach(new PopupSourceFlyout(flyout), place, anchor);

        // Makes a context menu open at a place.
        public static PopupAnchoring Use(ContextMenu menu, PopupPlace place, PopupAnchor anchor) =>
            Attach(new PopupSourceMenu(menu), place, anchor);

        // A popup without an anchor opens at its placement target, as a button.
        private static PopupAnchoring Attach(PopupSource source, PopupPlace place, PopupAnchor? anchor)
        {
            Release(source.Options);
            var anchoring = new PopupAnchoring(place, anchor, source);
            placed.Add(source.Options, anchoring);
            source.UseCustomPlacement(anchoring.PlaceAtThePlace);
            source.Opened += anchoring.OnOpened;
            source.Closed += anchoring.OnClosed;
            return anchoring;
        }

        private static void FollowPlace(Popup popup)
        {
            if (Release(popup) is { } old)
                old.ClearCustomPlacement();

            if (GetPlace(popup) is { } place)
                Attach(new PopupSourcePopup(popup), place, null);
        }

        // A flyout gets its button only when it opens, so the place is used on each open.
        private static void FollowPlace(PopupFlyoutBase flyout)
        {
            flyout.Opening -= OnPlacedFlyoutOpening;
            if (Release(flyout) is { } old)
                old.ClearCustomPlacement();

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
            if (HasAPlacedFlyout(button) || IsTargetOfAPopupUnderCursor(button))
                button.SetValue(PressPointProperty, CursorPoint.OfPointer(e.GetPosition(button), button));
        }

        private static bool HasAPlacedFlyout(Button button) => button.Flyout is PopupFlyoutBase flyout && GetPlace(flyout) != null;

        private static bool IsTargetOfAPopupUnderCursor(Button button)
        {
            foreach (var pair in placed)
            {
                if (pair.Key is Popup popup && popup.PlacementTarget == button && pair.Value.place == PopupPlace.UnderCursor)
                    return true;
            }

            return false;
        }

        // Takes the rule of a place off a host: its handlers, its close rule and its state. It returns the source of the rule, or null when
        // the host has no such rule.
        private static PopupSource? Release(AvaloniaObject host)
        {
            if (!placed.TryGetValue(host, out var old) || old.source is not { } source)
                return null;

            source.Opened -= old.OnOpened;
            source.Closed -= old.OnClosed;
            old.EndSession();
            placed.Remove(host);
            return source;
        }

        // The anchor, the bounds and the gap are read once, when the popup opens.
        private void PlaceAtThePlace(CustomPopupPlacement placement)
        {
            if (placement.Target is not Control target || source == null)
                return;

            session ??= PopupSession.Open(source, place, anchor ?? AnchorAtTarget(target), target, Margin, Shadow);
            var result = session.Place(placement.PopupSize);
            PutAt(placement, result);
            Placed?.Invoke(result);
        }

        // The place of the rule, as UnderCursor.
        internal PopupPlace PlaceUsed => place;

        // The rule of a place that holds an open popup: the popup of a popup, a context menu or a flyout. It is null for another popup.
        internal static PopupAnchoring? Of(Popup popup)
        {
            foreach (var pair in placed)
            {
                if (pair.Value.session?.Popup == popup)
                    return pair.Value;
            }

            return null;
        }

        // The session whose close rules watch an open popup. It is null for another popup.
        internal static PopupSession? SessionOf(Popup popup)
        {
            foreach (var pair in placed)
            {
                if (pair.Value.session is { } session && session.WatchedPopup == popup)
                    return session;
            }

            return null;
        }

        // The rule of a place on a host, or null when the host has none.
        internal static PopupAnchoring? RuleOf(AvaloniaObject host)
        {
            if (placed.TryGetValue(host, out var rule))
                return rule;

            return null;
        }

        // Moves the open card by a distance in the coordinates of the window of the target, and places it again. The side does not change.
        internal void MoveBy(Vector distance) => session?.MoveBy(distance);

        // A popup with no anchor opens at its placement target. A target entry in a popup card gives a BesideEntry anchor the width of that card.
        // UnderCursor opens at the press on the target, else at the middle of the focused control.
        private PopupAnchor AnchorAtTarget(Control target)
        {
            if (place == PopupPlace.BesideEntry && CardAround(target) is { } card)
                return PopupAnchor.Entry(target, card);

            if (place == PopupPlace.UnderCursor)
                return AnchorOnOpen(place, target);

            return PopupAnchor.Button(target);
        }

        // The visible card of the popup that holds the control: the fill of its PopupSurface, without the room of the shadow.
        public static Control? CardAround(Control control) =>
            control.GetVisualAncestors().OfType<Control>().FirstOrDefault(part => part.Name == "PART_Surface" && part.TemplatedParent is PopupSurface);

        private void OnOpened(object? sender, EventArgs e) => session?.OnOpened();

        private void OnClosed(object? sender, EventArgs e)
        {
            session?.OnClosed();
            session = null;
        }

        private void EndSession()
        {
            session?.Dispose();
            session = null;
        }
    }
}
