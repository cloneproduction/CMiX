// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Popups.Placement;

// The parts of an open popup that show its place: the popup, its child, its card and its button. Each gets the side. The child gets the width,
// the most height, the title and the tip. Clear takes back all of it.
internal sealed class PopupParts
{
    private readonly PopupSource source;
    private readonly PopupPlaceStrategy strategy;
    private readonly Control target;
    private readonly Rect anchorRect;
    private readonly Thickness shadow;
    private Control? joinedButton;

    // The side that the parts show. A new child shows the side again.
    private PopupSide? shownSide;

    public PopupParts(PopupSource source, PopupPlaceStrategy strategy, Control target, Rect anchorRect, Thickness shadow)
    {
        this.source = source;
        this.strategy = strategy;
        this.target = target;
        this.anchorRect = anchorRect;
        this.shadow = shadow;
    }

    // The popup that shows the card, and its child. They are null until the popup has its content.
    public Popup? Popup { get; private set; }

    public Control? Child { get; private set; }

    // The child of the popup when it is not the child of these parts. Else null.
    public Control? NewChild
    {
        get
        {
            if (source.Popup?.Child is { } child && child != Child)
                return child;

            return null;
        }
    }

    public void Follow(Control child)
    {
        Unfollow();
        Popup = source.Popup;
        Child = child;
        shownSide = null;
        child.AddHandler(InputElement.PointerWheelChangedEvent, StopWheel, RoutingStrategies.Bubble);
        PopupDecorations.ApplyWidth(child, strategy, anchorRect, source.Options, shadow);
        PopupDecorations.GiveTitle(child, source.Options);
    }

    // The side is shown when it is new. The height and the tip follow each place.
    public void Show(PlacementResult result)
    {
        if (shownSide != result.Side)
            ShowSide(result.Side);

        if (Child is null)
            return;

        // The most height goes to the child, so a ScrollViewer inside can scroll.
        var maxHeight = result.MaxHeight + shadow.Top + shadow.Bottom;
        if (!Child.MaxHeight.Equals(maxHeight))
            Child.MaxHeight = maxHeight;

        PopupDecorations.GiveTip(Child, result, source.Options);
    }

    // A change of the placement rectangle makes Avalonia call the placement callback. The custom placement does not read it.
    public void PlaceAgain()
    {
        if (Popup is null)
            return;

        var rect = Popup.PlacementRect;
        if (rect is null)
            Popup.PlacementRect = default(Rect);
        else
            Popup.PlacementRect = null;

        Popup.PlacementRect = rect;
    }

    public void Clear()
    {
        foreach (var part in PartsWithSide())
        {
            part.ClearValue(PopupAnchoring.SideProperty);
            part.ClearValue(PopupAnchoring.JoinedSideProperty);
        }

        Child?.ClearValue(Layoutable.MaxHeightProperty);
        Child?.ClearValue(Layoutable.MinWidthProperty);
        Child?.ClearValue(Layoutable.MaxWidthProperty);

        if (joinedButton is not null)
        {
            joinedButton.ClearValue(PopupAnchoring.JoinedSideProperty);
            joinedButton.Classes.Remove(TogglePopup.DropdownUpClass);
            joinedButton = null;
        }

        Unfollow();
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

        foreach (var part in PartsWithSide())
        {
            PopupAnchoring.SetSide(part, side);
            PopupAnchoring.SetJoinedSide(part, joined);
        }
    }

    private IEnumerable<Control> PartsWithSide()
    {
        if (Popup is null || Child is null)
            yield break;

        yield return Popup;
        yield return Child;
        if (PopupDecorations.CardOf(Child) is { } card)
            yield return card;
    }

    private void Unfollow()
    {
        Child?.RemoveHandler(InputElement.PointerWheelChangedEvent, StopWheel);
        Popup = null;
        Child = null;
    }

    // A wheel that the popup does not use stops at the popup, so the panel behind it does not scroll.
    private static void StopWheel(object? sender, PointerWheelEventArgs e) => e.Handled = true;

    // A card with a tip is apart from its button, so it keeps all its corners.
    private PopupSide? JoinedSideOf(PopupSide side)
    {
        if (strategy.JoinsItsButton && !PopupDecorations.ShowsTip(source.Options))
            return side;

        return null;
    }
}
