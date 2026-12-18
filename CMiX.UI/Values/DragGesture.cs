// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Drag;
using CMiX.UI.Modes;

namespace CMiX.UI.Values
{
    // The drag of a value control from the press to the end: the drag start, the cursor wrap, the undo handle,
    // the right press that cancels and the cursor that goes back. One instance for each press.
    internal sealed class DragGesture : IModeTemporary
    {
        private readonly Control _area;
        private readonly IDragTarget _target;
        // Null when the gesture gives the moves to the target.
        private readonly IDragPositionTarget? _positions;
        // Null when the cursor stays shown: the gesture then does not move the cursor.
        private readonly DragCursorWrap? _wrap;
        private readonly IValueDrag? _handle;
        private readonly Point _press;
        private PressEndsMode? _pressEnds;
        private Point _last;
        private bool _started;
        private bool _ended;

        private DragGesture(Control area, IDragTarget target, IDragPositionTarget? positions, DragCursorWrap? wrap, IValueDrag? handle, Point press)
        {
            _area = area;
            _target = target;
            _positions = positions;
            _wrap = wrap;
            _handle = handle;
            _press = press;
            _last = press;
        }

        // The owner gives the value to the undo host and holds the mode. The area gives the positions, holds the pointer and shows the cursor.
        // The cursor hides on the press, for every value control.
        public static DragGesture Start(Control owner, Control area, IDragTarget target, PointerPressedEventArgs e)
        {
            var press = e.GetPosition(area);
            var wrap = new DragCursorWrap(area, press, area);
            var gesture = new DragGesture(area, target, null, wrap, ValueDragSource.BeginDrag(owner.DataContext), press);
            gesture._pressEnds = PressEndsMode.StartTakingClick(owner, gesture);
            gesture.Hook();
            e.Pointer.Capture(area);
            wrap.HideCursor();
            return gesture;
        }

        // The cursor stays shown and does not wrap, and the target gets the positions of the pointer.
        public static DragGesture StartWithCursor(Control owner, Control area, IDragPositionTarget target, PointerPressedEventArgs e)
        {
            var press = e.GetPosition(area);
            var gesture = new DragGesture(area, target, target, null, ValueDragSource.BeginDrag(owner.DataContext), press);
            gesture._pressEnds = PressEndsMode.StartTakingClick(owner, gesture);
            gesture.Hook();
            e.Pointer.Capture(area);
            return gesture;
        }

        public bool IsInMode => !_ended;

        // Ends the drag, keeps the value and puts the cursor back.
        public void CommitMode()
        {
            if (_ended)
                return;

            PlaceCursorAtHome();
            Commit();
        }

        // Ends the drag, puts back the value of the press and puts the cursor back.
        public void CancelMode()
        {
            if (_ended)
                return;

            End();
            _handle?.Cancel();
            _target.Restore();
            PlaceCursorAtHome();
        }

        private void Hook()
        {
            _area.AddHandler(InputElement.PointerMovedEvent, Area_PointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            _area.AddHandler(InputElement.PointerReleasedEvent, Area_PointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            _area.PointerCaptureLost += Area_PointerCaptureLost;
        }

        private void Unhook()
        {
            _area.RemoveHandler(InputElement.PointerMovedEvent, Area_PointerMoved);
            _area.RemoveHandler(InputElement.PointerReleasedEvent, Area_PointerReleased);
            _area.PointerCaptureLost -= Area_PointerCaptureLost;
        }

        private void Area_PointerMoved(object? sender, PointerEventArgs e)
        {
            if (_ended || CursorWin32.LostTheMouse(_area, e))
                return;

            var position = PositionOf(e);
            if (!_started)
            {
                if (!DragStartRules.IsDrag(_press, position))
                    return;

                _started = true;
            }

            if (_positions is not null)
                _positions.DragTo(position, e.KeyModifiers);
            else
                _target.DragBy(position - _last, e.KeyModifiers);
            _last = position;
        }

        private Point PositionOf(PointerEventArgs e)
        {
            if (_wrap is null)
                return e.GetPosition(_area);
            return _wrap.Position(e);
        }

        private void Area_PointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_ended)
                return;

            if (_started)
            {
                PlaceCursorAtHome();
                Commit();
            }
            else if (DragStartRules.IsDrag(_press, e.GetPosition(_area)))
            {
                Commit();
            }
            else
            {
                Commit();
                _target.Click();
            }

            e.Pointer.Capture(null);
        }

        // The pointer can be taken away without a release. The drag then keeps the value and the cursor stays where it is.
        private void Area_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            if (_ended)
                return;

            Commit();
        }

        private void PlaceCursorAtHome()
        {
            if (_started && _wrap is not null)
                CursorWin32.PlaceCursorAt(_area, _target.CursorHome());
        }

        private void Commit()
        {
            End();
            _handle?.Dispose();
        }

        private void End()
        {
            _ended = true;
            Unhook();
            _pressEnds?.Dispose();
            _pressEnds = null;
            _wrap?.Dispose();
            _target.DragEnded();
        }
    }
}
