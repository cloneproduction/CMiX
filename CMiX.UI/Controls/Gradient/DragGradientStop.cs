// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Drag;
using CMiX.UI.Interaction;

namespace CMiX.UI.Controls.Gradient
{
    // The drag of the active stop of an EditorGradient along the handles. A right press puts back the position of the start. One instance for each drag.
    internal sealed class DragGradientStop : IModeTemporary
    {
        private readonly GradientStops _stops;
        private readonly Control _area;
        private readonly Point _pressed;
        private readonly float _startPosition;
        private readonly IValueDrag? _handle;
        private readonly double _handleSize;
        private PressEndsMode? _pressEnds;
        private bool _dragging;
        private bool _ended;

        private DragGradientStop(GradientStops stops, Control area, double handleSize, Point pressed, float startPosition, IValueDrag? handle)
        {
            _handleSize = handleSize;
            _stops = stops;
            _area = area;
            _pressed = pressed;
            _startPosition = startPosition;
            _handle = handle;
        }

        // The area holds the handles and gets the pointer. The handles are made again on each change, so they cannot keep it.
        public static DragGradientStop Start(EditorGradient owner, GradientStops stops, Control area, double handleSize, PointerPressedEventArgs e)
        {
            var drag = new DragGradientStop(stops, area, handleSize, e.GetPosition(area), stops.Active.Position, InteractionHost.BeginDrag(owner.DataContext));
            e.Pointer.Capture(area);
            drag._pressEnds = PressEndsMode.StartTakingClick(owner, drag);
            return drag;
        }

        public bool IsInMode => !_ended;

        // Puts the active stop under the pointer: 0 with the handle at the left edge of the area, 1 at its right edge.
        public void Follow(PointerEventArgs e)
        {
            var width = _area.Bounds.Width - _handleSize;
            if (_ended || width <= 0)
                return;

            var current = e.GetPosition(_area);
            if (!_dragging && !DragStartRules.IsDrag(_pressed, current))
                return;

            _dragging = true;
            var position = Math.Clamp((current.X - _handleSize / 2) / width, 0, 1);
            _stops.Move(_stops.ActiveIndex, (float)position);
        }

        // Ends the drag and keeps the position.
        public void CommitMode()
        {
            if (_ended)
                return;

            End();
            _handle?.Dispose();
        }

        // Ends the drag and puts back the position of the start.
        public void CancelMode()
        {
            if (_ended)
                return;

            End();
            _stops.Move(_stops.ActiveIndex, _startPosition);
            _handle?.Cancel();
        }

        private void End()
        {
            _ended = true;
            _pressEnds?.Dispose();
            _pressEnds = null;
        }
    }
}
