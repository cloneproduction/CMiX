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
// When there are more, the card that is out for the longest time goes. In a long list, another place of the list can take that card for its item.
internal sealed class CardsOut
{
    private const int MostCards = 24;

    private static readonly AttachedProperty<CardsOut?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<CardsOut, ScrollViewer, CardsOut?>("Instance");

    // The longest out is first.
    private readonly List<ContentControlNearView> places = [];
    private bool trimIsPosted;

    // A place inside a card that is out of the window has only logical parents up to the ScrollViewer.
    // With no ScrollViewer around it, a place has a limit of its own.
    public static CardsOut Around(ContentControlNearView place)
    {
        if (place.FindLogicalAncestorOfType<ScrollViewer>() is not { } scroller)
            return new CardsOut();

        if (scroller.GetValue(InstanceProperty) is { } known)
            return known;

        var made = new CardsOut();
        scroller.SetValue(InstanceProperty, made);
        return made;
    }

    // Until the place leaves the logical tree, also while its card is in the window.
    public void Watch(ContentControlNearView place) => place.DetachedFromLogicalTree += OnPlaceDetached;

    public void Add(ContentControlNearView place)
    {
        Enter(place);
        Trim();
    }

    // Avalonia goes through the logical children during the call, so a card can go only in a later job.
    public void AddInAttach(ContentControlNearView place)
    {
        Enter(place);
        if (trimIsPosted)
            return;

        trimIsPosted = true;
        Dispatcher.UIThread.Post(TrimLater, DispatcherPriority.Background);
    }

    public void Remove(ContentControlNearView place) => places.Remove(place);

    // The place whose card can go to this place: the card has an item of the same type and is out for the longest time.
    // Null when the place makes a new card. In a list of MostCards items or less, each item keeps its own card.
    public ContentControlNearView? GiverFor(ContentControlNearView place)
    {
        if (ItemsControlCards.Of(place) is not { ItemCount: > MostCards } list)
            return null;

        return places.Find(other => ItemsControlCards.Of(other) == list && other.Content!.GetType() == place.Content!.GetType());
    }

    private void Enter(ContentControlNearView place)
    {
        Remove(place);
        places.Add(place);
    }

    // The card of a place that goes alone goes at once. When the whole list goes, Avalonia goes through its children now, and the card goes with it.
    private void OnPlaceDetached(object? sender, LogicalTreeAttachmentEventArgs e)
    {
        var place = (ContentControlNearView)sender!;
        place.DetachedFromLogicalTree -= OnPlaceDetached;
        Remove(place);
        if (place.CardControl?.Parent is ItemsControlCards and ILogical { IsAttachedToLogicalTree: true })
            place.DropCard();
    }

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
    private static int CardsOf(ContentControlNearView place) => 1 + CardsIn(place.CardControl!);

    private static int CardsIn(Visual part)
    {
        var count = 0;
        if (part is ContentControlNearView { IsCardInTheWindow: true })
            count = 1;
        foreach (var child in part.GetVisualChildren())
            count += CardsIn(child);
        return count;
    }
}
