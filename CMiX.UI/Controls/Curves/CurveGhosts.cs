// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Curves;

// Draws the ghosts of the curve editor: the lines of other curves, faint under the curve.
internal static class CurveGhosts
{
    private const string GhostBrushKey = "OutlineHoverBrush";
    private const string GhostOpacityKey = "OpacityDimmed";

    public static void Draw(EditorCurve editor, DrawingContext context, Rect box, double thickness)
    {
        var ghosts = editor.Ghosts;
        if (ghosts is null)
            return;

        for (var index = 0; index < ghosts.Count; index++)
        {
            var ghost = ghosts[index];
            if (ghost is not null && ghost.Count >= CurveEdit.MinimumCount)
                context.DrawGeometry(null, new Pen(BrushAt(editor, index), thickness), CurveLine.Build(ghost, editor.Axis, box));
        }
    }

    // The brush of a ghost: its brush of GhostBrushes at the dimmed opacity, else the gray of a ghost.
    public static IBrush? BrushAt(EditorCurve editor, int index)
    {
        var brushes = editor.GhostBrushes;
        if (brushes is null || index >= brushes.Count || brushes[index] is not ISolidColorBrush brush)
            return ThemeResource.Find<IBrush>(editor, GhostBrushKey);

        return new ImmutableSolidColorBrush(brush.Color, brush.Opacity * ThemeResource.Get(editor, GhostOpacityKey, 1d));
    }
}
