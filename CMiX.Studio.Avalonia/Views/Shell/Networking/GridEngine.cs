// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Shell.Networking;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// The columns of the engines. Each line of column names and each engine use it, so a column has one place in the whole panel.
// The columns come only from the width of the line: lines of one width have the same columns in the first layout pass.
// A part of a column that goes away lies behind the right edge, and the clip hides it.
public sealed class GridEngine : Panel
{
    // A line is narrower than the panel: OutlineThickness, PaddingPanel and PaddingSection at both sides, ScrollBarSize at the right,
    // and the left padding of a list entry, GapStartMD.
    internal const double PanelInset = 50;

    // The panel must be wider than this to show the column.
    internal const double WideLimit = 700;
    internal const double SlowestFrameLimit = 440;
    internal const double CpuLimit = 371;

    // The dot is a part of the name.
    private const double NameMinWidth = 152;
    private const double NameMinWidthNarrow = 128;

    // Room for the texts 100 and 24.0 inside a bar.
    private const double PercentMinWidth = 36;
    private const double VramMinWidth = 40;

    // Room for the name Slowest Frame and the arrow of the order.
    private const double SlowestFrameWidth = 98;
    private const double SlowestFrameWidthNarrow = 48;
    // Room for 120 s late in Turkish, the longest text of this column.
    private const double FramesPerSecondWidth = 86;

    // The name gets 2 parts of the free width, and each of the three loads gets 3.
    private const double NameShare = 2.0 / 11;

    public static readonly AttachedProperty<EngineColumn> ColumnProperty =
        AvaloniaProperty.RegisterAttached<GridEngine, Control, EngineColumn>("Column");

    public static EngineColumn GetColumn(Control part) => part.GetValue(ColumnProperty);
    public static void SetColumn(Control part, EngineColumn value) => part.SetValue(ColumnProperty, value);

    // True for a part that takes the place of all the numbers, as Lost 13 s.
    public static readonly AttachedProperty<bool> CoversNumbersProperty =
        AvaloniaProperty.RegisterAttached<GridEngine, Control, bool>("CoversNumbers");

    public static bool GetCoversNumbers(Control part) => part.GetValue(CoversNumbersProperty);
    public static void SetCoversNumbers(Control part, bool value) => part.SetValue(CoversNumbersProperty, value);

    // True for the icon button at the end of the line. A line with no button keeps the same room.
    public static readonly AttachedProperty<bool> IsAtEndProperty =
        AvaloniaProperty.RegisterAttached<GridEngine, Control, bool>("IsAtEnd");

    public static bool GetIsAtEnd(Control part) => part.GetValue(IsAtEndProperty);
    public static void SetIsAtEnd(Control part, bool value) => part.SetValue(IsAtEndProperty, value);

    static GridEngine()
    {
        AffectsParentMeasure<GridEngine>(ColumnProperty, CoversNumbersProperty, IsAtEndProperty);
        ClipToBoundsProperty.OverrideDefaultValue<GridEngine>(true);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = availableSize.Width;
        if (double.IsInfinity(width))
            width = WideLimit;

        var places = PlacesIn(width);
        var height = 0.0;
        foreach (var part in Children)
        {
            part.Measure(new Size(PlaceOf(part, places, width).Width, availableSize.Height));
            height = Math.Max(height, part.DesiredSize.Height);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var places = PlacesIn(finalSize.Width);
        foreach (var part in Children)
            part.Arrange(PlaceOf(part, places, finalSize.Width).WithHeight(finalSize.Height));

        return finalSize;
    }

    private Rect PlaceOf(Control part, Rect[] places, double lineWidth)
    {
        if (GetIsAtEnd(part))
            return EndPlaceIn(lineWidth);

        if (!GetCoversNumbers(part))
            return places[(int)GetColumn(part)];

        var first = places[(int)EngineColumn.GpuPercent];
        var last = places[(int)EngineColumn.FramesPerSecond];
        return new Rect(first.X, 0, last.Right - first.X, 0);
    }

    // The line ends as an entry with icon buttons does.
    private Rect EndPlaceIn(double lineWidth)
    {
        var size = SpaceOf("ControlHeightXS");
        return new Rect(lineWidth - SpaceOf("SpacingIcons") - size, 0, size, 0);
    }

    // The place of each column in a line, in the order of EngineColumn.
    private Rect[] PlacesIn(double lineWidth)
    {
        var gap = SpaceOf("SpacingSM");
        if (lineWidth + PanelInset > WideLimit)
            gap = SpaceOf("SpacingMD");

        var widths = WidthsIn(lineWidth, gap);
        var places = new Rect[widths.Length];
        var left = 0.0;
        for (var column = 0; column < widths.Length; column++)
        {
            if (widths[column] == 0)
            {
                places[column] = new Rect(lineWidth, 0, 0, 0);
                continue;
            }

            places[column] = new Rect(left, 0, widths[column], 0);
            left += widths[column] + gap;
        }

        return places;
    }

    // The width of each column. A column that goes away has 0.
    private double[] WidthsIn(double lineWidth, double gap)
    {
        var panelWidth = lineWidth + PanelInset;
        var widths = LeastWidthsIn(panelWidth);
        var gaps = gap * (widths.Count(width => width > 0) - 1);
        var free = EndPlaceIn(lineWidth).X - gap - gaps - widths.Sum();
        if (panelWidth > SlowestFrameLimit)
            free -= WidenLoads(widths, free);

        widths[(int)EngineColumn.Name] = Math.Max(0, widths[(int)EngineColumn.Name] + free);
        return widths;
    }

    private static double[] LeastWidthsIn(double panelWidth)
    {
        var widths = new double[Enum.GetValues<EngineColumn>().Length];
        widths[(int)EngineColumn.Name] = NameMinWidthNarrow;
        widths[(int)EngineColumn.GpuPercent] = PercentMinWidth;
        widths[(int)EngineColumn.VramUsed] = VramMinWidth;
        widths[(int)EngineColumn.FramesPerSecond] = FramesPerSecondWidth;
        if (panelWidth > CpuLimit)
            widths[(int)EngineColumn.CpuPercent] = PercentMinWidth;
        if (panelWidth > SlowestFrameLimit)
            widths[(int)EngineColumn.SlowestFrame] = SlowestFrameWidthNarrow;
        if (panelWidth > WideLimit)
        {
            widths[(int)EngineColumn.Name] = NameMinWidth;
            widths[(int)EngineColumn.SlowestFrame] = SlowestFrameWidth;
        }

        return widths;
    }

    // The three loads share the free width and get one width, on whole pixels. The name gets the rest.
    private static double WidenLoads(double[] widths, double free)
    {
        var added = 0.0;
        var name = widths[(int)EngineColumn.Name];
        var loads = widths[(int)EngineColumn.GpuPercent] + widths[(int)EngineColumn.VramUsed] + widths[(int)EngineColumn.CpuPercent];
        var shared = free + name + loads;
        var load = Math.Floor((shared - Math.Max(name, shared * NameShare)) / 3);
        for (var column = EngineColumn.GpuPercent; column <= EngineColumn.CpuPercent; column++)
        {
            var wider = Math.Max(0, load - widths[(int)column]);
            widths[(int)column] += wider;
            added += wider;
        }

        return added;
    }

    private double SpaceOf(string key)
    {
        if (this.TryFindResource(key, out var value) && value is double space)
            return space;

        return 0;
    }
}
