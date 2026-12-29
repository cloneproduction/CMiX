// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Graphs;

// Shows the last values as bars, with the newest at the right. It takes no input.
// The owner gives a new list for each change: a change inside the same list does not draw the graph again.
public class GraphHistory : TemplatedControl
{
    private const string GapKey = "OutlineStrokeThickness";

    static GraphHistory()
    {
        AffectsRender<GraphHistory>(ValuesProperty, CountProperty, MinimumTopProperty, BackgroundProperty, ForegroundProperty,
            CornerRadiusProperty, PaddingProperty);
    }

    public static readonly StyledProperty<IReadOnlyList<double>?> ValuesProperty =
        AvaloniaProperty.Register<GraphHistory, IReadOnlyList<double>?>(nameof(Values));
    public IReadOnlyList<double>? Values
    {
        get => GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    // The number of places. With fewer values, the places at the left stay empty. With more, only the newest values show.
    public static readonly StyledProperty<int> CountProperty =
        AvaloniaProperty.Register<GraphHistory, int>(nameof(Count), 60);
    public int Count
    {
        get => GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    // The least value at the top of the graph, so small values do not fill it.
    public static readonly StyledProperty<double> MinimumTopProperty =
        AvaloniaProperty.Register<GraphHistory, double>(nameof(MinimumTop));
    public double MinimumTop
    {
        get => GetValue(MinimumTopProperty);
        set => SetValue(MinimumTopProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var box = GraphFrame.BoxOf(this);
        GraphFrame.DrawBackground(this, context, box);

        var gap = ThemeResource.Get(this, GapKey, 0d);
        var bars = GraphHistoryGeometry.Bars(Values, Count, MinimumTop, box.Deflate(Padding), gap, LayoutHelper.GetLayoutScale(this));
        foreach (var bar in bars)
            context.DrawRectangle(Foreground, null, bar);
    }
}
