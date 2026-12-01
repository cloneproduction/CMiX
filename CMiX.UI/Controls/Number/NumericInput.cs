// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Interaction;

namespace CMiX.UI.Controls.Number
{
    [TemplatePart("PART_TextBox", typeof(TextBox))]
    public class NumericInput : TemplatedControl, IModeTemporary
    {
        private TextBox? _textBox;
        private PressEndsMode? _modePress;

        public static readonly StyledProperty<double> ValueProperty =
            AvaloniaProperty.Register<NumericInput, double>(nameof(Value), 0.0, defaultBindingMode: BindingMode.TwoWay);
        public double Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public static readonly StyledProperty<bool> IsEditingProperty =
            AvaloniaProperty.Register<NumericInput, bool>(nameof(IsEditing), false, defaultBindingMode: BindingMode.TwoWay);
        public bool IsEditing
        {
            get => GetValue(IsEditingProperty);
            set => SetValue(IsEditingProperty, value);
        }

        public static readonly StyledProperty<double> MinimumProperty =
            AvaloniaProperty.Register<NumericInput, double>(nameof(Minimum), double.MinValue);
        public double Minimum
        {
            get => GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public static readonly StyledProperty<double> MaximumProperty =
            AvaloniaProperty.Register<NumericInput, double>(nameof(Maximum), double.MaxValue);
        public double Maximum
        {
            get => GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public static readonly StyledProperty<bool> IsIntegerProperty =
            AvaloniaProperty.Register<NumericInput, bool>(nameof(IsInteger));
        public bool IsInteger
        {
            get => GetValue(IsIntegerProperty);
            set => SetValue(IsIntegerProperty, value);
        }

        static NumericInput()
        {
            IsEditingProperty.Changed.AddClassHandler<NumericInput>(OnIsEditingChanged);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            if (_textBox != null)
            {
                _textBox.KeyDown -= TextBox_KeyDown;
                _textBox.DoubleTapped -= TextBox_DoubleTapped;
            }

            _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
            if (_textBox != null)
            {
                _textBox.KeyDown += TextBox_KeyDown;
                _textBox.DoubleTapped += TextBox_DoubleTapped;
            }
        }

        private static void OnIsEditingChanged(NumericInput control, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.GetNewValue<bool>())
                control.EnterEditMode();
            else
                control.ExitEditMode();
        }

        private void TextBox_DoubleTapped(object? sender, TappedEventArgs e)
        {
            _textBox?.SelectAll();
            e.Handled = true;
        }

        private void EnterEditMode()
        {
            // The theme keeps the control hidden through IsVisible until editing starts,
            // and Avalonia never measures an invisible control, so the template is not
            // applied yet on the first edit. Become visible first and force the template
            // so PART_TextBox exists. The control overlaps the value display in the same
            // grid cell, so toggling IsVisible causes no layout shift.
            IsVisible = true;
            ApplyTemplate();
            if (_textBox == null) return;

            if (IsInteger)
                _textBox.Text = ValueText.FormatDisplayInteger(Value);
            else
                _textBox.Text = ValueText.FormatDisplay(Value);
            _modePress?.Dispose();
            _modePress = PressEndsMode.Start(this, this);
            Dispatcher.UIThread.Post(() =>
            {
                _textBox.Focus();
                _textBox.SelectAll();
            }, DispatcherPriority.Loaded);
        }

        private void ExitEditMode()
        {
            IsVisible = false;
            _modePress?.Dispose();
            _modePress = null;
            var topLevel = TopLevel.GetTopLevel(this);
            topLevel?.Focus();
        }

        public void Commit()
        {
            if (_textBox != null && ValueText.TryParse(_textBox.Text, out double result))
            {
                if (IsInteger)
                    result = NumberRules.ToInteger(result);
                SetCurrentValue(ValueProperty, Math.Clamp(result, Minimum, Maximum));
            }
            SetCurrentValue(IsEditingProperty, false);
        }

        // The typed text goes. Value changes only in Commit, so nothing is restored.
        private void Cancel()
        {
            SetCurrentValue(IsEditingProperty, false);
        }

        bool IModeTemporary.IsInMode => IsEditing;

        void IModeTemporary.CommitMode() => Commit();

        void IModeTemporary.CancelMode() => Cancel();

        private void TextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                Commit();
            else if (e.Key == Key.Escape)
                Cancel();
            else if (e.Key == Key.Tab)
                CommitAndEditNext(e);
        }

        // Tab commits the value and edits the next editor. Shift+Tab edits the previous one.
        private void CommitAndEditNext(KeyEventArgs e)
        {
            e.Handled = true;
            var next = EditCycle.Find(this, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            Commit();
            if (next == null) return;

            next.IsEditing = true;
            (next as Control)?.BringIntoView();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            if (IsEditing)
                Cancel();
            base.OnDetachedFromVisualTree(e);
        }
    }
}
