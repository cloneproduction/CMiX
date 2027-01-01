// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Curves;

// The keys of the curve editor: remove, nudge, copy, paste and the step of the grid.
internal static class CurveKeys
{
    private const float SmallStep = 0.01f;
    private const float BigStep = 0.05f;

    public static bool Handle(EditorCurve editor, CurveEdit curve, KeyEventArgs e)
    {
        if (Matches(editor.RemoveGesture, e))
        {
            curve.RemoveSelection();
            return true;
        }

        if (MatchesWithoutShift(editor.NudgeLeftGesture, e))
        {
            curve.Nudge(-StepX(editor, curve, e), 0f);
            return true;
        }

        if (MatchesWithoutShift(editor.NudgeRightGesture, e))
        {
            curve.Nudge(StepX(editor, curve, e), 0f);
            return true;
        }

        if (MatchesWithoutShift(editor.NudgeUpGesture, e))
        {
            curve.Nudge(0f, StepY(e));
            return true;
        }

        if (MatchesWithoutShift(editor.NudgeDownGesture, e))
        {
            curve.Nudge(0f, -StepY(e));
            return true;
        }

        if (Matches(editor.CopyGesture, e))
        {
            _ = ValueMenu.CopyAsync(editor, editor);
            return true;
        }

        if (Matches(editor.PasteGesture, e))
        {
            _ = ValueMenu.PasteAsync(editor, editor);
            return true;
        }

        if (Matches(editor.GridFinerGesture, e))
        {
            CurveAxisStrategy.Of(editor.Axis).GridFiner(editor, curve);
            return true;
        }

        if (Matches(editor.GridCoarserGesture, e))
        {
            CurveAxisStrategy.Of(editor.Axis).GridCoarser(editor, curve);
            return true;
        }

        return false;
    }

    private static bool Matches(KeyGesture? gesture, KeyEventArgs e) => gesture is not null && gesture.Matches(e);

    // KeyGesture.Matches compares the modifiers exactly. A nudge leaves Shift out, because Shift gives the big step.
    private static bool MatchesWithoutShift(KeyGesture? gesture, KeyEventArgs e)
    {
        if (gesture is null || gesture.Key != e.Key)
            return false;

        return (gesture.KeyModifiers & ~KeyModifiers.Shift) == (e.KeyModifiers & ~KeyModifiers.Shift);
    }

    public static bool IsBigStep(KeyEventArgs e) => e.KeyModifiers.HasFlag(KeyModifiers.Shift);

    private static float StepX(EditorCurve editor, CurveEdit curve, KeyEventArgs e) => CurveAxisStrategy.Of(editor.Axis).StepX(curve, e);

    public static float StepY(KeyEventArgs e)
    {
        if (IsBigStep(e))
            return BigStep;
        return SmallStep;
    }
}
