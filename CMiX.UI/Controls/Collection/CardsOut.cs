// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// The places whose card is out of the window, for one ScrollViewer. At most MostCards cards stay, with the cards inside them.
// When there are more, the card that is out for the longest time goes.
internal sealed class CardsOut
{
    private const int MostCards = 24;

    private static readonly AttachedProperty<CardsOut?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<CardsOut, ScrollViewer, CardsOut?>("Instance");

    // The longest out is first.
    private readonly List<ContentControlInTurn> places = [];
    private bool trimIsPosted;

    // A place inside a card that is out of the window has only logical parents up to the ScrollViewer.
    // With no ScrollViewer around it, a place has a limit of its own.
    public static CardsOut Around(ContentControlInTurn place)
    {
        if (place.FindLogicalAncestorOfType<ScrollViewer>() is not { } scroller)
            return new CardsOut();

        if (scroller.GetValue(InstanceProperty) is { } known)
            return known;

        var made = new CardsOut();
        scroller.SetValue(InstanceProperty, made);
        return made;
    }

    public void Add(ContentControlInTurn place)
    {
        Enter(place);
        Trim();
    }

    // Avalonia goes through the logical children during the call, so a card can go only in a later job.
    public void AddInAttach(ContentControlInTurn place)
    {
        Enter(place);
        if (trimIsPosted)
            return;

        trimIsPosted = true;
        Dispatcher.UIThread.Post(TrimLater, DispatcherPriority.Background);
    }

    public void Remove(ContentControlInTurn place)
    {
        if (places.Remove(place))
            place.DetachedFromLogicalTree -= OnPlaceDetached;
    }

    private void Enter(ContentControlInTurn place)
    {
        Remove(place);
        places.Add(place);
        place.DetachedFromLogicalTree += OnPlaceDetached;
    }

    // The card stays a child of its place: Avalonia goes through the logical children now.
    private void OnPlaceDetached(object? sender, LogicalTreeAttachmentEventArgs e) => Remove((ContentControlInTurn)sender!);

    private void TrimLater()
    {
        trimIsPosted = false;
        Trim();
    }

    // The places inside a card that goes leave the list too.
    private void Trim()
    {
        while (places.Sum(CardsOf) > MostCards)
            places[0].DropCard();
    }

    // The card of the place and the cards that are still in it. A card that left it before has its own line in the list.
    private static int CardsOf(ContentControlInTurn place) => 1 + place.GetLogicalChildren().OfType<Visual>().Sum(CardsIn);

    private static int CardsIn(Visual part)
    {
        var count = 0;
        if (part is ContentControlInTurn { IsBodyInTheWindow: true })
            count = 1;
        foreach (var child in part.GetVisualChildren())
            count += CardsIn(child);
        return count;
    }
}
