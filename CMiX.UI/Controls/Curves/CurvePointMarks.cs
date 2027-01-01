// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Curves;

// Draws the marks of the points of the curve editor, and finds the point under the pointer.
internal static class CurvePointMarks
{
    public const string SizeKey = "IndicatorSize";
    private const string ReachSizeKey = "ControlHeightXS";

    // A selected point is filled with the brush of the curve. Another point is filled with the background.
    public static void Draw(EditorCurve editor, DrawingContext context, CurveEdit curve, Rect box, double thickness)
    {
        var half = ThemeResource.Get(editor, SizeKey, 0d) / 2;
        var pen = new Pen(editor.CurveBrush, thickness);
        for (var i = 0; i < curve.Points.Count; i++)
        {
            var point = curve.Points[i];
            var fill = editor.Background;
            if (curve.Selection.Contains(i))
                fill = editor.CurveBrush;
            DrawPoint(context, point.Shape, GraphFrame.PlaceOf(box, point.X, point.Y), half, fill, pen);
        }
    }

    // Smooth is a circle, Corner a diamond and Hold a square.
    private static void DrawPoint(DrawingContext context, CurvePointShape shape, Point center, double half, IBrush? fill, IPen pen)
    {
        if (shape == CurvePointShape.Corner)
        {
            context.DrawGeometry(fill, pen, Diamond(center, half * Math.Sqrt(2)));
            return;
        }

        if (shape == CurvePointShape.Hold)
        {
            context.DrawRectangle(fill, pen, new Rect(center.X - half, center.Y - half, half * 2, half * 2));
            return;
        }

        context.DrawEllipse(fill, pen, center, half, half);
    }

    private static StreamGeometry Diamond(Point center, double reach)
    {
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(new Point(center.X, center.Y - reach), true);
            figure.LineTo(new Point(center.X + reach, center.Y));
            figure.LineTo(new Point(center.X, center.Y + reach));
            figure.LineTo(new Point(center.X - reach, center.Y));
            figure.EndFigure(true);
        }

        return geometry;
    }

    // The index of the point nearest to the place, inside half of ControlHeightXS, or -1.
    public static int PointAt(EditorCurve editor, CurveEdit curve, Point place)
    {
        var box = GraphFrame.BoxOf(editor);
        var nearest = ThemeResource.Get(editor, ReachSizeKey, 0d) / 2;
        var found = -1;
        for (var i = 0; i < curve.Points.Count; i++)
        {
            var point = GraphFrame.PlaceOf(box, curve.Points[i].X, curve.Points[i].Y);
            var dx = point.X - place.X;
            var dy = point.Y - place.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance > nearest)
                continue;

            nearest = distance;
            found = i;
        }

        return found;
    }
}
