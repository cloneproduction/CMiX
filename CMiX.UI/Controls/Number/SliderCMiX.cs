// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Positioning;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Number
{
    public class SliderCMiX : Slider, IValueText, ICaptioned, IEditableValue, IDragTarget
    {
        public static readonly StyledProperty<bool> IsEditableProperty =
            AvaloniaProperty.Register<SliderCMiX, bool>(nameof(IsEditable), true);
        public bool IsEditable
        {
            get => GetValue(IsEditableProperty);
            set => SetValue(IsEditableProperty, value);
        }

        public static readonly StyledProperty<bool> IsEditingProperty =
            AvaloniaProperty.Register<SliderCMiX, bool>(nameof(IsEditing));
        public bool IsEditing
        {
            get => GetValue(IsEditingProperty);
            set => SetValue(IsEditingProperty, value);
        }

        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<SliderCMiX, bool>(nameof(IsReadOnly), false, defaultBindingMode: BindingMode.OneWay);
        public bool IsReadOnly
        {
            get => GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<SliderCMiX, string>(nameof(Caption), "");
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        // Reserves space on the right for a control like ButtonModulatorAssign, so a SliderCMiX
        // with a trailing button lines up with a plain one - see DragValue.TrailingContent for the
        // same mechanism on the other value editor.
        public static readonly StyledProperty<object> TrailingContentProperty =
            AvaloniaProperty.Register<SliderCMiX, object>(nameof(TrailingContent));
        public object TrailingContent
        {
            get => GetValue(TrailingContentProperty);
            set => SetValue(TrailingContentProperty, value);
        }

        public static readonly StyledProperty<ICommand> ResetCommandProperty =
            AvaloniaProperty.Register<SliderCMiX, ICommand>(nameof(ResetCommand));
        public ICommand ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }


        public static readonly DirectProperty<SliderCMiX, CornerSide> FillCornersProperty =
            AvaloniaProperty.RegisterDirect<SliderCMiX, CornerSide>(nameof(FillCorners), slider => slider.FillCorners);

        private CornerSide fillCorners = CornerSide.Start;

        // The corners of the fill: the start side, or every corner of the place when the rest of the field is narrower than the radius.
        public CornerSide FillCorners
        {
            get => fillCorners;
            private set => SetAndRaise(FillCornersProperty, ref fillCorners, value);
        }

        private static readonly StyledProperty<CornerRadius> RadiusTokenProperty =
            AvaloniaProperty.Register<SliderCMiX, CornerRadius>("RadiusToken");

        private RepeatButton? increaseButton;

        bool IValueText.CanCopyValueText() => true;

        string IValueText.CopyValueText() => ValueText.Format(Value);

        bool IValueText.CanPasteValueText(string? text) => !IsReadOnly && ValueText.TryParse(text, out _);

        void IValueText.PasteValueText(string? text)
        {
            if (IsReadOnly || !ValueText.TryParse(text, out var number))
                return;

            SetCurrentValue(ValueProperty, Math.Clamp(number, Minimum, Maximum));
        }

        protected override Type StyleKeyOverride => typeof(SliderCMiX);

        private Border? Border { get; set; }
        private readonly ContextMenuGuard _contextMenuGuard;
        private readonly ValueEdit _edit;
        private readonly ValuePress _press;

        public SliderCMiX()
        {
            _edit = new ValueEdit(this, ValueProperty, IsEditingProperty);
            _press = ValuePress.Of(this, PseudoClasses);
            AddHandler(PointerPressedEvent, OnTunnelPointerPressed, RoutingStrategies.Tunnel);
            AddHandler(PointerWheelChangedEvent, OnTunnelPointerWheelChanged, RoutingStrategies.Tunnel);
            _contextMenuGuard = ContextMenuGuard.InstallWithEditModeAndSideContent(this, () => IsEditing, () => new[] { TrailingContent });
            ValueMenu.Follow(this, ResetCommandProperty);
            this.Bind(RadiusTokenProperty, this.GetResourceObservable("CornerRadiusAll"));
            ShowKeyHints();
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            Border = e.NameScope.Find<Border>("sliderBorder");
            _edit.FindInput(e.NameScope);

            if (increaseButton != null)
                increaseButton.SizeChanged -= OnIncreaseButtonSizeChanged;
            increaseButton = e.NameScope.Find<RepeatButton>("PART_IncreaseButton");
            if (increaseButton != null)
                increaseButton.SizeChanged += OnIncreaseButtonSizeChanged;
            UpdateFillCorners();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == RadiusTokenProperty || change.Property == IsDirectionReversedProperty)
                UpdateFillCorners();
            if (change.Property == IsEditingProperty || change.Property == IsReadOnlyProperty || change.Property == IsEditableProperty)
                ShowKeyHints();
        }

        // The control is the one writer of its key hints.
        private void ShowKeyHints()
        {
            var kind = ValueKeyHintKind.Decimal;
            if (!IsEditable)
                kind = ValueKeyHintKind.DecimalNotEditable;

            var state = ValueKeyHintState.Idle;
            if (IsReadOnly)
                state = ValueKeyHintState.ReadOnly;
            if (_press.IsPressed)
                state = ValueKeyHintState.Dragging;
            if (IsEditing)
                state = ValueKeyHintState.Editing;

            KeyHintSource.SetHints(this, ValueKeyHints.For(kind, state));
        }

        private void OnIncreaseButtonSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateFillCorners();

        private void UpdateFillCorners()
        {
            var side = CornerSide.Start;
            if (IsDirectionReversed)
                side = CornerSide.End;

            var restWidth = increaseButton?.Bounds.Width ?? 0;
            FillCorners = ControlPositionRules.SideNearEnd(side, restWidth, GetValue(RadiusTokenProperty).TopLeft);
        }

        bool IEditableValue.CanEdit => IsEditable && !IsReadOnly;

        // The thumb follows the cursor: one pixel of mouse move is one pixel of the track. Shift makes the drag fine (DragStepRules).
        // The running value keeps every move. Ctrl shows it snapped to a tenth of the range, so a small move still reaches the next step.
        private const double SnapStepsPerRange = 10;

        private void OnTunnelPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            _contextMenuGuard.PointerPressed(e.GetCurrentPoint(this).Properties.IsRightButtonPressed);

            if (Border == null)
                return;

            // A press on TrailingContent (the modulator assign button) is not a drag. Only a press on the track starts a drag.
            if (!_press.TryStart(Border, this, e))
                return;

            _press.Begin(Value);
            ShowKeyHints();
        }

        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            if (Border == null)
                return;

            var length = Border.Bounds.Width;
            var move = delta.X;
            if (Orientation == Orientation.Vertical)
            {
                length = Border.Bounds.Height;
                move = -delta.Y;
            }

            if (length <= 0)
                return;

            var range = Maximum - Minimum;
            var running = _press.Move(move / length * range * DragStepRules.FineFactorOf(modifiers), Minimum, Maximum);

            if (!modifiers.HasFlag(KeyModifiers.Control))
            {
                SetCurrentValue(ValueProperty, running);
                return;
            }

            SetCurrentValue(ValueProperty, _press.Snap(range / SnapStepsPerRange, Minimum, Maximum));
        }

        void IDragTarget.Click() => _edit.EnterEditMode();

        void IDragTarget.Restore() => SetCurrentValue(ValueProperty, _press.Restore());

        // After a drag the cursor goes on the thumb of the value.
        Point IDragTarget.CursorHome()
        {
            if (Border == null)
                return default;

            var thumb = new Point(NumberRemap.Map(Value, Minimum, Maximum, 0, Border.Bounds.Width), Border.Bounds.Height / 2);
            if (Orientation == Orientation.Vertical)
                thumb = new Point(Border.Bounds.Width / 2, NumberRemap.Map(Value, Maximum, Minimum, 0, Border.Bounds.Height));

            return InsideTheTrack(thumb);
        }

        void IDragTarget.DragEnded()
        {
            _press.End();
            ShowKeyHints();
        }

        // Ctrl and the wheel step the value by this part of the range. Ctrl and Shift give a tenth of the step.
        private const double WheelStepsPerRange = 100;

        // Ctrl and the wheel step the value once per wheel event. A plain wheel goes on to the panel around.
        private void OnTunnelPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (!WheelStepRules.IsStepFor(this, e) || IsEditing || IsReadOnly)
                return;

            SetCurrentValue(ValueProperty, Math.Clamp(Value + WheelStepRules.SignedStep(e, (Maximum - Minimum) / WheelStepsPerRange), Minimum, Maximum));
            e.Handled = true;
        }

        // The cursor goes back on the thumb. At the end of the track the thumb is on the far edge, and a cursor on
        // the edge itself is outside the track, so the next press would miss the slider. The cursor stays a few
        // units inside the track.
        private const double CursorInset = 3;

        // The point is in the coordinates of the border. The result is in the coordinates of the slider.
        private Point InsideTheTrack(Point pointOfTrack)
        {
            var point = Border!.TranslatePoint(pointOfTrack, this) ?? pointOfTrack;
            var track = new Rect(Border.TranslatePoint(default, this) ?? default, Border.Bounds.Size);

            return new Point(
                Clamp(point.X, track.X + CursorInset, track.Right - 1 - CursorInset),
                Clamp(point.Y, track.Y + CursorInset, track.Bottom - 1 - CursorInset));
        }

        // A track shorter than twice the inset keeps its middle.
        private static double Clamp(double value, double low, double high)
        {
            if (low > high)
                return (low + high) / 2;

            return Math.Clamp(value, low, high);
        }
    }
}
