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

    public static void Draw(EditorSteps editor, DrawingContext context, Rect box, double thickness)
    {
        for (var index = 0; index < editor.Count; index++)
        {
            var bar = editor.BarBox(index);
            if (bar.Width <= 0 || bar.Height <= 0)
                continue;
            context.DrawRectangle(BarBrush(editor, index), null, new RoundedRect(bar, GraphFrame.CornersAt(editor.CornerRadius, index, editor.Count, bar, box, thickness)));
        }
    }

    // The brush of the fill of the bar at the index. The bar of the current step is lighter.
    public static IBrush? BarBrush(EditorSteps editor, int index)
    {
        if (index == editor.LitIndex())
            return ThemeResource.Find<IBrush>(editor, FillLitBrushKey);
        if (index == editor.PressedIndex)
            return ThemeResource.Find<IBrush>(editor, FillPressedBrushKey);
        if (index == editor.HoveredIndex)
            return ThemeResource.Find<IBrush>(editor, FillHoverBrushKey);
        return ThemeResource.Find<IBrush>(editor, FillBrushKey);
    }
}
