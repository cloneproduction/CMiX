// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;

namespace CMiX.UI.Controls.Graphs;

// The boxes of the bars of a GraphHistory. Each edge is on a whole device pixel, so every bar is sharp and every gap has one width.
internal static class GraphHistoryGeometry
{
    // One bar for each of the newest count values, from the left. The last value is at the right end. A value that is not
    // above zero has no bar. The highest value that shows, or minimumTop when it is higher, has the height of the box.
    public static IReadOnlyList<Rect> Bars(IReadOnlyList<double>? values, int count, double minimumTop, Rect box, double gap, double scale)
    {
        var bars = new List<Rect>();
        if (values is null || count <= 0)
            return bars;

        var left = (int)Math.Round(box.Left * scale);
        var bottom = (int)Math.Round(box.Bottom * scale);
        var width = (int)Math.Round(box.Right * scale) - left;
        var height = bottom - (int)Math.Round(box.Top * scale);
        if (width <= 0 || height <= 0)
            return bars;

        var shown = values.Skip(values.Count - count).ToList();
        var top = Math.Max(minimumTop, shown.Where(HasBar).DefaultIfEmpty().Max());
        var firstPlace = count - shown.Count;
        var gapPixels = GapPixels(width, count, gap, scale);
        for (var index = 0; index < shown.Count; index++)
        {
            if (!HasBar(shown[index]))
                continue;

            var start = PlaceStart(firstPlace + index, width, count, gapPixels);
            var end = PlaceStart(firstPlace + index + 1, width, count, gapPixels) - gapPixels;
            var barHeight = Math.Max(1, (int)Math.Round(shown[index] / top * height));
            bars.Add(new Rect((left + start) / scale, (bottom - barHeight) / scale, (end - start) / scale, barHeight / scale));
        }
        return bars;
    }

    private static bool HasBar(double value) => double.IsFinite(value) && value > 0;

    // The bars have no gap when a place has no room for a gap and one pixel of a bar.
    private static int GapPixels(int width, int count, double gap, double scale)
    {
        var pixels = (int)Math.Round(gap * scale);
        if (width + pixels < count * (pixels + 1))
            return 0;

        return pixels;
    }

    // The last place ends at the width, with no gap after it.
    private static int PlaceStart(int place, int width, int count, int gapPixels) =>
        (int)Math.Floor((double)place * (width + gapPixels) / count);
}
