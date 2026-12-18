// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Steps
{
    // Shows the values of the steps as bars in a graph, with the look of a slider for each bar.
    // The control draws the bands, the bars and the outline in Render, with Y up.
    public class EditorSteps : TemplatedControl, IValueText, IValuePresets, IDragPositionTarget
    {
        private const double Minimum = 0;
        private const double Maximum = 1;

        // The editor shows the actions on a bar. A drag shows its modifiers and the cancel.
        private static readonly IReadOnlyList<KeyHint> IdleHints = new[]
        {
            ValueKeyHints.Change,
            new KeyHint(ValueKeyHints.AltDrag, "paint") { Modifiers = KeyModifiers.Alt },
            new KeyHint(ValueKeyHints.Click, "select"),
            ValueKeyHints.Step,
            ValueKeyHints.Menu,
        };

        private static readonly IReadOnlyList<KeyHint> DragHints = new[] { ValueKeyHints.Fine, ValueKeyHints.Snap, ValueKeyHints.Cancel };

        private static readonly IReadOnlyList<KeyHint> PaintHints = new[] { ValueKeyHints.Cancel };

        private const string LineThicknessKey = "OutlineStrokeThickness";
        private const string FillBrushKey = "SliderFillBrush";
        private const string FillHoverBrushKey = "SliderFillHoverBrush";
        private const string FillPressedBrushKey = "SliderFillPressedBrush";
        private const string FillLitBrushKey = "TextMutedBrush";
        private const string ColumnHoverBrushKey = "SurfaceInputHoverBrush";
        private const string ColumnPressedBrushKey = "SurfaceInputPressedBrush";
        private const string MiddleLineBrushKey = "OutlineInputBrush";

        private StepsEdit? _subscribed;
        private int _hoveredIndex = -1;
        private int _pressedIndex = -1;
        private readonly DragRun _run = new();
        private DragGesture? _gesture;
        // The bar of the last press. It stays after the drag ends, for the click and the cancel.
        private int _dragIndex = -1;
        // The values at the press of the last paint. They stay after the paint ends, for the cancel. Null after a press without Alt.
        private float[]? _paintStart;
        // The column of the last position of a paint.
        private int _paintIndex = -1;

        static EditorSteps()
        {
            AffectsRender<EditorSteps>(StepsProperty, PlayheadProperty, IsBipolarProperty, BackgroundProperty, BorderBrushProperty,
                CornerRadiusProperty);
        }

        // The default steps are made per control, so two editors never share them.
        public EditorSteps()
        {
            SetCurrentValue(StepsProperty, new StepsEdit());
            ContextMenuGuard.Install(this);
            ValueMenu.FollowWithPresets(this, ResetCommandProperty, PresetsProperty);
            ShowKeyHints();
        }

        public static readonly StyledProperty<StepsEdit?> StepsProperty =
            AvaloniaProperty.Register<EditorSteps, StepsEdit?>(nameof(Steps), defaultBindingMode: BindingMode.TwoWay);
        public StepsEdit? Steps
        {
            get => GetValue(StepsProperty);
            set => SetValue(StepsProperty, value);
        }

        // The phase from 0 to 1 that lights the bar of its step. NaN or a negative value lights none.
        public static readonly StyledProperty<double> PlayheadProperty =
            AvaloniaProperty.Register<EditorSteps, double>(nameof(Playhead), double.NaN);
        public double Playhead
        {
            get => GetValue(PlayheadProperty);
            set => SetValue(PlayheadProperty, value);
        }

        // A bipolar graph shows the middle line, and each bar grows from it.
        public static readonly StyledProperty<bool> IsBipolarProperty =
            AvaloniaProperty.Register<EditorSteps, bool>(nameof(IsBipolar));
        public bool IsBipolar
        {
            get => GetValue(IsBipolarProperty);
            set => SetValue(IsBipolarProperty, value);
        }

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<EditorSteps, ICommand?>(nameof(ResetCommand));
        public ICommand? ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        // The preset patterns of the menu, after Reset, Copy and Paste.
        public static readonly StyledProperty<IReadOnlyList<StepPatternPreset>?> PresetsProperty =
            AvaloniaProperty.Register<EditorSteps, IReadOnlyList<StepPatternPreset>?>(nameof(Presets));
        public IReadOnlyList<StepPatternPreset>? Presets
        {
            get => GetValue(PresetsProperty);
            set => SetValue(PresetsProperty, value);
        }

        bool IValueText.CanCopyValueText() => Steps != null;

        string IValueText.CopyValueText()
        {
            if (Steps == null)
                return string.Empty;
            return StepsText.Format(Steps);
        }

        bool IValueText.CanPasteValueText(string? text) => StepsText.TryParse(text, out _);

        // A bound owner keeps its instance and sees the paste through Changed.
        void IValueText.PasteValueText(string? text)
        {
            if (!StepsText.TryParse(text, out var parsed))
                return;

            LoadValues(parsed);
        }

        IReadOnlyList<string> IValuePresets.PresetNames()
        {
            var presets = Presets;
            if (presets == null)
                return Array.Empty<string>();
            return presets.Select(preset => preset.Name).ToArray();
        }

        void IValuePresets.LoadPreset(int index)
        {
            var presets = Presets;
            if (presets == null || index < 0 || index >= presets.Count)
                return;

            LoadValues(presets[index].Values);
        }

        private void LoadValues(IReadOnlyList<float> values)
        {
            if (Steps == null)
                Steps = new StepsEdit();
            Steps.Load(values);
        }

        // The index of the column under the pointer, or -1.
        internal int HoveredIndex
        {
            get => _hoveredIndex;
            private set
            {
                if (_hoveredIndex == value)
                    return;
                _hoveredIndex = value;
                InvalidateVisual();
            }
        }

        // The index of the pressed bar, or -1.
        internal int PressedIndex
        {
            get => _pressedIndex;
            set
            {
                if (_pressedIndex == value)
                    return;
                _pressedIndex = value;
                InvalidateVisual();
            }
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Subscribe(Steps);
            InvalidateVisual();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Subscribe(null);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == StepsProperty && VisualRoot != null)
                Subscribe(Steps);
        }

        private void Subscribe(StepsEdit? steps)
        {
            if (ReferenceEquals(_subscribed, steps))
                return;

            if (_subscribed != null)
                _subscribed.Changed -= Steps_Changed;
            _subscribed = steps;
            if (_subscribed != null)
                _subscribed.Changed += Steps_Changed;
        }

        private void Steps_Changed(object? sender, EventArgs e) => InvalidateVisual();

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            HoveredIndex = ColumnAt(e.GetPosition(this).X);
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            HoveredIndex = -1;
        }

        private void ShowKeyHints()
        {
            if (_gesture != null && _paintStart != null)
            {
                KeyHintSource.SetHints(this, PaintHints);
                return;
            }

            if (_gesture != null)
            {
                KeyHintSource.SetHints(this, DragHints);
                return;
            }

            KeyHintSource.SetHints(this, IdleHints);
        }

        // A left press on a bar starts a drag of that bar only, as a slider: the value does not jump to the press.
        // With Alt, the press starts a paint: each bar under the pointer takes the height of the pointer.
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var steps = Steps;
            if (e.Handled || steps == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            var index = ColumnAt(e.GetPosition(this).X);
            if (index < 0)
                return;

            e.Handled = true;
            _gesture?.CommitMode();
            _dragIndex = index;
            PressedIndex = index;
            if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
                StartPaint(steps, index, e);
            else
                StartDrag(steps, index, e);
            ShowKeyHints();
        }

        private void StartDrag(StepsEdit steps, int index, PointerPressedEventArgs e)
        {
            _paintStart = null;
            _run.Begin(steps.Values[index]);
            _gesture = DragGesture.Start(this, this, this, e);
        }

        // The gesture starts before the first change, so the undo step holds the values of the press.
        private void StartPaint(StepsEdit steps, int index, PointerPressedEventArgs e)
        {
            _paintStart = steps.Values.ToArray();
            _paintIndex = index;
            _gesture = DragGesture.StartWithCursor(this, this, this, e);
            steps.SetValue(index, HeightAt(e.GetPosition(this).Y));
        }

        // Every bar from the last column to the column of the pointer takes the height of the pointer, so a fast move skips no bar.
        void IDragPositionTarget.DragTo(Point position, KeyModifiers modifiers)
        {
            var steps = Steps;
            var index = ColumnNearest(position.X);
            if (steps == null || index < 0)
                return;

            steps.SetValuesBetween(_paintIndex, index, HeightAt(position.Y));
            _paintIndex = index;
            PressedIndex = index;
        }

        // The value at a place along Y: 0 at the bottom of the graph and 1 at the top. NaN when the graph has no height.
        private float HeightAt(double y)
        {
            var box = GraphBox();
            if (box.Height <= 0)
                return float.NaN;
            return (float)((box.Bottom - y) / box.Height);
        }

        // A move up raises the value. The full height of the graph is the full range.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            var steps = Steps;
            var height = GraphBox().Height;
            if (steps == null || height <= 0)
                return;

            steps.SetValue(_dragIndex, (float)_run.MoveAlong(-delta.Y, height, Minimum, Maximum, modifiers));
        }

        void IDragTarget.Click() => Steps?.Select(_dragIndex);

        void IDragTarget.Restore()
        {
            var steps = Steps;
            if (steps == null)
                return;

            if (_paintStart != null)
            {
                steps.Load(_paintStart);
                return;
            }

            steps.SetValue(_dragIndex, (float)_run.Restore());
        }

        // After a drag the cursor goes on the top of the fill of the bar, inside the graph.
        Point IDragTarget.CursorHome()
        {
            var steps = Steps;
            var box = GraphBox();
            if (steps == null || _dragIndex < 0 || _dragIndex >= Count)
                return box.Center;

            var top = new Point(ColumnBox(_dragIndex).Center.X, box.Bottom - steps.Values[_dragIndex] * box.Height);
            return DragStepRules.InsideTheTrack(top, box);
        }

        void IDragTarget.DragEnded()
        {
            _gesture = null;
            PressedIndex = -1;
            ShowKeyHints();
        }

        // Ctrl and the wheel step the value of the bar under the pointer once per wheel event. A plain wheel goes on to the panel around.
        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            var steps = Steps;
            if (steps == null || !WheelStepRules.IsStepFor(this, e))
                return;

            var index = ColumnAt(e.GetPosition(this).X);
            if (index < 0)
                return;

            var step = WheelStepRules.SignedStep(e, (Maximum - Minimum) / WheelStepRules.WheelStepsPerRange);
            steps.SetValue(index, (float)Math.Clamp(steps.Values[index] + step, Minimum, Maximum));
            e.Handled = true;
        }

        // The graph takes the width it gets and the height of the Time axis of the curve editor, for every count of steps.
        protected override Size MeasureOverride(Size availableSize)
        {
            var aspect = CurveAxisStrategy.Of(CurveAxis.Time).Aspect(false);
            var width = availableSize.Width;
            if (double.IsInfinity(width))
                width = availableSize.Height / aspect;
            if (double.IsInfinity(width))
                width = 0;

            var size = new Size(width, width * aspect);
            base.MeasureOverride(size);
            return size;
        }

        private Rect GraphBox() => new Rect(Bounds.Size);

        private int Count => Steps?.Count ?? 0;

        // The index of the column at a place along X, or -1 outside the graph.
        internal int ColumnAt(double x)
        {
            if (x < 0 || x >= Bounds.Width)
                return -1;
            return ColumnNearest(x);
        }

        // The index of the column at a place along X. A place outside the graph gives the first or the last column, and -1 when there is no column.
        private int ColumnNearest(double x)
        {
            var width = Bounds.Width;
            if (Count <= 0 || width <= 0)
                return -1;
            return Math.Clamp((int)Math.Floor(x / width * Count), 0, Count - 1);
        }

        // The full height box of the step at the index.
        internal Rect ColumnBox(int index)
        {
            var box = GraphBox();
            var left = box.X + box.Width * index / Count;
            var right = box.X + box.Width * (index + 1) / Count;
            return new Rect(left, box.Top, right - left, box.Height);
        }

        // The box of the fill of the bar at the index: inside its column, from the bottom, or from the middle line when bipolar.
        internal Rect BarBox(int index)
        {
            var steps = Steps;
            if (steps == null)
                return default;

            var box = GraphBox();
            var column = ColumnBox(index);
            var inset = ThemeResource.Get(this, LineThicknessKey, 0d);
            var top = box.Bottom - steps.Values[index] * box.Height;
            var start = box.Bottom;
            if (IsBipolar)
                start = box.Center.Y;

            return new Rect(column.Left + inset, Math.Min(top, start), Math.Max(0, column.Width - 2 * inset), Math.Abs(start - top));
        }

        // The brush of the column at the index, or null when the column shows the graph.
        internal IBrush? ColumnBrush(int index)
        {
            if (index == PressedIndex)
                return ThemeResource.Find<IBrush>(this, ColumnPressedBrushKey);
            if (index == HoveredIndex)
                return ThemeResource.Find<IBrush>(this, ColumnHoverBrushKey);
            return null;
        }

        // The brush of the fill of the bar at the index. The bar of the current step is lighter.
        internal IBrush? BarBrush(int index)
        {
            if (index == LitIndex())
                return ThemeResource.Find<IBrush>(this, FillLitBrushKey);
            if (index == PressedIndex)
                return ThemeResource.Find<IBrush>(this, FillPressedBrushKey);
            if (index == HoveredIndex)
                return ThemeResource.Find<IBrush>(this, FillHoverBrushKey);
            return ThemeResource.Find<IBrush>(this, FillBrushKey);
        }

        private int LitIndex()
        {
            var steps = Steps;
            if (steps == null)
                return -1;
            return steps.PlayheadIndexAt(Playhead);
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var box = GraphBox();
            if (Steps == null || box.Width <= 0 || box.Height <= 0)
                return;

            var thickness = ThemeResource.Get(this, LineThicknessKey, 0d);
            context.DrawRectangle(Background, null, new RoundedRect(box, CornerRadius));
            GraphBands.DrawBands(this, context, box, TimeGrid.Steps(Count), 0, 0, thickness);
            DrawColumns(context, box);
            if (IsBipolar)
            {
                var middle = new Pen(ThemeResource.Find<IBrush>(this, MiddleLineBrushKey), thickness);
                context.DrawLine(middle, new Point(box.Left, box.Center.Y), new Point(box.Right, box.Center.Y));
            }
            DrawBars(context, box, thickness);
            context.DrawRectangle(null, new Pen(BorderBrush, thickness), new RoundedRect(box.Deflate(thickness / 2), CornerRadius));
        }

        private void DrawColumns(DrawingContext context, Rect box)
        {
            for (var index = 0; index < Count; index++)
            {
                var brush = ColumnBrush(index);
                if (brush == null)
                    continue;
                var column = ColumnBox(index);
                context.DrawRectangle(brush, null, new RoundedRect(column, CornersAt(index, column, box, 0)));
            }
        }

        private void DrawBars(DrawingContext context, Rect box, double thickness)
        {
            for (var index = 0; index < Count; index++)
            {
                var bar = BarBox(index);
                if (bar.Width <= 0 || bar.Height <= 0)
                    continue;
                context.DrawRectangle(BarBrush(index), null, new RoundedRect(bar, CornersAt(index, bar, box, thickness)));
            }
        }

        // A part at the first or the last column takes the round corner of the graph where it touches the top or the bottom.
        // The inset of the part makes its radius smaller by the same amount, so it follows the outline.
        private CornerRadius CornersAt(int index, Rect part, Rect box, double inset)
        {
            var isFirst = index == 0;
            var isLast = index == Count - 1;
            var touchesTop = part.Top <= box.Top;
            var touchesBottom = part.Bottom >= box.Bottom;
            var corners = CornerRadius;

            var topLeft = 0d;
            if (isFirst && touchesTop)
                topLeft = Math.Max(0, corners.TopLeft - inset);
            var topRight = 0d;
            if (isLast && touchesTop)
                topRight = Math.Max(0, corners.TopRight - inset);
            var bottomRight = 0d;
            if (isLast && touchesBottom)
                bottomRight = Math.Max(0, corners.BottomRight - inset);
            var bottomLeft = 0d;
            if (isFirst && touchesBottom)
                bottomLeft = Math.Max(0, corners.BottomLeft - inset);
            return new CornerRadius(topLeft, topRight, bottomRight, bottomLeft);
        }
    }
}
