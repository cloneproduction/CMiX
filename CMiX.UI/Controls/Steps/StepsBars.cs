// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Steps;

// Draws the fill of the bars of the steps editor. The editor gives the box and the state of each bar.
internal static class StepsBars
{
    private const string FillBrushKey = "SliderFillBrush";
    private const string FillHoverBrushKey = "SliderFillHoverBrush";
    private const string FillPressedBrushKey = "SliderFillPressedBrush";
    private const string FillLitBrushKey = "TextMutedBrush";
    private const string DimmedOpacityKey = "OpacityDimmed";

    public static void Draw(EditorSteps editor, DrawingContext context, Rect box, double thickness)
    {
        for (var index = 0; index < editor.Count; index++)
        {
            var bar = editor.BarBox(index);
            if (bar.Width <= 0 || bar.Height <= 0)
                continue;
            var shape = new RoundedRect(bar, GraphFrame.CornersAt(editor.CornerRadius, index, editor.Count, bar, box, thickness));
            if (editor.IsPlayheadDimmed && index == editor.LitIndex())
                DrawDimmedLitBar(editor, context, shape, index);
            else
                context.DrawRectangle(BarBrush(editor, index), null, shape);
        }
    }

    // The bar at rest shows through the faint light bar.
    private static void DrawDimmedLitBar(EditorSteps editor, DrawingContext context, RoundedRect shape, int index)
    {
        context.DrawRectangle(BarBrushAtRest(editor, index), null, shape);
        using (context.PushOpacity(ThemeResource.Get(editor, DimmedOpacityKey, 1d)))
            context.DrawRectangle(BarBrush(editor, index), null, shape);
    }

    // The brush of the fill of the bar at the index. The bar of the current step is lighter.
    public static IBrush? BarBrush(EditorSteps editor, int index)
    {
        if (index == editor.LitIndex())
            return ThemeResource.Find<IBrush>(editor, FillLitBrushKey);
        return BarBrushAtRest(editor, index);
    }

    // The brush of the fill of the bar at the index without the light of the playhead.
    private static IBrush? BarBrushAtRest(EditorSteps editor, int index)
    {
        if (index == editor.PressedIndex)
            return ThemeResource.Find<IBrush>(editor, FillPressedBrushKey);
        if (index == editor.HoveredIndex)
            return ThemeResource.Find<IBrush>(editor, FillHoverBrushKey);
        return ThemeResource.Find<IBrush>(editor, FillBrushKey);
    }
}
