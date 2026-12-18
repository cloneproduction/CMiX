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
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Number
{
    public class DragValue : TemplatedControl, IValueText, ICaptioned, IEditableValue, IDragTarget
    {
        private Border? _borderValueDisplay;
        private Button? _addButton;
        private Button? _subButton;
        private Point _pressPoint;
        private readonly ContextMenuGuard _contextMenuGuard;
        private readonly ValueEdit _edit;
        private readonly ValuePress _press;

        public DragValue()
        {
            _edit = new ValueEdit(this, ValueProperty, IsEditingProperty);
            _press = ValuePress.Of(this, PseudoClasses);
            AddHandler(PointerPressedEvent, Control_PointerPressed, RoutingStrategies.Tunnel);
            AddHandler(PointerWheelChangedEvent, Control_PointerWheelChanged, RoutingStrategies.Tunnel);
            _contextMenuGuard = ContextMenuGuard.InstallWithEditModeAndSideContent(this, () => IsEditing, () => new[] { LeadingContent, TrailingContent });
            ValueMenu.FollowWithResetAll(this, ResetCommandProperty, ResetAllCommandProperty);
            ShowKeyHints();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsEditingProperty || change.Property == IsReadOnlyProperty || change.Property == IsIntegerProperty)
                ShowKeyHints();
        }

        // The control is the one writer of its key hints.
        private void ShowKeyHints()
        {
            var kind = ValueKeyHintKind.Decimal;
            if (IsInteger)
                kind = ValueKeyHintKind.Integer;

            var state = ValueKeyHintState.Idle;
            if (IsReadOnly)
                state = ValueKeyHintState.ReadOnly;
            if (_press.IsPressed)
                state = ValueKeyHintState.Dragging;
            if (IsEditing)
                state = ValueKeyHintState.Editing;

            KeyHintSource.SetHints(this, ValueKeyHints.For(kind, state));
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (_borderValueDisplay != null)
                _borderValueDisplay.RemoveHandler(PointerPressedEvent, Border_PointerPressed);
            if (_addButton != null)
                _addButton.Click -= AddButton_Click;
            if (_subButton != null)
                _subButton.Click -= SubButton_Click;

            _borderValueDisplay = e.NameScope.Find<Border>("borderValueDisplay");
            _addButton = e.NameScope.Find<Button>("AddButton");
            _subButton = e.NameScope.Find<Button>("SubButton");
            _edit.FindInput(e.NameScope);

            if (_borderValueDisplay != null)
                _borderValueDisplay.AddHandler(PointerPressedEvent, Border_PointerPressed, RoutingStrategies.Tunnel);

            if (_addButton != null)
                _addButton.Click += AddButton_Click;

            if (_subButton != null)
                _subButton.Click += SubButton_Click;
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
            // The sub and add buttons lie over the frame. A press on a button goes to the button and starts no drag.
            if (_borderValueDisplay == null || IsInSideButton(e.Source))
                return;

            if (!_press.TryStart(_borderValueDisplay, _borderValueDisplay, e))
                return;

            _pressPoint = e.GetPosition(_borderValueDisplay);
            _press.Begin(Value);
            ShowKeyHints();
        }

        private bool IsInSideButton(object? source)
        {
            if (source is not Visual visual)
                return false;

            var button = visual.FindAncestorOfType<Button>(includeSelf: true);
            if (button == null)
                return false;

            return button == _addButton || button == _subButton;
        }

        // The value changes by pixels of the screen, so the units of the visual are scaled back.
        // The running value keeps every move. Ctrl shows it snapped to a step, so a small move still reaches the next step.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
            var move = delta.X * scaling * LargeChange;
            if (!IsInteger)
                move *= DragStepRules.FineFactorOf(modifiers);

            var running = _press.Move(move, Minimum, Maximum);

            if (!modifiers.HasFlag(KeyModifiers.Control))
            {
                SetCurrentValue(ValueProperty, running);
                return;
            }

            var step = DragStepRules.SnapStepDecimal;
            if (IsInteger)
                step = DragStepRules.SnapStepInteger;

            SetCurrentValue(ValueProperty, _press.Snap(step, Minimum, Maximum));
        }

        void IDragTarget.Click() => _edit.EnterEditMode();

        void IDragTarget.Restore() => SetCurrentValue(ValueProperty, _press.Restore());

        // After a drag the cursor goes back to the place of the press.
        Point IDragTarget.CursorHome() => _pressPoint;

        void IDragTarget.DragEnded()
        {
            _press.End();
            ShowKeyHints();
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

        // LargeChange is the value change per pixel of mouse move. SmallChange is the step of the + and - buttons.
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
