// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Steps;

// The press on a bar of the steps editor and the drag that follows it: it drags one bar, or it paints several bars with Alt.
internal sealed class StepsDrag : IDragPositionTarget
{
    private static readonly IReadOnlyList<KeyHint> PaintHints = [ValueKeyHints.Cancel];

    private readonly EditorSteps _editor;
    private readonly DragRun _run = new();
    private DragGesture? _gesture;
    // The bar of the last press. It stays after the drag ends, for the click and the cancel.
    private int _dragIndex = -1;
    // The values at the press of the last paint. They stay after the paint ends, for the cancel. Null after a press without Alt.
    private float[]? _paintStart;
    // The column of the last position of a paint.
    private int _paintIndex = -1;

    public StepsDrag(EditorSteps editor) => _editor = editor;

    // The key hints of the running drag: its modifiers and the cancel. Null when no drag runs.
    public IReadOnlyList<KeyHint>? Hints
    {
        get
        {
            if (_gesture is null)
                return null;
            if (_paintStart is not null)
                return PaintHints;
            return ValueKeyHints.Dragging;
        }
    }

    // A left press on a bar starts a drag of that bar only, as a slider: the value does not jump to the press.
    // With Alt, the press starts a paint: each bar under the pointer takes the height of the pointer.
    public void Press(PointerPressedEventArgs e)
    {
        var steps = _editor.Steps;
        if (e.Handled || steps is null || !e.GetCurrentPoint(_editor).Properties.IsLeftButtonPressed)
            return;

        var index = _editor.ColumnAt(e.GetPosition(_editor).X);
        if (index < 0)
            return;

        e.Handled = true;
        _gesture?.CommitMode();
        _dragIndex = index;
        _editor.PressedIndex = index;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
            StartPaint(steps, index, e);
        else
            StartDrag(steps, index, e);
        _editor.ShowKeyHints();
    }

    private void StartDrag(StepsEdit steps, int index, PointerPressedEventArgs e)
    {
        _paintStart = null;
        _run.Begin(steps.Values[index]);
        _gesture = DragGesture.Start(_editor, _editor, this, e);
    }

    // The gesture starts before the first change, so the undo step holds the values of the press.
    private void StartPaint(StepsEdit steps, int index, PointerPressedEventArgs e)
    {
        _paintStart = steps.Values.ToArray();
        _paintIndex = index;
        _gesture = DragGesture.StartWithCursor(_editor, _editor, this, e);
        steps.SetValue(index, HeightAt(e.GetPosition(_editor).Y));
    }

    // Every bar from the last column to the column of the pointer takes the height of the pointer, so a fast move skips no bar.
    void IDragPositionTarget.DragTo(Point position, KeyModifiers modifiers)
    {
        var steps = _editor.Steps;
        var index = _editor.ColumnNearest(position.X);
        if (steps is null || index < 0)
            return;

        steps.SetValuesBetween(_paintIndex, index, HeightAt(position.Y));
        _paintIndex = index;
        _editor.PressedIndex = index;
    }

    // The value at a place along Y: 0 at the bottom of the graph and 1 at the top. NaN when the graph has no height.
    private float HeightAt(double y)
    {
        var box = GraphFrame.BoxOf(_editor);
        if (box.Height <= 0)
            return float.NaN;
        return (float)((box.Bottom - y) / box.Height);
    }

    // A move up raises the value. The full height of the graph is the full range.
    void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
    {
        var steps = _editor.Steps;
        var height = GraphFrame.BoxOf(_editor).Height;
        if (steps is null || height <= 0)
            return;

        steps.SetValue(_dragIndex, (float)_run.MoveAlong(-delta.Y, height, EditorSteps.Minimum, EditorSteps.Maximum, modifiers));
    }

    void IDragTarget.Click() => _editor.Steps?.Select(_dragIndex);

    void IDragTarget.Restore()
    {
        var steps = _editor.Steps;
        if (steps is null)
            return;

        if (_paintStart is not null)
        {
            steps.Load(_paintStart);
            return;
        }

        steps.SetValue(_dragIndex, (float)_run.Restore());
    }

    // After a drag the cursor goes on the top of the fill of the bar, inside the graph.
    Point IDragTarget.CursorHome()
    {
        var steps = _editor.Steps;
        var box = GraphFrame.BoxOf(_editor);
        if (steps is null || _dragIndex < 0 || _dragIndex >= _editor.Count)
            return box.Center;

        var top = new Point(_editor.ColumnBox(_dragIndex).Center.X, box.Bottom - steps.Values[_dragIndex] * box.Height);
        return DragStepRules.InsideTheTrack(top, box);
    }

    void IDragTarget.DragEnded()
    {
        _gesture = null;
        _editor.PressedIndex = -1;
        _editor.ShowKeyHints();
    }
}
