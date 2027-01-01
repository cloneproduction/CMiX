// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;

namespace CMiX.UI.Controls.Curves;

// The line of the curve. It is built again only when the curve, the axis or the size changes. A move of the playhead keeps it.
internal sealed class CurveLine
{
    private StreamGeometry? _geometry;
    private Size _size;

    // The curve or the axis changed.
    public void Clear() => _geometry = null;

    public StreamGeometry GeometryOf(IReadOnlyList<CurvePoint> points, CurveAxis axis, Rect box)
    {
        if (_geometry is null || _size != box.Size)
        {
            _geometry = Build(points, axis, box);
            _size = box.Size;
        }
        return _geometry;
    }

    // One sample for each pixel of the width.
    public static StreamGeometry Build(IReadOnlyList<CurvePoint> points, CurveAxis axis, Rect box)
    {
        var count = Math.Max(2, (int)Math.Ceiling(box.Width) + 1);
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            var strategy = CurveAxisStrategy.Of(axis);
            figure.BeginFigure(GraphFrame.PlaceOf(box, 0f, strategy.ValueAt(points, 0f)), false);
            for (var i = 1; i < count; i++)
            {
                var x = (float)i / (count - 1);
                figure.LineTo(GraphFrame.PlaceOf(box, x, strategy.ValueAt(points, x)));
            }

            figure.EndFigure(false);
        }

        return geometry;
    }
}
