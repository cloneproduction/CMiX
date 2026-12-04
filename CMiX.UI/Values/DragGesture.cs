// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Drag;
using CMiX.UI.Interaction;

namespace CMiX.UI.Values
{
    // The drag of a value control from the press to the end: the drag start, the cursor wrap, the undo handle,
    // the right press that cancels and the cursor that goes back. One instance for each press.
    internal sealed class DragGesture : IModeTemporary
    {
        private readonly Control _area;
        private readonly IDragTarget _target;
        private readonly DragCursorWrap _wrap;
        private readonly IValueDrag? _handle;
        private readonly Point _press;
        private PressEndsMode? _pressEnds;
        private Point _last;
        private bool _started;
        private bool _ended;

        private DragGesture(Control area, IDragTarget target, DragCursorWrap wrap, IValueDrag? handle, Point press)
        {
            _area = area;
            _target = target;
            _wrap = wrap;
            _handle = handle;
            _press = press;
            _last = press;
        }

        // The owner gives the value to the undo host and holds the mode. The area gives the positions, holds the pointer and shows the cursor.
        // The cursor hides at the drag start.
        public static DragGesture Start(Control owner, Control area, IDragTarget target, PointerPressedEventArgs e) =>
            Begin(owner, area, target, e);

        // The cursor hides on the press.
        public static DragGesture StartWithHiddenCursor(Control owner, Control area, IDragTarget target, PointerPressedEventArgs e)
        {
            var gesture = Begin(owner, area, target, e);
            gesture._wrap.HideCursor();
            return gesture;
        }

        private static DragGesture Begin(Control owner, Control area, IDragTarget target, PointerPressedEventArgs e)
        {
            var press = e.GetPosition(area);
            var gesture = new DragGesture(area, target, new DragCursorWrap(area, press, area), InteractionHost.BeginDrag(owner.DataContext), press);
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

            var position = _wrap.Position(e);
            if (!_started)
            {
                if (!DragStartRules.IsDrag(_press, position))
                    return;

                _started = true;
            }

            _target.DragBy(position - _last, e.KeyModifiers);
            _last = position;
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
            if (_started)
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
            _wrap.Dispose();
            _target.DragEnded();
        }
    }
}
