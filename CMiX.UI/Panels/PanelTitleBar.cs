// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Panels;

// The title bar of a window: the start, the title and the end. The title is in the middle of the bar.
// It moves aside when the start or the end needs the room, and it is cut last.
public class PanelTitleBar : Panel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PanelTitleBar, double>(nameof(Spacing));

    static PanelTitleBar()
    {
        AffectsMeasure<PanelTitleBar>(SpacingProperty);
    }

    // The least space between the title and the parts at its two sides.
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count != 3)
            return base.MeasureOverride(availableSize);

        var unbounded = new Size(double.PositiveInfinity, availableSize.Height);
        Children[0].Measure(unbounded);
        Children[2].Measure(unbounded);
        var sides = Children[0].DesiredSize.Width + Children[2].DesiredSize.Width + 2 * Spacing;
        Children[1].Measure(new Size(Math.Max(0, availableSize.Width - sides), availableSize.Height));

        var height = 0.0;
        foreach (var child in Children)
            height = Math.Max(height, child.DesiredSize.Height);
        var natural = sides + Children[1].DesiredSize.Width;
        return new Size(Math.Min(natural, availableSize.Width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count != 3)
            return base.ArrangeOverride(finalSize);

        var end = Children[2].DesiredSize.Width;
        var endLeft = Math.Max(0, finalSize.Width - end);
        var start = Math.Min(Children[0].DesiredSize.Width, endLeft);
        var first = start + Spacing;
        var last = endLeft - Spacing;
        var title = Math.Min(Children[1].DesiredSize.Width, Math.Max(0, last - first));
        var centered = (finalSize.Width - title) / 2;
        var titleLeft = Math.Max(first, Math.Min(centered, last - title));

        Children[0].Arrange(new Rect(0, 0, start, finalSize.Height));
        Children[1].Arrange(new Rect(titleLeft, 0, title, finalSize.Height));
        Children[2].Arrange(new Rect(endLeft, 0, end, finalSize.Height));
        return finalSize;
    }
}
