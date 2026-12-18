// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CMiX.UI.Controls.Number;

namespace CMiX.UI.Values
{
    // The edit mode of a SliderCMiX and of a DragValue. A click enters it only when the control can edit.
    // A typed value comes back from the edit box as the current value, so a binding of Value in a template keeps driving the control.
    internal sealed class ValueEdit
    {
        private readonly TemplatedControl _owner;
        private readonly StyledProperty<double> _valueProperty;
        private readonly StyledProperty<bool> _isEditingProperty;
        private NumericInput? _input;

        public ValueEdit(TemplatedControl owner, StyledProperty<double> valueProperty, StyledProperty<bool> isEditingProperty)
        {
            _owner = owner;
            _valueProperty = valueProperty;
            _isEditingProperty = isEditingProperty;
        }

        // Finds the edit box in the template that the owner applied.
        public void FindInput(INameScope nameScope)
        {
            if (_input is not null)
                _input.PropertyChanged -= Input_PropertyChanged;

            _input = nameScope.Find<NumericInput>("numericInput");
            if (_input is not null)
                _input.PropertyChanged += Input_PropertyChanged;
        }

        public void EnterEditMode()
        {
            if (_owner is IEditableValue { CanEdit: true })
                _owner.SetCurrentValue(_isEditingProperty, true);
        }

        private void Input_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != NumericInput.ValueProperty || _input is null)
                return;

            _owner.SetCurrentValue(_valueProperty, _input.Value);
        }
    }
}
