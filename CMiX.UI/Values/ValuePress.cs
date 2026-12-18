// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Drag;

namespace CMiX.UI.Values
{
    // The left press on the body of a SliderCMiX or of a DragValue: it sets :pressed and starts a DragGesture until the gesture ends.
    // It keeps the value at the press and the running value of the drag.
    internal sealed class ValuePress
    {
        private readonly Control _owner;
        private readonly IDragTarget _target;
        private readonly IEditableValue _editable;
        private readonly IPseudoClasses _pseudoClasses;
        private double _pressValue;
        private double _runningValue;

        private ValuePress(Control owner, IDragTarget target, IEditableValue editable, IPseudoClasses pseudoClasses)
        {
            _owner = owner;
            _target = target;
            _editable = editable;
            _pseudoClasses = pseudoClasses;
        }

        // True from the start of a drag in TryStart to the end of the gesture.
        public bool IsPressed { get; private set; }

        public static ValuePress Of<T>(T owner, IPseudoClasses pseudoClasses) where T : Control, IDragTarget, IEditableValue =>
            new(owner, owner, owner, pseudoClasses);

        // Starts the drag on a left press over the body while the control does not edit. The area gives the positions of the drag.
        public bool TryStart(Control body, Control area, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(area).Properties.IsLeftButtonPressed || _editable.IsEditing || !body.IsPointerOver)
                return false;

            IsPressed = true;
            _pseudoClasses.Set(":pressed", true);
            DragGesture.Start(_owner, area, _target, e);
            e.Handled = true;
            return true;
        }

        // The gesture ended in any way.
        public void End()
        {
            IsPressed = false;
            _pseudoClasses.Set(":pressed", false);
        }

        // Keeps the value at the press and starts the running value of the drag from it.
        public void Begin(double value)
        {
            _pressValue = value;
            _runningValue = value;
        }

        // Gives the value at the press.
        public double Restore() => _pressValue;

        // Adds the move to the running value and keeps it between the minimum and the maximum. The running value keeps every move.
        public double Move(double move, double minimum, double maximum)
        {
            _runningValue = Math.Clamp(_runningValue + move, minimum, maximum);
            return _runningValue;
        }

        // Gives the running value snapped to the step, between the minimum and the maximum.
        public double Snap(double step, double minimum, double maximum) =>
            Math.Clamp(DragStepRules.Snap(_runningValue, step), minimum, maximum);
    }
}
