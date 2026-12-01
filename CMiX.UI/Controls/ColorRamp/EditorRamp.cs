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
using Avalonia.Media;
using Avalonia.Styling;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.ColorRamp
{
    // Edits the color stops of a gradient: a bar with one handle per stop, the add and remove buttons,
    // the index and the position of the active stop, and its color.
    public class EditorRamp : TemplatedControl, IValueText, ICaptioned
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
        private Ramp? _subscribed;
        private DragRampStop? _drag;
        private bool _refreshing;
        private string? _shownColor;

        // The default stops are made per control, so two editors never share one.
        public EditorRamp()
        {
            SetCurrentValue(StopsProperty, Ramp.Default());
            ContextMenuGuard.Install(this);
            ValueMenu.Follow(this, ResetCommandProperty);
        }

        public static readonly StyledProperty<Ramp?> StopsProperty =
            AvaloniaProperty.Register<EditorRamp, Ramp?>(nameof(Stops), defaultBindingMode: BindingMode.TwoWay);
        public Ramp? Stops
        {
            get => GetValue(StopsProperty);
            set => SetValue(StopsProperty, value);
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

        bool IValueText.CanCopyValueText() => Stops != null;

        string IValueText.CopyValueText() => Stops == null ? string.Empty : RampText.Format(Stops);

        bool IValueText.CanPasteValueText(string? text) => RampText.TryParse(text, out _);

        void IValueText.PasteValueText(string? text)
        {
            if (!RampText.TryParse(text, out var parsed))
                return;

            // A bound owner keeps its instance and sees the paste through Changed. The last stop is active.
            if (Stops == null)
                Stops = Ramp.Default();
            Stops.Load(parsed);
            Stops.Select(parsed.Count - 1);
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
            Subscribe(Stops);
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

            if (change.Property != StopsProperty)
                return;

            if (VisualRoot != null)
                Subscribe(Stops);
            Refresh();
        }

        private void SelectActiveIndex()
        {
            if (_refreshing || Stops == null)
                return;

            Stops.Select((int)Math.Round(ActiveIndex));
        }

        private void MoveToActivePosition()
        {
            if (_refreshing || Stops == null)
                return;

            Stops.Move(Stops.ActiveIndex, (float)ActivePosition);
        }

        private void Subscribe(Ramp? stops)
        {
            if (ReferenceEquals(_subscribed, stops))
                return;

            if (_subscribed != null)
                _subscribed.Changed -= Stops_Changed;
            _subscribed = stops;
            if (_subscribed != null)
                _subscribed.Changed += Stops_Changed;
        }

        private void Stops_Changed(object? sender, EventArgs e) => Refresh();

        private void AttachParts()
        {
            if (_add != null)
                _add.Click += Add_Click;
            if (_remove != null)
                _remove.Click += Remove_Click;
            if (_handles != null)
            {
                _handles.SizeChanged += Handles_SizeChanged;
                _handles.PointerMoved += Handles_PointerMoved;
                _handles.PointerReleased += Handles_PointerReleased;
                _handles.PointerCaptureLost += Handles_PointerCaptureLost;
            }
            if (_picker != null)
                _picker.PropertyChanged += Picker_PropertyChanged;
        }

        private void DetachParts()
        {
            if (_add != null)
                _add.Click -= Add_Click;
            if (_remove != null)
                _remove.Click -= Remove_Click;
            if (_handles != null)
            {
                _handles.SizeChanged -= Handles_SizeChanged;
                _handles.PointerMoved -= Handles_PointerMoved;
                _handles.PointerReleased -= Handles_PointerReleased;
                _handles.PointerCaptureLost -= Handles_PointerCaptureLost;
            }
            if (_picker != null)
                _picker.PropertyChanged -= Picker_PropertyChanged;
        }

        private void Add_Click(object? sender, RoutedEventArgs e) => Stops?.AddBetween();

        private void Remove_Click(object? sender, RoutedEventArgs e) => Stops?.Remove();

        private void Handles_SizeChanged(object? sender, SizeChangedEventArgs e) => RebuildHandles();

        private void Handles_PointerMoved(object? sender, PointerEventArgs e) => _drag?.Follow(e);

        private void Handles_PointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            EndDrag();
            e.Pointer.Capture(null);
        }

        private void Handles_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => EndDrag();

        private void EndDrag()
        {
            _drag?.CommitMode();
            _drag = null;
        }

        private void Picker_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_refreshing || Stops == null || e.Property != ColorPickerBase.SelectedColorProperty)
                return;

            Stops.SetColor(ValueText.Format(_picker!.SelectedColor));
        }

        // The bar, the fields, the color button and the handles show the stops.
        private void Refresh()
        {
            if (Stops == null)
                return;

            _refreshing = true;
            try
            {
                if (_fill != null)
                    BindingOperations.GetBindingExpressionBase(_fill, Border.BackgroundProperty)?.UpdateTarget();

                if (_index != null)
                    _index.Maximum = Stops.Stops.Count - 1;
                SetCurrentValue(ActiveIndexProperty, (double)Stops.ActiveIndex);
                SetCurrentValue(ActivePositionProperty, (double)Stops.Active.Position);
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
            if (Stops == null || Stops.Active.Color == _shownColor)
                return;

            _shownColor = Stops.Active.Color;
            var color = Color.Parse(_shownColor);
            if (_color != null)
                _color.Background = new SolidColorBrush(color);
            if (_picker != null)
                _picker.SelectedColor = color;
        }

        private double HandleSize() => ThemeResource.Get(this, HandleSizeKey, 0d);

        // The tip of a handle is inside the lower edge of the bar, so the handle starts above the row by its tip.
        private double HandleTip() => ThemeResource.Get(this, HandleTipKey, 0d);

        // One handle per stop. The handles are made again only when the count changes; else each one takes its stop.
        private void RebuildHandles()
        {
            if (_handles == null || Stops == null)
                return;

            if (_handles.Children.Count != Stops.Stops.Count)
                MakeHandles(Stops.Stops.Count);

            var size = HandleSize();
            var width = _handles.Bounds.Width;
            var top = -HandleTip();
            for (var i = 0; i < Stops.Stops.Count; i++)
            {
                var handle = (ToggleButton)_handles.Children[i];
                var stop = Stops.Stops[i];
                handle.IsChecked = i == Stops.ActiveIndex;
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
            if (Stops == null || _handles == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            Stops.Select(index);
            Focus();
            EndDrag();
            _drag = DragRampStop.Start(this, Stops, _handles, HandleSize(), e);
            e.Handled = true;
        }

        // A Delete key in a field of the editor is for the field.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || e.Key != Key.Delete || e.Source != this || Stops == null)
                return;

            Stops.Remove();
            e.Handled = true;
        }
    }
}
