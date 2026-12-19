// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Panels;

// The footer of a window: the hints at the start, then the entry, centered in the zone at the right of the hints.
// The entry keeps EntryMinWidth and cuts the hints. While the hints are empty, the entry keeps its last zone.
public class PanelFooter : Panel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PanelFooter, double>(nameof(Spacing));

    public static readonly StyledProperty<double> EntryMinWidthProperty =
        AvaloniaProperty.Register<PanelFooter, double>(nameof(EntryMinWidth));

    private double hintsWidth;
    private double entryWidth;
    private double? lastZone;

    static PanelFooter()
    {
        AffectsMeasure<PanelFooter>(SpacingProperty, EntryMinWidthProperty);
        AffectsArrange<PanelFooter>(SpacingProperty, EntryMinWidthProperty);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double EntryMinWidth
    {
        get => GetValue(EntryMinWidthProperty);
        set => SetValue(EntryMinWidthProperty, value);
    }

    private Control? Hints => ChildAt(0);

    private Control? Entry => ChildAt(1);

    private Control? ChildAt(int index)
    {
        if (index < Children.Count)
            return Children[index];
        return null;
    }

    private struct FooterLayout
    {
        public double Hints;
        public double Zone;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var hints = Hints;
        var entry = Entry;
        if (hints is null || entry is null)
            return base.MeasureOverride(availableSize);

        var unbounded = new Size(double.PositiveInfinity, availableSize.Height);
        hints.Measure(unbounded);
        entry.Measure(unbounded);
        hintsWidth = hints.DesiredSize.Width;
        entryWidth = entry.DesiredSize.Width;

        var width = availableSize.Width;
        if (double.IsInfinity(width))
            width = NaturalWidth();

        var layout = LayoutFor(width);
        UpdateLastZone(layout);
        hints.Measure(new Size(layout.Hints, availableSize.Height));
        // A measure at the whole width lets a new entry lay out the footer again. The arrange gives the zone and cuts the text.
        entry.Measure(new Size(width, availableSize.Height));
        var height = Math.Max(hints.DesiredSize.Height, entry.DesiredSize.Height);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var hints = Hints;
        var entry = Entry;
        if (hints is null || entry is null)
            return base.ArrangeOverride(finalSize);

        var layout = LayoutFor(finalSize.Width);
        hints.Arrange(new Rect(0, 0, layout.Hints, finalSize.Height));
        var shown = Math.Min(entry.DesiredSize.Width, layout.Zone);
        var zoneLeft = finalSize.Width - layout.Zone;
        var left = zoneLeft + (layout.Zone - shown) / 2;
        entry.Arrange(new Rect(left, 0, shown, finalSize.Height));
        return finalSize;
    }

    // The width of the children side by side, for a parent that gives an infinite width.
    private double NaturalWidth()
    {
        if (!HasHints())
            return entryWidth;
        if (!HasEntry())
            return hintsWidth;
        return hintsWidth + Spacing + entryWidth;
    }

    private bool HasHints() => Hints!.IsVisible;

    private bool HasEntry() => Entry!.IsVisible && entryWidth > 0;

    private FooterLayout LayoutFor(double available)
    {
        if (!HasEntry())
            return new FooterLayout { Hints = available, Zone = 0 };
        var zone = ZoneFor(available);
        if (!HasHints())
            return new FooterLayout { Hints = 0, Zone = zone };
        return new FooterLayout { Hints = Math.Max(0, available - zone - Spacing), Zone = zone };
    }

    // The width of the zone of the entry, at the right end of the footer.
    private double ZoneFor(double available)
    {
        if (!HasHints())
            return available;
        if (hintsWidth == 0)
        {
            if (lastZone is double last)
                return Math.Min(last, available);
            return available;
        }
        var entry = Math.Min(entryWidth, available);
        var rest = available - hintsWidth - Spacing;
        var zone = Math.Max(rest, Math.Min(entry, EntryMinWidth));
        return Math.Min(zone, available);
    }

    private void UpdateLastZone(FooterLayout layout)
    {
        if (HasEntry())
            lastZone = layout.Zone;
        else
            lastZone = null;
    }
}
