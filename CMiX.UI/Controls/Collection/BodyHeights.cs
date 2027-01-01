// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Panels;

namespace CMiX.UI.Controls.Collection;

// Gives the height for the place of a body that is not made yet. The ScrollViewer around the cards keeps the last height of each kind of body.
// The last measured height counts at each width: the bodies in the window measure again when the panel gets another width, and the places follow.
internal sealed class BodyHeights
{
    private const double OpenHeightWhenNoneIsKnown = 300;
    private const double ClosedHeightWhenNoneIsKnown = 24;

    // IsInside: the place is inside another place.
    private readonly record struct Kind(Type Type, bool IsOpen, bool IsInside);

    private static readonly AttachedProperty<BodyHeights?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<BodyHeights, ScrollViewer, BodyHeights?>("Instance");

    private readonly Dictionary<Kind, double> heights = [];

    // Raised when the height of a kind changes.
    public event Action? Changed;

    // With no ScrollViewer around it, a control has heights of its own.
    public static BodyHeights Around(Control control)
    {
        if (control.FindAncestorOfType<ScrollViewer>() is not { } scroller)
            return new BodyHeights();

        if (scroller.GetValue(InstanceProperty) is { } known)
            return known;

        var made = new BodyHeights();
        scroller.SetValue(InstanceProperty, made);
        return made;
    }

    // The height of the place of a body of this height. The body of the card does not give the space below the last section, but a place has no section.
    public static double OfPlaceOf(Control control, double height)
    {
        if (control.GetVisualParent() is PanelSectionBody around && StackPanelSections.LastPartOf(control) is ExpanderIndented last)
            return height - around.SpaceOf(last);

        return height;
    }

    // The place has content.
    private static Kind KindOf(ContentControlInTurn place) =>
        new(place.Content!.GetType(), place.IsOpen, place.FindAncestorOfType<ContentControlInTurn>() is not null);

    // The parts between are measured again too, so the outer part never keeps a height with an old place in it.
    public static void MeasureAgain(Visual from, Layoutable upTo)
    {
        for (Visual? part = from; part is not null && part != upTo; part = part.GetVisualParent())
            (part as Layoutable)?.InvalidateMeasure();
        upTo.InvalidateMeasure();
    }

    public void Keep(ContentControlInTurn place, double height)
    {
        var kind = KindOf(place);
        if (heights.TryGetValue(kind, out var known) && known == height)
            return;

        heights[kind] = height;
        Changed?.Invoke();
    }

    // The last height of the kind, else of its type at the other depth, else the middle of the heights with the same state at the same depth.
    public double HeightFor(ContentControlInTurn place)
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
