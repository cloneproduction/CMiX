// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// Gives the height for a place that has no height of its own. The ScrollViewer around the cards keeps the last height of each kind of card.
// The last measured height counts at each width: the cards in the window measure again when the panel gets another width, and the places follow.
internal sealed class CardHeights
{
    private const double OpenHeightWhenNoneIsKnown = 300;
    private const double ClosedHeightWhenNoneIsKnown = 24;

    // IsInside: the place is inside another place.
    private readonly record struct Kind(Type Type, bool IsOpen, bool IsInside);

    private static readonly AttachedProperty<CardHeights?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<CardHeights, ScrollViewer, CardHeights?>("Instance");

    private readonly Dictionary<Kind, double> heights = [];

    // Raised when the height of a kind changes.
    public event Action? Changed;

    // With no ScrollViewer around it, a control has heights of its own.
    public static CardHeights Around(Control control)
    {
        if (control.FindAncestorOfType<ScrollViewer>() is not { } scroller)
            return new CardHeights();

        if (scroller.GetValue(InstanceProperty) is { } known)
            return known;

        var made = new CardHeights();
        scroller.SetValue(InstanceProperty, made);
        return made;
    }

    // The place has content.
    private static Kind KindOf(ContentControlNearView place) =>
        new(place.Content!.GetType(), place.IsOpen, place.FindAncestorOfType<ContentControlNearView>() is not null);

    public void Keep(ContentControlNearView place, double height)
    {
        var kind = KindOf(place);
        if (heights.TryGetValue(kind, out var known) && known == height)
            return;

        heights[kind] = height;
        Changed?.Invoke();
    }

    // The last height of the kind, else of its type at the other depth, else the middle of the heights with the same state at the same depth.
    public double HeightFor(ContentControlNearView place)
    {
        var kind = KindOf(place);
        if (heights.TryGetValue(kind, out var known) || heights.TryGetValue(kind with { IsInside = !kind.IsInside }, out known))
            return known;

        var alike = heights.Where(pair => pair.Key.IsOpen == kind.IsOpen && pair.Key.IsInside == kind.IsInside).Select(pair => pair.Value).Order().ToList();
        if (alike.Count > 0)
            return alike[alike.Count / 2];

        if (kind.IsOpen)
            return OpenHeightWhenNoneIsKnown;

        return ClosedHeightWhenNoneIsKnown;
    }
}
