// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace CMiX.UI.Controls.Graphs;

// The frame that the graphs share: the size for an aspect, the box, the background and the corners of a fill at the edge.
internal static class GraphFrame
{
    // The height of a graph on the Time axis for each unit of its width. A read-only graph takes no input, so it is flatter.
    public const double AspectTime = 0.5;
    public const double AspectTimeReadOnly = 0.25;

    // The graph takes the width it gets and the height of its aspect. With no width, the height gives the width.
    public static Size SizeOf(Size availableSize, double aspect)
    {
        var width = availableSize.Width;
        if (double.IsInfinity(width))
            width = availableSize.Height / aspect;
        if (double.IsInfinity(width))
            width = 0;
        return new Size(width, width * aspect);
    }

    public static Rect BoxOf(TemplatedControl control) => new Rect(control.Bounds.Size);

    public static void DrawBackground(TemplatedControl control, DrawingContext context, Rect box) =>
        context.DrawRectangle(control.Background, null, new RoundedRect(box, control.CornerRadius));

    // A part of the first or the last of count columns takes the round corner of the graph where it touches the top or the bottom.
    // The inset of the part makes its radius smaller by the same amount, so it follows the outline.
    public static CornerRadius CornersAt(CornerRadius corners, int index, int count, Rect part, Rect box, double inset)
    {
        var isFirst = index == 0;
        var isLast = index == count - 1;
        var touchesTop = part.Top <= box.Top;
        var touchesBottom = part.Bottom >= box.Bottom;

        var topLeft = 0d;
        if (isFirst && touchesTop)
            topLeft = Math.Max(0, corners.TopLeft - inset);
        var topRight = 0d;
        if (isLast && touchesTop)
            topRight = Math.Max(0, corners.TopRight - inset);
        var bottomRight = 0d;
        if (isLast && touchesBottom)
            bottomRight = Math.Max(0, corners.BottomRight - inset);
        var bottomLeft = 0d;
        if (isFirst && touchesBottom)
            bottomLeft = Math.Max(0, corners.BottomLeft - inset);
        return new CornerRadius(topLeft, topRight, bottomRight, bottomLeft);
    }

    // The place of a value in the box of a graph: X goes right and Y goes up, from 0 to 1 over the box.
    public static Point PlaceOf(Rect box, float x, float y) =>
        new Point(box.X + x * box.Width, box.Bottom - y * box.Height);
}
