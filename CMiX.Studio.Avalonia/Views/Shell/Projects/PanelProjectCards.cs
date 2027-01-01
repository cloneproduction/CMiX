// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// Columns of equal width that fill the line, as repeat(auto-fill, minmax(min, 1fr)) in CSS. The cards of a line have one height.
public sealed class PanelProjectCards : Panel
{
    public static readonly StyledProperty<double> MinColumnWidthProperty = AvaloniaProperty.Register<PanelProjectCards, double>(nameof(MinColumnWidth));
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<PanelProjectCards, double>(nameof(Spacing));

    static PanelProjectCards() => AffectsMeasure<PanelProjectCards>(MinColumnWidthProperty, SpacingProperty);

    public double MinColumnWidth { get => GetValue(MinColumnWidthProperty); set => SetValue(MinColumnWidthProperty, value); }
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = availableSize.Width;
        if (double.IsInfinity(width))
            width = Math.Max(0, Children.Count * (MinColumnWidth + Spacing) - Spacing);
        var count = ColumnCountIn(width);
        for (var index = 0; index < Children.Count; index++)
            Children[index].Measure(new Size(ColumnIn(width, count, index % count).Width, double.PositiveInfinity));

        return new Size(width, Math.Max(0, Children.Chunk(count).Sum(line => HeightOf(line) + Spacing) - Spacing));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var count = ColumnCountIn(finalSize.Width);
        var top = 0.0;
        foreach (var line in Children.Chunk(count))
        {
            for (var column = 0; column < line.Length; column++)
                line[column].Arrange(ColumnIn(finalSize.Width, count, column).WithY(top).WithHeight(HeightOf(line)));
            top += HeightOf(line) + Spacing;
        }
        return finalSize;
    }

    private static double HeightOf(Control[] line) => line.Max(card => card.DesiredSize.Height);
    private int ColumnCountIn(double width) => Math.Max(1, (int)((width + Spacing) / (MinColumnWidth + Spacing)));

    // On whole pixels: the widths can differ by one pixel, and the last column ends at the edge.
    private Rect ColumnIn(double width, int count, int column)
    {
        var scale = LayoutHelper.GetLayoutScale(this);
        var gap = LayoutHelper.RoundLayoutValue(Spacing, scale);
        var step = (width + gap) / count;
        var left = LayoutHelper.RoundLayoutValue(column * step, scale);
        return new Rect(left, 0, LayoutHelper.RoundLayoutValue((column + 1) * step, scale) - gap - left, 0);
    }
}
