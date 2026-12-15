// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace CMiX.UI.Controls.Curves
{
    // The points of a curve, in the order of X, two at least, and the selected points.
    // The first point stays at X 0 and the last point at X 1. Two points are MinimumGap apart at least.
    public sealed class CurveEdit
    {
        public const float MinimumGap = 1f / 1024f;
        internal const int MinimumCount = 2;

        private readonly List<CurvePoint> _points;
        private readonly ReadOnlyCollection<CurvePoint> _pointsReadOnly;
        private readonly List<int> _selection = new List<int>();
        private readonly ReadOnlyCollection<int> _selectionReadOnly;
        private IReadOnlyList<CurvePointShape> _pointShapes = AllShapes();
        private CurvePoint[]? _moveStarts;
        private float _lastMoveX;
        private bool _isLooping;
        private int _gridColumns = 8;
        private int _gridRows = 8;

        private CurveEdit(List<CurvePoint> points)
        {
            _points = points;
            _pointsReadOnly = points.AsReadOnly();
            _selectionReadOnly = _selection.AsReadOnly();
        }

        public event EventHandler? Changed;

        public IReadOnlyList<CurvePoint> Points => _pointsReadOnly;

        // The indices of the selected points, in the order of the selection.
        public IReadOnlyList<int> Selection => _selectionReadOnly;

        // The index of the point that was selected last, or -1 with no selection.
        public int ActiveIndex
        {
            get
            {
                if (_selection.Count == 0)
                    return -1;
                return _selection[^1];
            }
        }

        // True when the selection holds a point that is not an end. RemoveSelection removes only these points.
        public bool CanRemoveSelection
        {
            get
            {
                var last = _points.Count - 1;
                return _selection.Any(index => index != 0 && index != last);
            }
        }

        // The shapes that this editor offers. A point with another shape becomes Smooth.
        public IReadOnlyList<CurvePointShape> PointShapes
        {
            get => _pointShapes;
            set
            {
                _pointShapes = value.ToArray();
                var changed = false;
                for (var i = 0; i < _points.Count; i++)
                {
                    var offered = Offered(_points[i]);
                    if (offered == _points[i])
                        continue;
                    _points[i] = offered;
                    changed = true;
                }

                if (changed)
                    OnChanged();
            }
        }

        // When true, the last point keeps the Y of the first point.
        public bool IsLooping
        {
            get => _isLooping;
            set
            {
                _isLooping = value;
                if (!value || _points[^1].Y == _points[0].Y)
                    return;

                LinkEnds();
                OnChanged();
            }
        }

        // The number of grid cells in X, one at least.
        public int GridColumns
        {
            get => _gridColumns;
            set => _gridColumns = Math.Max(1, value);
        }

        // The number of grid cells in Y, one at least.
        public int GridRows
        {
            get => _gridRows;
            set => _gridRows = Math.Max(1, value);
        }

        // When true, Add and MoveSelectionBy put X and Y on the grid.
        public bool IsSnapping { get; set; }

        public static CurveEdit Identity() => new CurveEdit(new List<CurvePoint>
        {
            new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f),
            new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0f),
        });

        // Replaces the points in their order and clears the selection. Fewer than two points change nothing.
        public void Load(IReadOnlyList<CurvePoint> points)
        {
            if (points.Count < MinimumCount)
                return;

            var loaded = points.Select(Offered).ToList();
            if (_isLooping)
                loaded[^1] = loaded[^1] with { Y = loaded[0].Y };

            if (_points.SequenceEqual(loaded) && _selection.Count == 0)
                return;

            _points.Clear();
            _points.AddRange(loaded);
            _selection.Clear();
            _moveStarts = null;
            OnChanged();
        }

        // Inserts a Smooth point in the order of X and selects only it. Gives its index, or -1 at an end or too near a point.
        public int Add(float x, float y)
        {
            if (float.IsNaN(x) || float.IsNaN(y))
                return -1;

            if (IsSnapping)
            {
                x = SnapX(x);
                y = SnapY(y);
            }

            if (x <= 0f || x >= 1f)
                return -1;

            var index = 1;
            while (index < _points.Count - 1 && _points[index].X < x)
                index++;

            if (x - _points[index - 1].X < MinimumGap || _points[index].X - x < MinimumGap)
                return -1;

            _points.Insert(index, new CurvePoint(x, Math.Clamp(y, 0f, 1f), CurvePointShape.Smooth, 0f));
            _selection.Clear();
            _selection.Add(index);
            LinkEnds();
            OnChanged();
            return index;
        }

        // Selects only the point at the index.
        public void Select(int index)
        {
            if (index < 0 || index >= _points.Count)
                return;
            if (_selection.Count == 1 && _selection[0] == index)
                return;

            _selection.Clear();
            _selection.Add(index);
            OnChanged();
        }

        // Adds the point at the index to the selection, or takes it out when it is selected.
        public void SelectAlso(int index)
        {
            if (index < 0 || index >= _points.Count)
                return;

            if (!_selection.Remove(index))
                _selection.Add(index);
            OnChanged();
        }

        public void ClearSelection()
        {
            if (_selection.Count == 0)
                return;

            _selection.Clear();
            OnChanged();
        }

        // Removes the selected points. The first and the last point stay.
        public void RemoveSelection()
        {
            if (_selection.Count == 0)
                return;

            var last = _points.Count - 1;
            foreach (var index in _selection.Where(i => i != 0 && i != last).OrderByDescending(i => i))
                _points.RemoveAt(index);

            _selection.Clear();
            _moveStarts = null;
            OnChanged();
        }

        // Keeps the points as they are now. MoveSelectionBy moves from them.
        public void BeginMove()
        {
            _moveStarts = _points.ToArray();
            _lastMoveX = 0f;
        }

        // Moves the selection from the points at BeginMove. With IsSnapping, X and Y go on the grid.
        public void MoveSelectionBy(float dx, float dy)
        {
            if (!IsSnapping)
            {
                MoveSelectionFreeBy(dx, dy);
                return;
            }

            MoveFromStarts(dx, dy, SnapX, SnapY);
        }

        // Moves the selection from the points at BeginMove, off the grid.
        public void MoveSelectionFreeBy(float dx, float dy) => MoveFromStarts(dx, dy, Unchanged, Unchanged);

        // Moves the selection from the points at BeginMove and puts X and Y on the grid, also without IsSnapping.
        public void MoveSelectionSnappedBy(float dx, float dy) => MoveFromStarts(dx, dy, SnapX, SnapY);

        public void EndMove() => _moveStarts = null;

        // Moves only the active point to the place, off the grid. The ends keep their X and the neighbors stay MinimumGap away.
        public void MoveActiveTo(float x, float y)
        {
            var index = ActiveIndex;
            if (index < 0 || float.IsNaN(x) || float.IsNaN(y))
                return;

            var before = _points.ToArray();
            Place(index, x, y);
            var last = _points.Count - 1;
            if (_isLooping && index == last)
                _points[0] = _points[0] with { Y = _points[last].Y };
            else
                LinkEnds();

            if (!_points.SequenceEqual(before))
                OnChanged();
        }

        // Moves the selection by one step from where it is now, off the grid.
        public void Nudge(float dx, float dy)
        {
            if (_selection.Count == 0 || float.IsNaN(dx) || float.IsNaN(dy))
                return;

            var before = _points.ToArray();
            foreach (var index in SelectionInMoveOrder(dx))
            {
                var point = _points[index];
                Place(index, point.X + dx, point.Y + dy);
            }

            FinishMove(before);
        }

        // Gives the shape to the selected points. A shape that PointShapes does not hold changes nothing.
        public void SetShape(CurvePointShape shape)
        {
            if (!_pointShapes.Contains(shape))
                return;

            var changed = false;
            foreach (var index in _selection)
            {
                if (_points[index].Shape == shape)
                    continue;
                _points[index] = _points[index] with { Shape = shape };
                changed = true;
            }

            if (changed)
                OnChanged();
        }

        // Sets the bend of the segment after the point, from -1 to 1.
        public void SetBend(int index, float bend)
        {
            if (index < 0 || index >= _points.Count || float.IsNaN(bend))
                return;

            var clamped = Math.Clamp(bend, -1f, 1f);
            if (_points[index].Bend == clamped)
                return;

            _points[index] = _points[index] with { Bend = clamped };
            OnChanged();
        }

        private static CurvePointShape[] AllShapes() => new[] { CurvePointShape.Smooth, CurvePointShape.Corner, CurvePointShape.Hold };

        private static float Unchanged(float value) => value;

        private void MoveFromStarts(float dx, float dy, Func<float, float> placeX, Func<float, float> placeY)
        {
            if (_moveStarts == null || _moveStarts.Length != _points.Count || _selection.Count == 0 || float.IsNaN(dx) || float.IsNaN(dy))
                return;

            var before = _points.ToArray();
            var order = SelectionInMoveOrder(dx - _lastMoveX);
            _lastMoveX = dx;
            foreach (var index in order)
            {
                var start = _moveStarts[index];
                Place(index, placeX(start.X + dx), placeY(start.Y + dy));
            }

            FinishMove(before);
        }

        // The point in front moves first, so the points behind it find room.
        private List<int> SelectionInMoveOrder(float direction)
        {
            if (direction >= 0f)
                return _selection.OrderByDescending(i => i).ToList();
            return _selection.OrderBy(i => i).ToList();
        }

        // The ends keep their X. Any other point stays MinimumGap from its neighbors. Y stays from 0 to 1.
        private void Place(int index, float x, float y)
        {
            var last = _points.Count - 1;
            var placedX = 1f;
            if (index == 0)
                placedX = 0f;
            else if (index < last)
                placedX = Math.Min(_points[index + 1].X - MinimumGap, Math.Max(_points[index - 1].X + MinimumGap, x));

            _points[index] = _points[index] with { X = placedX, Y = Math.Clamp(y, 0f, 1f) };
        }

        // When the last point moves alone, the first point takes its Y. Else the last point takes the Y of the first.
        private void FinishMove(CurvePoint[] before)
        {
            var last = _points.Count - 1;
            if (_isLooping && _selection.Contains(last) && !_selection.Contains(0))
                _points[0] = _points[0] with { Y = _points[last].Y };
            else
                LinkEnds();

            if (!_points.SequenceEqual(before))
                OnChanged();
        }

        private void LinkEnds()
        {
            if (!_isLooping)
                return;

            _points[^1] = _points[^1] with { Y = _points[0].Y };
        }

        private CurvePoint Offered(CurvePoint point)
        {
            if (_pointShapes.Contains(point.Shape))
                return point;
            return point with { Shape = CurvePointShape.Smooth };
        }

        private float SnapX(float x) => MathF.Round(x * _gridColumns, MidpointRounding.AwayFromZero) / _gridColumns;

        private float SnapY(float y) => MathF.Round(y * _gridRows, MidpointRounding.AwayFromZero) / _gridRows;

        private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
