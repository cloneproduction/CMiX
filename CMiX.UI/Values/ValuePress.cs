// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Drag;

namespace CMiX.UI.Values
{
    // The left press on the body of a SliderCMiX or of a DragValue: it sets :pressed and starts a DragGesture until the gesture ends.
    // It keeps the running value of the drag in a DragRun.
    internal sealed class ValuePress
    {
        private readonly Control _owner;
        private readonly IDragTarget _target;
        private readonly IEditableValue _editable;
        private readonly IPseudoClasses _pseudoClasses;
        private readonly DragRun _run = new();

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

        public void Begin(double value) => _run.Begin(value);

        public double Restore() => _run.Restore();

        public double Move(double move, double minimum, double maximum) => _run.Move(move, minimum, maximum);

        public double Snap(double step, double minimum, double maximum) => _run.Snap(step, minimum, maximum);

        public double MoveAlong(double move, double length, double minimum, double maximum, KeyModifiers modifiers) =>
            _run.MoveAlong(move, length, minimum, maximum, modifiers);
    }
}
