// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.ColorRamp
{
    // Edits the color stops of a gradient: a bar with one handle per stop, the add and remove buttons,
    // the index and the position of the active stop, and its color.
    public class EditorRamp : TemplatedControl, IValueText, ICaptioned, IDragTarget
    {
        private const string HandleThemeKey = "ToggleButtonRampStop";
        private const string HandleSizeKey = "ControlHeightXS";
        private const string HandleTipKey = "RampHandleOverhang";

        private Button? _add;
        private Button? _remove;
        private Control? _fill;
        private Canvas? _handles;
        private DragValue? _index;
        private ToggleButton? _color;
        private ColorPickerBase? _picker;
        private RampEdit? _subscribed;
        private DragGesture? _gesture;

        // The point that moves the active stop during a drag, in the units of the handles. It stays on the track.
        private Point _point;

        // The position of the active stop before the press, for a cancel.
        private float _pressPosition;
        private bool _refreshing;
        private string? _shownColor;

        // A click on a handle selects its stop, a drag of a handle moves it, and Delete removes the active stop.
        public static readonly IReadOnlyList<KeyHint> Hints = new[]
        {
            new KeyHint(ValueKeyHints.Click, "select"),
            ValueKeyHints.Move,
            new KeyHint(KeyGestureToTextConverter.TextOf(new KeyGesture(Key.Delete)), "remove"),
            ValueKeyHints.Menu,
        };

        // The default stops are made per control, so two editors never share one.
        public EditorRamp()
        {
            SetCurrentValue(RampProperty, RampEdit.Default());
            ContextMenuGuard.Install(this);
            ValueMenu.Follow(this, ResetCommandProperty);
            KeyHintSource.SetHints(this, Hints);
        }

        public static readonly StyledProperty<RampEdit?> RampProperty =
            AvaloniaProperty.Register<EditorRamp, RampEdit?>(nameof(Ramp), defaultBindingMode: BindingMode.TwoWay);
        public RampEdit? Ramp
        {
            get => GetValue(RampProperty);
            set => SetValue(RampProperty, value);
        }

        // The index of the active stop. A write selects that stop. It is a double for the index field, which shows whole numbers.
        public static readonly StyledProperty<double> ActiveIndexProperty =
            AvaloniaProperty.Register<EditorRamp, double>(nameof(ActiveIndex), defaultBindingMode: BindingMode.TwoWay);
        public double ActiveIndex
        {
            get => GetValue(ActiveIndexProperty);
            set => SetValue(ActiveIndexProperty, value);
        }

        // The position of the active stop. A write moves that stop.
        public static readonly StyledProperty<double> ActivePositionProperty =
            AvaloniaProperty.Register<EditorRamp, double>(nameof(ActivePosition), defaultBindingMode: BindingMode.TwoWay);
        public double ActivePosition
        {
            get => GetValue(ActivePositionProperty);
            set => SetValue(ActivePositionProperty, value);
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<EditorRamp, string>(nameof(Caption), string.Empty);
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<EditorRamp, ICommand?>(nameof(ResetCommand));
        public ICommand? ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        bool IValueText.CanCopyValueText() => Ramp is not null;

        string IValueText.CopyValueText() => Ramp is null ? string.Empty : RampText.Format(Ramp);

        bool IValueText.CanPasteValueText(string? text) => RampText.TryParse(text, out _);

        void IValueText.PasteValueText(string? text)
        {
            if (!RampText.TryParse(text, out var parsed))
                return;

            // A bound owner keeps its instance and sees the paste through Changed. The last stop is active.
            if (Ramp is null)
                Ramp = RampEdit.Default();
            Ramp.Load(parsed);
            Ramp.Select(parsed.Count - 1);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            DetachParts();

            _add = e.NameScope.Find<Button>("PART_Add");
            _remove = e.NameScope.Find<Button>("PART_Remove");
            _fill = e.NameScope.Find<Control>("PART_Fill");
            _handles = e.NameScope.Find<Canvas>("PART_Handles");
            _index = e.NameScope.Find<DragValue>("PART_Index");
            _color = e.NameScope.Find<ToggleButton>("PART_Color");
            _picker = e.NameScope.Find<ColorPickerBase>("PART_Picker");
            _shownColor = null;

            AttachParts();
            Refresh();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Subscribe(Ramp);
            Refresh();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Subscribe(null);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ActiveIndexProperty)
            {
                SelectActiveIndex();
                return;
            }

            if (change.Property == ActivePositionProperty)
            {
                MoveToActivePosition();
                return;
            }

            if (change.Property != RampProperty)
                return;

            if (VisualRoot is not null)
                Subscribe(Ramp);
            Refresh();
        }

        private void SelectActiveIndex()
        {
            if (_refreshing || Ramp is null)
                return;

            Ramp.Select((int)Math.Round(ActiveIndex));
        }

        private void MoveToActivePosition()
        {
            if (_refreshing || Ramp is null)
                return;

            Ramp.Move(Ramp.ActiveIndex, (float)ActivePosition);
        }

        private void Subscribe(RampEdit? ramp)
        {
            if (ReferenceEquals(_subscribed, ramp))
                return;

            if (_subscribed is not null)
                _subscribed.Changed -= Stops_Changed;
            _subscribed = ramp;
            if (_subscribed is not null)
                _subscribed.Changed += Stops_Changed;
        }

        private void Stops_Changed(object? sender, EventArgs e) => Refresh();

        private void AttachParts()
        {
            if (_add is not null)
                _add.Click += Add_Click;
            if (_remove is not null)
                _remove.Click += Remove_Click;
            if (_handles is not null)
                _handles.SizeChanged += Handles_SizeChanged;
            if (_picker is not null)
                _picker.PropertyChanged += Picker_PropertyChanged;
        }

        private void DetachParts()
        {
            if (_add is not null)
                _add.Click -= Add_Click;
            if (_remove is not null)
                _remove.Click -= Remove_Click;
            if (_handles is not null)
                _handles.SizeChanged -= Handles_SizeChanged;
            if (_picker is not null)
                _picker.PropertyChanged -= Picker_PropertyChanged;
        }

        private void Add_Click(object? sender, RoutedEventArgs e) => Ramp?.AddBetween();

        private void Remove_Click(object? sender, RoutedEventArgs e) => Ramp?.Remove();

        private void Handles_SizeChanged(object? sender, SizeChangedEventArgs e) => RebuildHandles();

        private void Picker_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_refreshing || Ramp is null || e.Property != ColorPickerBase.SelectedColorProperty)
                return;

            Ramp.SetColor(ValueText.Format(_picker!.SelectedColor));
        }

        // The bar, the fields, the color button and the handles show the stops.
        private void Refresh()
        {
            if (Ramp is null)
                return;

            _refreshing = true;
            try
            {
                if (_fill is not null)
                    BindingOperations.GetBindingExpressionBase(_fill, Border.BackgroundProperty)?.UpdateTarget();

                if (_index is not null)
                    _index.Maximum = Ramp.Stops.Count - 1;
                SetCurrentValue(ActiveIndexProperty, (double)Ramp.ActiveIndex);
                SetCurrentValue(ActivePositionProperty, (double)Ramp.Active.Position);
                ShowActiveColor();
            }
            finally
            {
                _refreshing = false;
            }

            RebuildHandles();
        }

        // The color button and the picker take the color of the active stop when it is another one: a move keeps them.
        private void ShowActiveColor()
        {
            if (Ramp is null || Ramp.Active.Color == _shownColor)
                return;

            _shownColor = Ramp.Active.Color;
            var color = Color.Parse(_shownColor);
            if (_color is not null)
                _color.Background = new SolidColorBrush(color);
            if (_picker is not null)
                _picker.SelectedColor = color;
        }

        private double HandleSize() => ThemeResource.Get(this, HandleSizeKey, 0d);

        // The tip of a handle is inside the lower edge of the bar, so the handle starts above the row by its tip.
        private double HandleTip() => ThemeResource.Get(this, HandleTipKey, 0d);

        // One handle per stop. The handles are made again only when the count changes; else each one takes its stop.
        private void RebuildHandles()
        {
            if (_handles is null || Ramp is null)
                return;

            if (_handles.Children.Count != Ramp.Stops.Count)
                MakeHandles(Ramp.Stops.Count);

            var size = HandleSize();
            var width = _handles.Bounds.Width;
            var top = -HandleTip();
            for (var i = 0; i < Ramp.Stops.Count; i++)
            {
                var handle = (ToggleButton)_handles.Children[i];
                var stop = Ramp.Stops[i];
                handle.IsChecked = i == Ramp.ActiveIndex;
                handle.Background = new SolidColorBrush(Color.Parse(stop.Color));
                Canvas.SetLeft(handle, stop.Position * (width - size));
                Canvas.SetTop(handle, top);
            }
        }

        private void MakeHandles(int count)
        {
            _handles!.Children.Clear();
            var theme = ThemeResource.Find<ControlTheme>(this, HandleThemeKey);
            for (var i = 0; i < count; i++)
            {
                var index = i;
                var handle = new ToggleButton { Theme = theme };
                handle.AddHandler(PointerPressedEvent, (_, e) => Handle_PointerPressed(index, e), RoutingStrategies.Tunnel);
                _handles.Children.Add(handle);
            }
        }

        // A press on a handle selects its stop and starts the drag of it.
        private void Handle_PointerPressed(int index, PointerPressedEventArgs e)
        {
            if (Ramp is null || _handles is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            Ramp.Select(index);
            Focus();
            _gesture?.CommitMode();
            _pressPosition = Ramp.Active.Position;
            _point = e.GetPosition(_handles);
            _gesture = DragGesture.Start(this, _handles, this, e);
            e.Handled = true;
        }

        // The handles get the pointer, because they are made again on each change. A stop at 0 has its handle at the left edge, at 1 at the right edge.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            if (Ramp is null || _handles is null)
                return;

            var size = HandleSize();
            var width = _handles.Bounds.Width - size;
            if (width <= 0)
                return;

            // The point stays on the track, so a drag back from far outside moves the stop at once.
            var moved = _point + delta;
            _point = new Point(Math.Clamp(moved.X, size / 2, size / 2 + width), moved.Y);
            var position = Math.Clamp((_point.X - size / 2) / width, 0, 1);
            Ramp.Move(Ramp.ActiveIndex, (float)position);
        }

        void IDragTarget.Click()
        {
        }

        void IDragTarget.Restore() => Ramp?.Move(Ramp.ActiveIndex, _pressPosition);

        // The cursor goes back on the center of the handle of the active stop.
        Point IDragTarget.CursorHome()
        {
            if (Ramp is null || _handles is null || Ramp.ActiveIndex >= _handles.Children.Count)
                return _point;

            var size = HandleSize();
            var handle = _handles.Children[Ramp.ActiveIndex];
            var left = Ramp.Active.Position * (_handles.Bounds.Width - size);
            return new Point(left + size / 2, Canvas.GetTop(handle) + handle.Bounds.Height / 2);
        }

        void IDragTarget.DragEnded() => _gesture = null;

        // A Delete key in a field of the editor is for the field.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || e.Key != Key.Delete || e.Source != this || Ramp is null)
                return;

            Ramp.Remove();
            e.Handled = true;
        }
    }
}
