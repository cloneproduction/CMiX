// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.KeyHints;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Popups.Placement;

// One open popup at a place. It keeps the anchor, the bounds and the side of the open. PopupCloseRules closes the popup.
// Dispose takes back all that it set.
internal sealed class PopupSession : IDisposable
{
    private readonly PopupSource source;
    private readonly PopupPlaceStrategy strategy;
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

    // The key hints of the window hold the content of the open popup. A close releases this hold.
    private HintHold? hintHold;

    private PopupSession(PopupSource source, PopupPlaceStrategy strategy, PopupAnchor anchor, Control target, Rect anchorRect,
        Rect bounds, double gap, double margin, Thickness shadow)
    {
        this.source = source;
        this.strategy = strategy;
        this.anchor = anchor;
        this.target = target;
        this.anchorRect = anchorRect;
        this.bounds = bounds;
        this.gap = gap;
        this.margin = margin;
        this.shadow = shadow;
        CloseRules = new PopupCloseRules(source);
    }

    // The last result. It is null before the popup is placed.
    public PlacementResult? Last { get; private set; }

    // The popup that shows the card. It is null until the popup has its content.
    public Popup? Popup => followed;

    public PopupCloseRules CloseRules { get; }

    // The strategy of the place of the session.
    public PopupPlaceStrategy Strategy => strategy;

    // The host that holds the options of the place: the Popup, the flyout or the context menu.
    public AvaloniaObject Options => source.Options;

    // Reads the anchor, the bounds and the gap once, when the popup opens.
    public static PopupSession Open(PopupSource source, PopupPlace place, PopupAnchor anchor, Control target, double margin, Thickness shadow)
    {
        var strategy = PopupPlaceStrategy.Of(place);
        var anchorRect = strategy.AnchorRectOf(anchor, target);
        var bounds = PopupAnchoring.WorkingAreaOf(anchor.VisualOf(target), anchorRect.Center);
        var gap = GapOf(source, strategy, target);
        return new PopupSession(source, strategy, anchor, target, anchorRect, bounds, gap, margin, shadow);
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
        var result = strategy.Place(request);
        if (lockedSide is null && card.Height > 0)
            lockedSide = result.Side;

        if (keptAt is { } at)
            result = result with { Position = KeepInside(at, card, result) };
        else if (settledOffset is not null)
            keptAt = strategy.PositionToKeep(result.Position);

        used = request;
        Last = result;
        Show(result);
        return result;
    }

    public void OnOpened()
    {
        PopupHeldEnter.IgnoreUntilUp(target);
        if (Last is { } result)
            Show(result);

        SettleTheEntryOffset();
        CloseRules.Start();
        if (CloseRules.Hosted is { } hosted)
            PopupSessions.Link(hosted, this);

        HoldHints();
    }

    // The popup closed: its child popups close too, and the focus goes back to its opener.
    public void OnClosed()
    {
        var hosted = CloseRules.Hosted;
        ReleaseHints();
        ClearPlacement();
        CloseRules.OnClosed();
        Unlink(hosted);
    }

    // Closes the popup through its host: a flyout hides, a menu closes.
    public void Close() => source.Close();

    public void StartPointerAway() => CloseRules.StartPointerAway();

    // A press outside ended an edit of the popup (see OutsideClick). Only the next press outside closes the popup.
    public void StopPointerAway() => CloseRules.StopPointerAway();

    // Moves the open card by a distance in the coordinates of the window of the target, and places it again. The side does not change.
    // The move starts at the shown position, so a move back from an edge starts at once.
    public void MoveBy(Vector distance)
    {
        if (Last is not { } last || used is not { } request)
            return;

        SettleAsShown();
        keptAt = KeepInside(last.Position + distance, request.Card, last);
        if (followed is not null)
            PlaceAgain(followed);
    }

    public void Dispose()
    {
        var hosted = CloseRules.Hosted;
        ReleaseHints();
        ClearPlacement();
        CloseRules.Stop();
        Unlink(hosted);
    }

    // The footer of the window shows only the hints inside the open popup until it closes.
    private void HoldHints()
    {
        ReleaseHints();
        if (source.Content is not { } content)
            return;

        hintHold = KeyHintPointer.Of(TopLevel.GetTopLevel(target))?.Hold(content, HoldKind.Popup);
    }

    private void ReleaseHints()
    {
        hintHold?.Dispose();
        hintHold = null;
    }

    private void Unlink(Popup? hosted)
    {
        if (hosted is not null)
            PopupSessions.Unlink(hosted, this);
    }

    private void ClearPlacement()
    {
        if (followed is not null)
        {
            followed.ClearValue(PopupAnchoring.SideProperty);
            followed.ClearValue(PopupAnchoring.JoinedSideProperty);
        }

        if (followedChild is not null)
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

        if (joinedButton is not null)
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

        if (followedChild is null)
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
        PopupDecorations.ApplyWidth(child, strategy, anchorRect, source.Options, shadow);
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

        if (followed is null || followedChild is null)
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
        if (followedChild is not null)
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

    // The offset of the anchor entry is kept when the open is complete. Then a scroll or a filter moves the entries
    // and not the card. A changed offset places the popup once more. Until then the card follows the anchor entry.
    // A popup UnderCursor then keeps its position, so a card that gets shorter does not move to the pointer.
    private void SettleTheEntryOffset()
    {
        if (settledOffset is not null || used is not { } request || followed is null || followedChild is not { } child)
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
        else if (Last is { } last)
            keptAt ??= strategy.PositionToKeep(last.Position);
    }

    // A press, a scroll, a key or a move of the user ends the open: the card keeps the offset and the position that it shows.
    private void SettleAsShown()
    {
        if (settledOffset is not null || used is not { } request)
            return;

        settledOffset = request.AnchorEntryOffset;
        if (followedChild is not null)
            StopFollowing(followedChild);

        if (Last is { } last)
            keptAt ??= strategy.PositionToKeep(last.Position);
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

        var laidOut = AnchorEntryOf(child)?.GetSelfAndVisualAncestors().TakeWhile(part => part != child) ?? [];
        return laidOut.Append(child).OfType<Layoutable>().All(part => part.IsMeasureValid && part.IsArrangeValid);
    }

    // Moves the card into the bounds, with the height that it shows.
    private Point KeepInside(Point position, Size card, PlacementResult result) =>
        PopupPlacement.KeepInside(position, new Size(card.Width, Math.Min(card.Height, result.MaxHeight)), bounds, margin);

    // The distance from the top of the card to the anchor entry. With no content, the distance is 0.
    private double EntryOffset(Control? content, Size card)
    {
        if (content is null)
            return 0;

        return strategy.EntryOffset(AnchorEntryOf(content), content, card, shadow);
    }

    private Control? AnchorEntryOf(Control content) => strategy.AnchorEntryOf(content, anchor);

    // A card with a tip is apart from its button, so it keeps all its corners.
    private PopupSide? JoinedSideOf(PopupSide side)
    {
        if (strategy.JoinsItsButton && !PopupDecorations.ShowsTip(source.Options))
            return side;

        return null;
    }

    // A card with a tip is the depth of the tip away from its anchor, so the tip touches the anchor. Else the strategy gives the gap.
    private static double GapOf(PopupSource source, PopupPlaceStrategy strategy, Control target)
    {
        if (PopupDecorations.ShowsTip(source.Options))
            return PopupTip.Depth;

        return strategy.GapOf(target);
    }

    // A change of the placement rectangle makes Avalonia call the placement callback. The custom placement does not read it.
    private static void PlaceAgain(Popup popup)
    {
        var rect = popup.PlacementRect;
        if (rect is null)
            popup.PlacementRect = default(Rect);
        else
            popup.PlacementRect = null;

        popup.PlacementRect = rect;
    }
}
