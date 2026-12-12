// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;

namespace CMiX.UI.Values
{
    // The left press on the body of a SliderCMiX or of a DragValue: it sets :pressed and starts a DragGesture until the gesture ends.
    internal sealed class ValuePress
    {
        private readonly Control _owner;
        private readonly IDragTarget _target;
        private readonly IEditableValue _editable;
        private readonly IPseudoClasses _pseudoClasses;

        private ValuePress(Control owner, IDragTarget target, IEditableValue editable, IPseudoClasses pseudoClasses)
        {
            _owner = owner;
            _target = target;
            _editable = editable;
            _pseudoClasses = pseudoClasses;
        }

        public static ValuePress Of<T>(T owner, IPseudoClasses pseudoClasses) where T : Control, IDragTarget, IEditableValue =>
            new(owner, owner, owner, pseudoClasses);

        // Starts the drag on a left press over the body while the control does not edit. The area gives the positions of the drag.
        public bool TryStart(Control body, Control area, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(area).Properties.IsLeftButtonPressed || _editable.IsEditing || !body.IsPointerOver)
                return false;

            _pseudoClasses.Set(":pressed", true);
            DragGesture.Start(_owner, area, _target, e);
            e.Handled = true;
            return true;
        }

        // The gesture ended in any way.
        public void End()
        {
            _pseudoClasses.Set(":pressed", false);
        }
    }
}
