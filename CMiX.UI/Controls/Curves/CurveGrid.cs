// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Curves;

// Draws the grid under the curve: the bands of the Time axis, or the square grid and the diagonal of the Value axis.
internal static class CurveGrid
{
    private const string GridBrushKey = "SeparatorBrush";
    private const string DiagonalBrushKey = "OutlineWidgetBrush";

    public static void DrawBands(EditorCurve editor, DrawingContext context, CurveEdit curve, Rect box, double thickness)
    {
        GraphBands.DrawBands(editor, context, box, editor.Grid, curve.GridColumns, curve.GridRows, thickness);
        GraphBands.DrawLabels(editor, context, box, editor.Grid);
    }

    public static void DrawLines(EditorCurve editor, DrawingContext context, CurveEdit curve, Rect box, double thickness)
    {
        var pen = new Pen(ThemeResource.Find<IBrush>(editor, GridBrushKey), thickness);
        for (var i = 1; i < curve.GridColumns; i++)
        {
            var x = box.X + box.Width * i / curve.GridColumns;
            context.DrawLine(pen, new Point(x, box.Top), new Point(x, box.Bottom));
        }

        for (var i = 1; i < curve.GridRows; i++)
        {
            var y = box.Y + box.Height * i / curve.GridRows;
            context.DrawLine(pen, new Point(box.Left, y), new Point(box.Right, y));
        }
    }

    public static void DrawDiagonal(EditorCurve editor, DrawingContext context, Rect box, double thickness)
    {
        var pen = new Pen(ThemeResource.Find<IBrush>(editor, DiagonalBrushKey), thickness, DashStyle.Dash);
        context.DrawLine(pen, box.BottomLeft, box.TopRight);
    }
}
