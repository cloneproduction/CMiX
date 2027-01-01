// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using CMiX.UI.KeyHints;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Curves;

// The key hints of the curve editor.
internal static class CurveKeyHints
{
    // A read only editor takes no gesture. A drag shows its own hints. Else the editor shows the actions on a point.
    public static IReadOnlyList<KeyHint> Of(EditorCurve editor, IReadOnlyList<KeyHint>? dragHints)
    {
        if (editor.IsReadOnly)
            return [];
        return dragHints ?? AtRest(editor);
    }

    private static IReadOnlyList<KeyHint> AtRest(EditorCurve editor)
    {
        var hints = new List<KeyHint?>
        {
            new KeyHint(ValueKeyHints.Click, "add"),
            ValueKeyHints.Move,
        };
        if (CurveAxisStrategy.Of(editor.Axis).BendsOnAlt)
            hints.Add(new KeyHint(ValueKeyHints.AltDrag, "bend") { Modifiers = KeyModifiers.Alt });
        hints.Add(KeyHint.Of("remove", editor.RemoveGesture));
        hints.Add(KeyHint.Of("move point", editor.NudgeLeftGesture, editor.NudgeRightGesture, editor.NudgeUpGesture, editor.NudgeDownGesture));
        hints.Add(KeyHint.Of("copy / paste", editor.CopyGesture, editor.PasteGesture));
        hints.Add(ValueKeyHints.Menu);
        return hints.OfType<KeyHint>().ToList();
    }

    // True when the hints read the property.
    public static bool Read(AvaloniaProperty property) =>
        property == EditorCurve.IsReadOnlyProperty || property == EditorCurve.AxisProperty || property == EditorCurve.RemoveGestureProperty
        || property == EditorCurve.NudgeLeftGestureProperty || property == EditorCurve.NudgeRightGestureProperty || property == EditorCurve.NudgeUpGestureProperty
        || property == EditorCurve.NudgeDownGestureProperty || property == EditorCurve.CopyGestureProperty || property == EditorCurve.PasteGestureProperty;
}
