// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Wheel;
using CMiX.UI.Drag;
using CMiX.UI.Menus;

namespace CMiX.UI.Controls.Number
{
    public class DragValue : TemplatedControl, IValueText, ICaptioned, IEditableValue
    {
        private Border? _borderValueDisplay;
        private NumericInput? _input;
        private Button? _addButton;
        private Button? _subButton;
        private Point? _mouseDownPos;
        private Point? _cursorDownScreenPos;
        private bool _dragging;
        private Point _lastPosition;
        private DragNumeric? _drag;
        private readonly ContextMenuGuard _contextMenuGuard;

        public DragValue()
        {
            AddHandler(PointerPressedEvent, Control_PointerPressed, RoutingStrategies.Tunnel);
            AddHandler(PointerWheelChangedEvent, Control_PointerWheelChanged, RoutingStrategies.Tunnel);
            _contextMenuGuard = ContextMenuGuard.Install(this, () => IsEditing, () => new[] { LeadingContent, TrailingContent });
            ValueMenu.Follow(this, ResetCommandProperty, ResetAllCommandProperty);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (_borderValueDisplay != null)
            {
                _borderValueDisplay.RemoveHandler(PointerPressedEvent, Border_PointerPressed);
                _borderValueDisplay.RemoveHandler(PointerReleasedEvent, Border_PointerReleased);
                _borderValueDisplay.RemoveHandler(PointerMovedEvent, Border_PointerMoved);
                _borderValueDisplay.PointerCaptureLost -= Border_PointerCaptureLost;
            }
            if (_addButton != null)
                _addButton.Click -= AddButton_Click;
            if (_subButton != null)
                _subButton.Click -= SubButton_Click;
            if (_input != null)
                _input.PropertyChanged -= Input_PropertyChanged;

            _borderValueDisplay = e.NameScope.Find<Border>("borderValueDisplay");
            _addButton = e.NameScope.Find<Button>("AddButton");
            _subButton = e.NameScope.Find<Button>("SubButton");
            _input = e.NameScope.Find<NumericInput>("numericInput");
            if (_input != null)
                _input.PropertyChanged += Input_PropertyChanged;

            if (_borderValueDisplay != null)
            {
                _borderValueDisplay.AddHandler(PointerPressedEvent, Border_PointerPressed, RoutingStrategies.Tunnel);
                _borderValueDisplay.AddHandler(PointerReleasedEvent, Border_PointerReleased, RoutingStrategies.Tunnel);
                _borderValueDisplay.AddHandler(PointerMovedEvent, Border_PointerMoved, RoutingStrategies.Tunnel);
                _borderValueDisplay.PointerCaptureLost += Border_PointerCaptureLost;
            }

            if (_addButton != null)
                _addButton.Click += AddButton_Click;

            if (_subButton != null)
                _subButton.Click += SubButton_Click;
        }

        private void Border_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => EndDrag();

        // A typed edit comes back from the input as the current value, as a drag does: a binding of Value in a template keeps driving it.
        private void Input_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != NumericInput.ValueProperty || _input == null)
                return;

            SetCurrentValue(ValueProperty, _input.Value);
        }


        bool IValueText.CanCopyValueText() => true;

        string IValueText.CopyValueText() => ValueText.Format(Value);

        bool IValueText.CanPasteValueText(string? text) => !IsReadOnly && ValueText.TryParse(text, out _);

        void IValueText.PasteValueText(string? text)
        {
            if (IsReadOnly || !ValueText.TryParse(text, out var number))
                return;

            if (IsInteger)
                number = NumberRules.ToInteger(number);
            SetCurrentValue(ValueProperty, Math.Clamp(number, Minimum, Maximum));
        }

        bool IEditableValue.CanEdit => !IsReadOnly;

        private void Border_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_borderValueDisplay == null || !e.GetCurrentPoint(_borderValueDisplay).Properties.IsLeftButtonPressed)
                return;

            if (IsEditing || !_borderValueDisplay.IsPointerOver)
                return;

            _mouseDownPos = e.GetPosition(_borderValueDisplay);
            _cursorDownScreenPos = CursorWin32.GetMousePosition();
            _dragging = false;

            e.Pointer.Capture(_borderValueDisplay);
            PseudoClasses.Set(":pressed", true);
            _drag = DragNumeric.Start(this, _borderValueDisplay, _mouseDownPos.Value, _borderValueDisplay, CancelDrag);
            e.Handled = true;
        }

        private void Border_PointerMoved(object? sender, PointerEventArgs e)
        {
            if (_mouseDownPos == null || _borderValueDisplay == null)
                return;

            if (CursorWin32.LostTheMouse(_borderValueDisplay, e))
                return;

            // The position goes on when the cursor is moved to the other side of the screen.
            var current = _drag?.Position(e) ?? e.GetPosition(_borderValueDisplay);

            if (!_dragging)
            {
                if (!DragStartRules.IsDrag(_mouseDownPos.Value, current))
                    return;

                _dragging = true;
                _lastPosition = current;
                return;
            }

            // The value changes by pixels of the screen, so the units of the visual are scaled back.
            var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
            double step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? SmallChange : LargeChange;
            AdjustValue((current.X - _lastPosition.X) * scaling * step);
            _lastPosition = current;
        }

        private void Border_PointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_mouseDownPos != null && _borderValueDisplay != null)
            {
                var up = e.GetPosition(_borderValueDisplay);

                if (!_dragging && !DragStartRules.IsDrag(_mouseDownPos.Value, up))
                    SetCurrentValue(IsEditingProperty, true);

                PlaceCursorBack();
            }

            EndDrag();
            e.Pointer.Capture(null);
        }

        // After a drag the cursor goes back to the place of the press.
        private void PlaceCursorBack()
        {
            if (_dragging && _cursorDownScreenPos != null)
                CursorWin32.PlaceCursorAt(_cursorDownScreenPos.Value);
        }

        private void CancelDrag()
        {
            PlaceCursorBack();
            EndDrag();
        }

        // The pointer can be taken away without a release. The field must then stop following the mouse and show the cursor again.
        private void EndDrag()
        {
            PseudoClasses.Set(":pressed", false);
            _mouseDownPos = null;
            _drag?.CommitMode();
            _drag = null;
            _cursorDownScreenPos = null;
            _dragging = false;
        }

        private void Control_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            _contextMenuGuard.PointerPressed(e.GetCurrentPoint(this).Properties.IsRightButtonPressed);
        }

        // Ctrl and the wheel step the value once per wheel event. A plain wheel goes on to the panel around.
        private void Control_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (!WheelStepRules.IsStepFor(this, e) || IsEditing || IsReadOnly)
                return;

            // An integer steps by 1, also with Shift. A decimal steps by WheelChange.
            if (IsInteger)
                AdjustValue(WheelStepRules.SignedWholeStep(e));
            else
                AdjustValue(WheelStepRules.SignedStep(e, WheelChange));

            e.Handled = true;
        }

        private void AddButton_Click(object? sender, RoutedEventArgs e)
        {
            AdjustValue(SmallChange);
            e.Handled = true;
        }

        private void SubButton_Click(object? sender, RoutedEventArgs e)
        {
            AdjustValue(-SmallChange);
            e.Handled = true;
        }

        // The control writes its own value as the current value, so a binding of Value in a template keeps driving it.
        private void AdjustValue(double delta)
        {
            SetCurrentValue(ValueProperty, Math.Clamp(Value + delta, Minimum, Maximum));
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<DragValue, string>(nameof(Caption), string.Empty, defaultBindingMode: BindingMode.TwoWay);
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        public static readonly StyledProperty<double> MaximumProperty =
            AvaloniaProperty.Register<DragValue, double>(nameof(Maximum), 10000.0, defaultBindingMode: BindingMode.TwoWay);
        public double Maximum
        {
            get => GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public static readonly StyledProperty<double> MinimumProperty =
            AvaloniaProperty.Register<DragValue, double>(nameof(Minimum), -10000.0, defaultBindingMode: BindingMode.TwoWay);
        public double Minimum
        {
            get => GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public static readonly StyledProperty<double> ValueProperty =
            AvaloniaProperty.Register<DragValue, double>(nameof(Value), 0.0, defaultBindingMode: BindingMode.TwoWay);
        public double Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        // The value change per pixel of mouse move. Shift gives the small step.
        public const double DefaultLargeChange = 0.001;
        public const double DefaultSmallChange = 0.0001;

        public static readonly StyledProperty<double> SmallChangeProperty =
            AvaloniaProperty.Register<DragValue, double>(nameof(SmallChange), DefaultSmallChange, defaultBindingMode: BindingMode.TwoWay);
        public double SmallChange
        {
            get => GetValue(SmallChangeProperty);
            set => SetValue(SmallChangeProperty, value);
        }

        public static readonly StyledProperty<double> LargeChangeProperty =
            AvaloniaProperty.Register<DragValue, double>(nameof(LargeChange), DefaultLargeChange, defaultBindingMode: BindingMode.TwoWay);
        public double LargeChange
        {
            get => GetValue(LargeChangeProperty);
            set => SetValue(LargeChangeProperty, value);
        }

        // The value change per wheel event with Ctrl. Ctrl and Shift give a tenth of it.
        public const double DefaultWheelChange = 0.01;

        public static readonly StyledProperty<double> WheelChangeProperty =
            AvaloniaProperty.Register<DragValue, double>(nameof(WheelChange), DefaultWheelChange, defaultBindingMode: BindingMode.TwoWay);
        public double WheelChange
        {
            get => GetValue(WheelChangeProperty);
            set => SetValue(WheelChangeProperty, value);
        }

        public static readonly StyledProperty<bool> IsEditingProperty =
            AvaloniaProperty.Register<DragValue, bool>(nameof(IsEditing), false, defaultBindingMode: BindingMode.TwoWay);
        public bool IsEditing
        {
            get => GetValue(IsEditingProperty);
            set => SetValue(IsEditingProperty, value);
        }

        public static readonly StyledProperty<bool> IsIntegerProperty =
            AvaloniaProperty.Register<DragValue, bool>(nameof(IsInteger), false, defaultBindingMode: BindingMode.TwoWay);
        public bool IsInteger
        {
            get => GetValue(IsIntegerProperty);
            set => SetValue(IsIntegerProperty, value);
        }

        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<DragValue, bool>(nameof(IsReadOnly), false, defaultBindingMode: BindingMode.OneWay);
        public bool IsReadOnly
        {
            get => GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        public static readonly StyledProperty<object> LeadingContentProperty =
            AvaloniaProperty.Register<DragValue, object>(nameof(LeadingContent));
        public object LeadingContent
        {
            get => GetValue(LeadingContentProperty);
            set => SetValue(LeadingContentProperty, value);
        }

        public static readonly StyledProperty<object> TrailingContentProperty =
            AvaloniaProperty.Register<DragValue, object>(nameof(TrailingContent));
        public object TrailingContent
        {
            get => GetValue(TrailingContentProperty);
            set => SetValue(TrailingContentProperty, value);
        }

        // Draws the value inside the value area. The data of the template is the value as text.
        public static readonly StyledProperty<IDataTemplate?> DisplayTemplateProperty =
            AvaloniaProperty.Register<DragValue, IDataTemplate?>(nameof(DisplayTemplate));
        public IDataTemplate? DisplayTemplate
        {
            get => GetValue(DisplayTemplateProperty);
            set => SetValue(DisplayTemplateProperty, value);
        }

        public static readonly StyledProperty<ICommand> ResetCommandProperty =
            AvaloniaProperty.Register<DragValue, ICommand>(nameof(ResetCommand));
        public ICommand ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        // Set when this editor is one part of a group (a vector). The Reset menu then also has Reset All.
        public static readonly StyledProperty<ICommand> ResetAllCommandProperty =
            AvaloniaProperty.Register<DragValue, ICommand>(nameof(ResetAllCommand));

        public ICommand ResetAllCommand
        {
            get => GetValue(ResetAllCommandProperty);
            set => SetValue(ResetAllCommandProperty, value);
        }
    }
}
