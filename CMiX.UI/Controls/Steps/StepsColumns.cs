// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Steps;

// Draws the columns behind the bars of the steps editor: the hovered one, the pressed one and the outline of the active one.
internal static class StepsColumns
{
    private const string LineThicknessKey = "OutlineStrokeThickness";
    private const string HoverBrushKey = "SurfaceInputHoverBrush";
    private const string PressedBrushKey = "SurfaceInputPressedBrush";
    private const string ActiveOutlineBrushKey = "OutlineActiveBrush";

    public static void Draw(EditorSteps editor, DrawingContext context, Rect box)
    {
        for (var index = 0; index < editor.Count; index++)
        {
            var brush = BrushOf(editor, index);
            if (brush is null)
                continue;
            var column = editor.ColumnBox(index);
            context.DrawRectangle(brush, null, new RoundedRect(column, GraphFrame.CornersAt(editor.CornerRadius, index, editor.Count, column, box, 0)));
        }
    }

    // The outline of the active bar stays inside the outline of the graph, so the outline of the graph does not cover it.
    public static void DrawActiveOutline(EditorSteps editor, DrawingContext context, Rect box, double thickness)
    {
        var index = editor.Steps!.ActiveIndex;
        var pen = OutlinePenOf(editor, index);
        if (pen is null || index < 0 || index >= editor.Count)
            return;

        var column = editor.ColumnBox(index);
        var area = column.Intersect(box.Deflate(thickness)).Deflate(thickness / 2);
        context.DrawRectangle(null, pen, new RoundedRect(area, GraphFrame.CornersAt(editor.CornerRadius, index, editor.Count, column, box, thickness)));
    }

    // The brush of the column at the index, or null when the column shows the graph.
    public static IBrush? BrushOf(EditorSteps editor, int index)
    {
        if (index == editor.PressedIndex)
            return ThemeResource.Find<IBrush>(editor, PressedBrushKey);
        if (index == editor.HoveredIndex)
            return ThemeResource.Find<IBrush>(editor, HoverBrushKey);
        return null;
    }

    // The pen of the outline of the column at the index. Only the active bar has an outline.
    public static IPen? OutlinePenOf(EditorSteps editor, int index)
    {
        if (editor.Steps is null || index != editor.Steps.ActiveIndex)
            return null;
        return new Pen(ThemeResource.Find<IBrush>(editor, ActiveOutlineBrushKey), ThemeResource.Get(editor, LineThicknessKey, 0d));
    }
}
