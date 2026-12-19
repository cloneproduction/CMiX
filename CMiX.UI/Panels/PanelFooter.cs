// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Panels;

// The footer of a window: the hints at the start, then the notice, centered in the zone at the right of the hints.
// The notice keeps NoticeMinWidth and cuts the hints. While the hints are empty, the notice keeps its last zone.
public class PanelFooter : Panel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PanelFooter, double>(nameof(Spacing));

    public static readonly StyledProperty<double> NoticeMinWidthProperty =
        AvaloniaProperty.Register<PanelFooter, double>(nameof(NoticeMinWidth));

    private double hintsWidth;
    private double noticeWidth;
    private double? lastZone;

    static PanelFooter()
    {
        AffectsMeasure<PanelFooter>(SpacingProperty, NoticeMinWidthProperty);
        AffectsArrange<PanelFooter>(SpacingProperty, NoticeMinWidthProperty);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double NoticeMinWidth
    {
        get => GetValue(NoticeMinWidthProperty);
        set => SetValue(NoticeMinWidthProperty, value);
    }

    private Control? Hints => ChildAt(0);

    private Control? Notice => ChildAt(1);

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
        var notice = Notice;
        if (hints is null || notice is null)
            return base.MeasureOverride(availableSize);

        var unbounded = new Size(double.PositiveInfinity, availableSize.Height);
        hints.Measure(unbounded);
        notice.Measure(unbounded);
        hintsWidth = hints.DesiredSize.Width;
        noticeWidth = notice.DesiredSize.Width;

        var width = availableSize.Width;
        if (double.IsInfinity(width))
            width = NaturalWidth();

        var layout = LayoutFor(width);
        UpdateLastZone(layout);
        hints.Measure(new Size(layout.Hints, availableSize.Height));
        // A measure at the whole width lets a new notice lay out the footer again. The arrange gives the zone and cuts the text.
        notice.Measure(new Size(width, availableSize.Height));
        var height = Math.Max(hints.DesiredSize.Height, notice.DesiredSize.Height);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var hints = Hints;
        var notice = Notice;
        if (hints is null || notice is null)
            return base.ArrangeOverride(finalSize);

        var layout = LayoutFor(finalSize.Width);
        hints.Arrange(new Rect(0, 0, layout.Hints, finalSize.Height));
        var shown = Math.Min(notice.DesiredSize.Width, layout.Zone);
        var zoneLeft = finalSize.Width - layout.Zone;
        var left = zoneLeft + (layout.Zone - shown) / 2;
        notice.Arrange(new Rect(left, 0, shown, finalSize.Height));
        return finalSize;
    }

    // The width of the children side by side, for a parent that gives an infinite width.
    private double NaturalWidth()
    {
        if (!HasHints())
            return noticeWidth;
        if (!HasNotice())
            return hintsWidth;
        return hintsWidth + Spacing + noticeWidth;
    }

    private bool HasHints() => Hints!.IsVisible;

    private bool HasNotice() => Notice!.IsVisible && noticeWidth > 0;

    private FooterLayout LayoutFor(double available)
    {
        if (!HasNotice())
            return new FooterLayout { Hints = available, Zone = 0 };
        var zone = ZoneFor(available);
        if (!HasHints())
            return new FooterLayout { Hints = 0, Zone = zone };
        return new FooterLayout { Hints = Math.Max(0, available - zone - Spacing), Zone = zone };
    }

    // The width of the zone of the notice, at the right end of the footer.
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
        var notice = Math.Min(noticeWidth, available);
        var rest = available - hintsWidth - Spacing;
        var zone = Math.Max(rest, Math.Min(notice, NoticeMinWidth));
        return Math.Min(zone, available);
    }

    private void UpdateLastZone(FooterLayout layout)
    {
        if (HasNotice())
            lastZone = layout.Zone;
        else
            lastZone = null;
    }
}
