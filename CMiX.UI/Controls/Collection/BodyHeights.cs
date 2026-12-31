// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.UI.Panels;

namespace CMiX.UI.Controls.Collection;

// Gives the height for the place of a body that is not made yet. The ScrollViewer around the cards keeps the last height of each type of item.
// The last measured height counts at each width: the bodies in the window measure again when the panel gets another width, and the places follow.
internal sealed class BodyHeights
{
    private const double HeightWhenNoneIsKnown = 300;

    private static readonly AttachedProperty<BodyHeights?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<BodyHeights, ScrollViewer, BodyHeights?>("Instance");

    private readonly Dictionary<Type, double> heights = [];

    // Raised when the height of a type changes.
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

    public void Keep(object item, double height)
    {
        if (heights.TryGetValue(item.GetType(), out var known) && known == height)
            return;

        heights[item.GetType()] = height;
        Changed?.Invoke();
    }

    // The last height of the type, else the middle of the known heights.
    public double HeightFor(object item)
    {
        if (heights.TryGetValue(item.GetType(), out var known))
            return known;

        if (heights.Count == 0)
            return HeightWhenNoneIsKnown;

        return heights.Values.Order().ElementAt(heights.Count / 2);
    }
}
