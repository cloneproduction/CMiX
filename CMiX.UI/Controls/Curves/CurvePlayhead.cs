// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Curves;

// Draws the playhead of the curve editor: a line over the height of the graph and a dot on the curve.
internal static class CurvePlayhead
{
    private const string PlayheadBrushKey = "OutlineActiveBrush";
    private const string PlayheadDotBrushKey = "ActiveForegroundBrush";
    private const string DimmedOpacityKey = "OpacityDimmed";

    public static void Draw(EditorCurve editor, DrawingContext context, Rect box, double thickness)
    {
        var place = PlaceOf(editor);
        if (place is null)
            return;

        var at = place.Value;
        var half = ThemeResource.Get(editor, CurvePointMarks.SizeKey, 0d) / 2;
        using (context.PushOpacity(Opacity(editor)))
        {
            context.DrawLine(new Pen(ThemeResource.Find<IBrush>(editor, PlayheadBrushKey), thickness), new Point(at.X, box.Top), new Point(at.X, box.Bottom));
            context.DrawEllipse(ThemeResource.Find<IBrush>(editor, PlayheadDotBrushKey), null, at, half, half);
        }
    }

    // The place of the dot of the playhead on the curve, or null when the graph shows no playhead.
    public static Point? PlaceOf(EditorCurve editor)
    {
        var curve = editor.Curve;
        var phase = editor.Playhead;
        if (curve is null || !CurveAxisStrategy.Of(editor.Axis).ShowsPlayhead || double.IsNaN(phase) || phase < 0)
            return null;

        var x = (float)Math.Min(phase, 1d);
        return GraphFrame.PlaceOf(GraphFrame.BoxOf(editor), x, CurveEditMath.TimeAt(curve.Points, x));
    }

    private static double Opacity(EditorCurve editor)
    {
        if (!editor.IsPlayheadDimmed)
            return 1;
        return ThemeResource.Get(editor, DimmedOpacityKey, 1d);
    }
}
