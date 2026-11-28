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
using CMiX.UI.Controls.Wheel;
using CMiX.UI.Converters;
using CMiX.UI.Mathematics;
using CMiX.UI.Panels;

namespace CMiX.UI.Controls.Number
{
    public class SliderCMiX : Slider, IValueText, ICaptioned, IEditableValue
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

        private IDisposable? radiusBinding;
        private RepeatButton? increaseButton;

        bool IValueText.CanCopyValueText() => true;

        string IValueText.CopyValueText() => ValueText.Format(Value);

        bool IValueText.CanPasteValueText(string? text) => !IsReadOnly && ValueText.TryParse(text, out _);

        void IValueText.PasteValueText(string? text)
        {
            if (IsReadOnly || !ValueText.TryParse(text, out var number))
                return;

            Value = Math.Clamp(number, Minimum, Maximum);
        }

        protected override Type StyleKeyOverride => typeof(SliderCMiX);

        private Border? Border { get; set; }
        private readonly ContextMenuGuard _contextMenuGuard;

        public SliderCMiX()
        {
            AddHandler(PointerPressedEvent, OnTunnelPointerPressed, RoutingStrategies.Tunnel);
            AddHandler(PointerMovedEvent, OnTunnelPointerMoved, RoutingStrategies.Tunnel);
            AddHandler(PointerReleasedEvent, OnTunnelPointerReleased, RoutingStrategies.Tunnel);
            AddHandler(PointerWheelChangedEvent, OnTunnelPointerWheelChanged, RoutingStrategies.Tunnel);
            _contextMenuGuard = ContextMenuGuard.Install(this, () => IsEditing, () => new[] { TrailingContent });
            ValueMenu.Follow(this, ResetCommandProperty);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            Border = e.NameScope.Find<Border>("sliderBorder");

            if (increaseButton != null)
                increaseButton.PropertyChanged -= OnIncreaseButtonPropertyChanged;
            increaseButton = e.NameScope.Find<RepeatButton>("PART_IncreaseButton");
            if (increaseButton != null)
                increaseButton.PropertyChanged += OnIncreaseButtonPropertyChanged;
            UpdateFillCorners();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            radiusBinding = this.Bind(RadiusTokenProperty, this.GetResourceObservable("CornerRadiusAll"));
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            radiusBinding?.Dispose();
            radiusBinding = null;
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == RadiusTokenProperty || change.Property == IsDirectionReversedProperty)
                UpdateFillCorners();
        }

        private void OnIncreaseButtonPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == BoundsProperty)
                UpdateFillCorners();
        }

        private void UpdateFillCorners()
        {
            var side = CornerSide.Start;
            if (IsDirectionReversed)
                side = CornerSide.End;

            var restWidth = increaseButton?.Bounds.Width ?? 0;
            FillCorners = ControlPositionRules.SideNearEnd(side, restWidth, GetValue(RadiusTokenProperty).TopLeft);
        }

        bool IEditableValue.CanEdit => IsEditable && !IsReadOnly;

        // A gesture that loses the pointer without a release must not leave the value interaction
        // scope open, which would keep throttling every later write in the application. Ending
        // through the handle keeps a capture loss that follows a gesture this slider never
        // started, or one it already ended, from flushing whatever scope is open now.
        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            EndDrag();
        }

        // The pointer can be taken away without a release, for example when the popup of the slider closes.
        // The slider must not keep following the mouse after that.
        private void EndDrag()
        {
            isDragging = false;
            _dragStarted = false;
            _drag?.CommitMode();
            _drag = null;
            PseudoClasses.Set(":pressed", false);
        }

        // The thumb follows the cursor: one pixel of mouse move is one pixel of the track.
        // Shift divides the change by 100. Ctrl multiplies it by 10.
        private const double ShiftFactor = 0.01;
        private const double CtrlFactor = 10;

        private DragNumeric? _drag;
        private bool isDragging = false;
        private bool _dragStarted = false;
        // The points are in the coordinates of Border, and go to the screen through Border.
        private Point _lastPoint;
        private Point _mouseDownPoint;

        private void OnTunnelPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            var properties = e.GetCurrentPoint(this).Properties;
            _contextMenuGuard.PointerPressed(properties.IsRightButtonPressed);

            if (!properties.IsLeftButtonPressed || IsEditing || Border == null)
                return;

            // A click on TrailingContent (the modulator assign button) is not a drag on the
            // slider itself - only claim it when the press lands on the slider's own track,
            // the same guard DragValue already uses for its own trailing content.
            if (!Border.IsPointerOver)
                return;

            isDragging = true;
            _dragStarted = false;
            _lastPoint = e.GetPosition(Border);
            _mouseDownPoint = _lastPoint;
            e.Pointer.Capture(this);
            _drag = DragNumeric.Start(this, Border, _lastPoint, this, CancelDrag);
            Focus();
            PseudoClasses.Set(":pressed", true);
            e.Handled = true;
        }

        private void OnTunnelPointerMoved(object? sender, PointerEventArgs e)
        {
            if (IsEditing || !isDragging || Border == null || e.Pointer.Captured != this)
                return;

            if (DragEditHelper.LostTheMouse(this, e))
                return;

            // The position goes on when the cursor is moved to the other side of the screen.
            var currentPoint = _drag?.Position(e) ?? e.GetPosition(Border);

            if (!_dragStarted)
            {
                _dragStarted = true;
                return;
            }

            var delta = Orientation == Orientation.Vertical ? _lastPoint.Y - currentPoint.Y : currentPoint.X - _lastPoint.X;
            _lastPoint = currentPoint;

            var length = Orientation == Orientation.Vertical ? Border.Bounds.Height : Border.Bounds.Width;
            if (length <= 0)
                return;

            var factor = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? ShiftFactor
                : e.KeyModifiers.HasFlag(KeyModifiers.Control) ? CtrlFactor
                : 1;
            Value = Math.Clamp(Value + delta / length * (Maximum - Minimum) * factor, Minimum, Maximum);
        }

        // Ctrl and the wheel step the value by this part of the range. Ctrl and Shift give a tenth of the step.
        private const double WheelStepsPerRange = 100;

        // Ctrl and the wheel step the value once per wheel event. A plain wheel goes on to the panel around.
        private void OnTunnelPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (!WheelStepRules.IsStepFor(this, e) || IsEditing || IsReadOnly)
                return;

            Value = Math.Clamp(Value + WheelStepRules.SignedStep(e, (Maximum - Minimum) / WheelStepsPerRange), Minimum, Maximum);
            e.Handled = true;
        }

        // The cursor goes back on the thumb. At the end of the track the thumb is on the far edge, and a cursor on
        // the edge itself is outside the track, so the next press would miss the slider. The cursor stays a few
        // pixels inside the track, on the screen.
        private const int CursorInset = 3;

        // The point is in the coordinates of the border. The result is a screen point.
        private Point InsideTheTrack(Point pointOfTrack)
        {
            var point = Border!.PointToScreen(pointOfTrack);
            var track = ScreenOf.Rect(Border);

            return new Point(
                Clamp(point.X, track.X + CursorInset, track.Right - 1 - CursorInset),
                Clamp(point.Y, track.Y + CursorInset, track.Bottom - 1 - CursorInset));
        }

        // A track shorter than twice the inset keeps its middle.
        private static int Clamp(int value, int low, int high) => low > high ? (low + high) / 2 : Math.Clamp(value, low, high);

        private void OnTunnelPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!isDragging || Border == null)
                return;

            var upPoint = e.GetPosition(Border);
            if (!DragStartRules.IsDrag(_mouseDownPoint, upPoint) && IsEditable)
            {
                IsEditing = true;
                DragEditHelper.PlaceCursorAt(InsideTheTrack(_mouseDownPoint));
            }
            else
            {
                PlaceCursorOnTheThumb();
            }

            e.Pointer.Capture(null);
            EndDrag();
        }

        private void PlaceCursorOnTheThumb()
        {
            var pointFromValue = new Point();

            if (Orientation == Orientation.Vertical)
                pointFromValue = new Point(Border!.Bounds.Width / 2, MathHelper.Map(Value, Maximum, Minimum, 0, Border.Bounds.Height));
            else if (Orientation == Orientation.Horizontal)
                pointFromValue = new Point(MathHelper.Map(Value, Minimum, Maximum, 0, Border!.Bounds.Width), Border.Bounds.Height / 2);

            DragEditHelper.PlaceCursorAt(InsideTheTrack(pointFromValue));
        }

        // The value is back at the start, so the cursor goes on the thumb at the start value.
        private void CancelDrag()
        {
            PlaceCursorOnTheThumb();
            EndDrag();
        }
    }
}
