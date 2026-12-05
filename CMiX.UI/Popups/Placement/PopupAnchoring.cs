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
    // Puts a popup or a context menu where PopupPlacement says (the rule is in docs/DEVELOPMENT.md). ToolTipAnchoring places a tooltip.
    public sealed class PopupAnchoring
    {
        public double Margin { get; set; } = 8;

        // The room around the card inside the popup. A panel uses the shadow room of the popup frame.
        public Thickness Shadow { get; set; } = PopupFrame.ShadowMargin;

        // The last result. It is null while the popup is closed.
        public PlacementResult? Last => session?.Last;

        // Raised each time the popup is placed, so the card can move its tip.
        public event Action<PlacementResult>? Placed;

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

        // The popup starts the shadow room before the card. The rectangle is one point, and the popup hangs from it to the bottom right.
        internal static void PutAt(CustomPopupPlacement placement, PlacementResult result, Thickness shadow)
        {
            var corner = new Point(result.Position.X - shadow.Left, result.Position.Y - shadow.Top);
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

        // The number of popups UnderCursor that have the button as their target. A press on a button with one or more keeps the point.
        private static readonly AttachedProperty<int> PopupsUnderCursorProperty =
            AvaloniaProperty.RegisterAttached<Button, int>("PopupsUnderCursor", typeof(PopupAnchoring));

        // The one rule of a place on each host. A new Use replaces it.
        private static readonly ConditionalWeakTable<AvaloniaObject, PopupAnchoring> placed = new();

        private readonly PopupPlace place;
        private readonly PopupAnchor? anchor;

        private readonly PopupSource source;

        // The open popup. It is null while the popup is closed.
        private PopupSession? session;

        // The button that counts this rule in PopupsUnderCursor, or null.
        private Button? opensUnderCursor;

        static PopupAnchoring()
        {
            PopupSessions.Start();
            PlaceProperty.Changed.AddClassHandler<Popup>((popup, _) => FollowPlace(popup));
            PlaceProperty.Changed.AddClassHandler<PopupFlyoutBase>((flyout, _) => FollowPlace(flyout));
            Popup.PlacementTargetProperty.Changed.AddClassHandler<Popup>((popup, _) => FollowPlacementTarget(popup));
            PopupClose.ClosesOnPointerAwayProperty.Changed.AddClassHandler<AvaloniaObject>((host, _) => RuleOf(host)?.session?.StartPointerAway());
            InputElement.PointerPressedEvent.AddClassHandler<Button>(OnButtonPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<Button>((button, _) => button.ClearValue(PressPointProperty),
                RoutingStrategies.Tunnel, handledEventsToo: true);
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
            if (place == PopupPlace.UnderCursor && source.Options is Popup popup)
                anchoring.CountUnderCursorOn(popup.PlacementTarget as Button);

            source.UseCustomPlacement(anchoring.PlaceAtThePlace);
            source.Opened += anchoring.OnOpened;
            source.Closed += anchoring.OnClosed;
            return anchoring;
        }

        private static void FollowPlacementTarget(Popup popup)
        {
            if (RuleOf(popup) is { place: PopupPlace.UnderCursor } rule)
                rule.CountUnderCursorOn(popup.PlacementTarget as Button);
        }

        // Moves the count of this rule from its old button to a new button, or to no button.
        private void CountUnderCursorOn(Button? button)
        {
            if (opensUnderCursor != null)
                opensUnderCursor.SetValue(PopupsUnderCursorProperty, opensUnderCursor.GetValue(PopupsUnderCursorProperty) - 1);

            opensUnderCursor = button;
            if (button != null)
                button.SetValue(PopupsUnderCursorProperty, button.GetValue(PopupsUnderCursorProperty) + 1);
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
            if (HasAPlacedFlyout(button) || button.GetValue(PopupsUnderCursorProperty) > 0)
                button.SetValue(PressPointProperty, CursorPoint.OfPointer(e.GetPosition(button), button));
        }

        private static bool HasAPlacedFlyout(Button button) => button.Flyout is PopupFlyoutBase flyout && GetPlace(flyout) != null;

        // Takes the rule of a place off a host: its handlers, its close rule and its state. It returns the source of the rule, or null when
        // the host has no such rule.
        private static PopupSource? Release(AvaloniaObject host)
        {
            if (!placed.TryGetValue(host, out var old))
                return null;

            var source = old.source;
            source.Opened -= old.OnOpened;
            source.Closed -= old.OnClosed;
            old.CountUnderCursorOn(null);
            old.EndSession();
            placed.Remove(host);
            return source;
        }

        // The anchor, the bounds and the gap are read once, when the popup opens.
        private void PlaceAtThePlace(CustomPopupPlacement placement)
        {
            if (placement.Target is not Control target)
                return;

            session ??= PopupSession.Open(source, place, anchor ?? AnchorAtTarget(target), target, Margin, Shadow);
            var result = session.Place(placement.PopupSize);
            PutAt(placement, result, Shadow);
            Placed?.Invoke(result);
        }

        // The place of the rule, as UnderCursor.
        internal PopupPlace PlaceUsed => place;

        // The rule of a place that holds an open popup: the popup of a popup, a context menu or a flyout. It is null for another popup.
        internal static PopupAnchoring? Of(Popup popup)
        {
            if (PopupSessions.Of(popup) is { } session && RuleOf(session.Options) is { } rule && rule.session == session)
                return rule;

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
