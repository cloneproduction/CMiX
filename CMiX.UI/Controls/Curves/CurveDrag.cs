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

namespace CMiX.UI.Controls.Curves;

// The press on the graph of a curve and the drag that follows it: it adds, selects and moves points, and it bends a segment.
internal sealed class CurveDrag : IDragTarget
{
    // A drag over the height of the graph changes the bend by this amount.
    private const float BendPerHeight = 2f;

    // The drag of a bend: Shift makes it fine. A bend does not snap.
    private static readonly IReadOnlyList<KeyHint> BendDragHints = [ValueKeyHints.Fine, ValueKeyHints.Cancel];

    private readonly EditorCurve _editor;
    private DragGesture? _gesture;
    private DragKind _dragKind;
    private global::Avalonia.Vector _dragged;
    private Point _pressPlace;
    private int _pressedIndex = -1;
    private float _pressBend;

    // The points and the selection at the press, for a cancel.
    private CurvePoint[] _pressPoints = [];
    private int[] _pressSelection = [];

    private enum DragKind
    {
        Move,
        Bend,
    }

    public CurveDrag(EditorCurve editor) => _editor = editor;

    // The key hints of the running drag: its modifiers and the cancel. Null when no drag runs.
    public IReadOnlyList<KeyHint>? Hints
    {
        get
        {
            if (_gesture is null)
                return null;
            if (_dragKind == DragKind.Bend)
                return BendDragHints;
            return ValueKeyHints.Dragging;
        }
    }

    // A press on empty space adds a point, and Ctrl puts it on the grid. A press on a point selects it, and Shift adds it to the selection with no drag.
    // A drag follows the press and moves the selection.
    public void Press(PointerPressedEventArgs e)
    {
        var curve = _editor.Curve;
        var box = GraphFrame.BoxOf(_editor);
        if (e.Handled || _editor.IsReadOnly || curve is null || box.Width <= 0 || box.Height <= 0 || !e.GetCurrentPoint(_editor).Properties.IsLeftButtonPressed)
            return;

        _editor.Focus();
        e.Handled = true;
        var place = e.GetPosition(_editor);
        var index = CurvePointMarks.PointAt(_editor, curve, place);
        if (index >= 0 && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            curve.SelectAlso(index);
            return;
        }

        if (index < 0 && CurveAxisStrategy.Of(_editor.Axis).BendsOnAlt && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            StartBend(curve, place, e);
            return;
        }

        if (index < 0)
        {
            var x = (place.X - box.X) / box.Width;
            var y = (box.Bottom - place.Y) / box.Height;
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
                index = curve.AddSnapped((float)x, (float)y);
            else
                index = curve.Add((float)x, (float)y);
        }
        else if (!curve.Selection.Contains(index))
        {
            curve.Select(index);
        }

        if (index < 0)
            return;

        StartDrag(curve, index, e);
    }

    private void StartDrag(CurveEdit curve, int index, PointerPressedEventArgs e)
    {
        KeepPress(curve, DragKind.Move, index, e);
        curve.BeginMove();
        _gesture = DragGesture.Start(_editor, _editor, this, e);
        _editor.ShowKeyHints();
    }

    // The drag bends the segment that starts at the point on the left of the press. Only a Corner point has a bend.
    private void StartBend(CurveEdit curve, Point place, PointerPressedEventArgs e)
    {
        var box = GraphFrame.BoxOf(_editor);
        var index = CurveEditMath.SegmentAt(curve.Points, (float)((place.X - box.X) / box.Width));
        if (curve.Points[index].Shape != CurvePointShape.Corner)
            return;

        curve.Select(index);
        KeepPress(curve, DragKind.Bend, index, e);
        _pressBend = curve.Points[index].Bend;
        _gesture = DragGesture.Start(_editor, _editor, this, e);
        _editor.ShowKeyHints();
    }

    // Ends a gesture that is still open and keeps the state of the press, for a cancel.
    private void KeepPress(CurveEdit curve, DragKind kind, int index, PointerPressedEventArgs e)
    {
        _gesture?.CommitMode();
        _dragKind = kind;
        _pressedIndex = index;
        _pressPlace = e.GetPosition(_editor);
        _pressPoints = curve.Points.ToArray();
        _pressSelection = curve.Selection.ToArray();
        _dragged = default;
    }

    // The selection moves by the whole drag from the press. Shift makes each move fine. Ctrl snaps the selection to the grid.
    void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
    {
        var curve = _editor.Curve;
        var box = GraphFrame.BoxOf(_editor);
        if (curve is null || box.Width <= 0 || box.Height <= 0)
            return;

        _dragged += delta * DragStepRules.FineFactorOf(modifiers);
        if (_dragKind == DragKind.Bend)
        {
            BendBy(curve, box);
            return;
        }

        var dx = (float)(_dragged.X / box.Width);
        var dy = (float)(-_dragged.Y / box.Height);
        if (modifiers.HasFlag(KeyModifiers.Control))
        {
            curve.MoveSelectionSnappedBy(dx, dy);
            return;
        }

        curve.MoveSelectionBy(dx, dy);
    }

    // A drag down pulls the segment down and a drag up pulls it up, on a rising and on a falling segment.
    private void BendBy(CurveEdit curve, Rect box)
    {
        var index = _pressedIndex;
        if (index < 0 || index >= curve.Points.Count - 1)
            return;

        var direction = 1f;
        if (curve.Points[index + 1].Y < curve.Points[index].Y)
            direction = -1f;
        curve.SetBend(index, _pressBend + direction * (float)(_dragged.Y / box.Height) * BendPerHeight);
    }

    // A click on a point of a selection selects only that point.
    void IDragTarget.Click()
    {
        if (_dragKind == DragKind.Move)
            _editor.Curve?.Select(_pressedIndex);
    }

    void IDragTarget.Restore()
    {
        var curve = _editor.Curve;
        if (curve is null || _pressPoints.Length == 0)
            return;

        curve.Load(_pressPoints);
        foreach (var index in _pressSelection)
            curve.SelectAlso(index);
    }

    // The cursor goes back on the pressed point, or on the place of a bend press.
    Point IDragTarget.CursorHome()
    {
        var curve = _editor.Curve;
        var box = GraphFrame.BoxOf(_editor);
        if (_dragKind == DragKind.Bend)
            return _pressPlace;
        if (curve is null || _pressedIndex < 0 || _pressedIndex >= curve.Points.Count)
            return box.Center;

        var point = curve.Points[_pressedIndex];
        return GraphFrame.PlaceOf(box, point.X, point.Y);
    }

    void IDragTarget.DragEnded()
    {
        _gesture = null;
        _editor.Curve?.EndMove();
        _editor.ShowKeyHints();
    }
}
