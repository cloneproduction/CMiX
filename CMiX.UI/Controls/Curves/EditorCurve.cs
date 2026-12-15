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
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Curves
{
    // Edits the points of a curve in a graph. A press on empty space adds a point, a press on a point selects it,
    // and a drag moves the selection. The control draws the graph, the curve and the points in Render, with Y up.
    public class EditorCurve : TemplatedControl, IValueText, IValuePresets, ICaptioned, IDragTarget
    {
        private const float SmallStep = 0.01f;
        private const float BigStep = 0.05f;
        private const int BigStepColumns = 4;
        private static readonly int[] GridSteps = { 4, 8, 16 };

        private const string PointSizeKey = "IndicatorSize";
        private const string ReachSizeKey = "ControlHeightXS";
        private const string LineThicknessKey = "OutlineStrokeThickness";
        private const string GridBrushKey = "SeparatorBrush";
        private const string DiagonalBrushKey = "OutlineWidgetBrush";
        private const double ValueAspect = 1;
        private const double TimeAspect = 0.5;

        private CurveEdit? _subscribed;
        private DragGesture? _gesture;
        private global::Avalonia.Vector _dragged;
        private int _pressedIndex = -1;

        // The points and the selection after the press, for a cancel.
        private CurvePoint[] _pressPoints = Array.Empty<CurvePoint>();
        private int[] _pressSelection = Array.Empty<int>();

        static EditorCurve()
        {
            AffectsMeasure<EditorCurve>(AxisProperty);
            AffectsRender<EditorCurve>(AxisProperty, CurveBrushProperty, BackgroundProperty, BorderBrushProperty, CornerRadiusProperty);
        }

        // The default curve is made per control, so two editors never share one.
        public EditorCurve()
        {
            SetCurrentValue(CurveProperty, CurveEdit.Identity());
            ContextMenuGuard.Install(this);
            ValueMenu.FollowWithPresets(this, ResetCommandProperty, PresetsProperty);
        }

        public static readonly StyledProperty<CurveEdit?> CurveProperty =
            AvaloniaProperty.Register<EditorCurve, CurveEdit?>(nameof(Curve), defaultBindingMode: BindingMode.TwoWay);
        public CurveEdit? Curve
        {
            get => GetValue(CurveProperty);
            set => SetValue(CurveProperty, value);
        }

        public static readonly StyledProperty<CurveAxis> AxisProperty =
            AvaloniaProperty.Register<EditorCurve, CurveAxis>(nameof(Axis));
        public CurveAxis Axis
        {
            get => GetValue(AxisProperty);
            set => SetValue(AxisProperty, value);
        }

        // The brush of the curve and of the points.
        public static readonly StyledProperty<IBrush?> CurveBrushProperty =
            AvaloniaProperty.Register<EditorCurve, IBrush?>(nameof(CurveBrush));
        public IBrush? CurveBrush
        {
            get => GetValue(CurveBrushProperty);
            set => SetValue(CurveBrushProperty, value);
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<EditorCurve, string>(nameof(Caption), string.Empty);
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<EditorCurve, ICommand?>(nameof(ResetCommand));
        public ICommand? ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        // The preset curves of the menu, after Reset, Copy and Paste.
        public static readonly StyledProperty<IReadOnlyList<CurvePreset>?> PresetsProperty =
            AvaloniaProperty.Register<EditorCurve, IReadOnlyList<CurvePreset>?>(nameof(Presets));
        public IReadOnlyList<CurvePreset>? Presets
        {
            get => GetValue(PresetsProperty);
            set => SetValue(PresetsProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> RemoveGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(RemoveGesture), CurveGestureDefaults.Remove);
        public KeyGesture? RemoveGesture
        {
            get => GetValue(RemoveGestureProperty);
            set => SetValue(RemoveGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> NudgeLeftGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(NudgeLeftGesture), CurveGestureDefaults.NudgeLeft);
        public KeyGesture? NudgeLeftGesture
        {
            get => GetValue(NudgeLeftGestureProperty);
            set => SetValue(NudgeLeftGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> NudgeRightGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(NudgeRightGesture), CurveGestureDefaults.NudgeRight);
        public KeyGesture? NudgeRightGesture
        {
            get => GetValue(NudgeRightGestureProperty);
            set => SetValue(NudgeRightGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> NudgeUpGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(NudgeUpGesture), CurveGestureDefaults.NudgeUp);
        public KeyGesture? NudgeUpGesture
        {
            get => GetValue(NudgeUpGestureProperty);
            set => SetValue(NudgeUpGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> NudgeDownGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(NudgeDownGesture), CurveGestureDefaults.NudgeDown);
        public KeyGesture? NudgeDownGesture
        {
            get => GetValue(NudgeDownGestureProperty);
            set => SetValue(NudgeDownGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> CopyGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(CopyGesture), CurveGestureDefaults.Copy);
        public KeyGesture? CopyGesture
        {
            get => GetValue(CopyGestureProperty);
            set => SetValue(CopyGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> PasteGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(PasteGesture), CurveGestureDefaults.Paste);
        public KeyGesture? PasteGesture
        {
            get => GetValue(PasteGestureProperty);
            set => SetValue(PasteGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> GridFinerGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(GridFinerGesture), CurveGestureDefaults.GridFiner);
        public KeyGesture? GridFinerGesture
        {
            get => GetValue(GridFinerGestureProperty);
            set => SetValue(GridFinerGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> GridCoarserGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(GridCoarserGesture), CurveGestureDefaults.GridCoarser);
        public KeyGesture? GridCoarserGesture
        {
            get => GetValue(GridCoarserGestureProperty);
            set => SetValue(GridCoarserGestureProperty, value);
        }

        public static readonly StyledProperty<KeyGesture?> SnapGestureProperty =
            AvaloniaProperty.Register<EditorCurve, KeyGesture?>(nameof(SnapGesture), CurveGestureDefaults.Snap);
        public KeyGesture? SnapGesture
        {
            get => GetValue(SnapGestureProperty);
            set => SetValue(SnapGestureProperty, value);
        }

        bool IValueText.CanCopyValueText() => Curve != null;

        string IValueText.CopyValueText()
        {
            if (Curve == null)
                return string.Empty;
            return CurveText.Format(Curve);
        }

        bool IValueText.CanPasteValueText(string? text) => CurveText.TryParse(text, out _);

        // A bound owner keeps its instance and sees the paste through Changed.
        void IValueText.PasteValueText(string? text)
        {
            if (!CurveText.TryParse(text, out var parsed))
                return;

            LoadPoints(parsed);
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

            LoadPoints(presets[index].Points);
        }

        private void LoadPoints(IReadOnlyList<CurvePoint> points)
        {
            if (Curve == null)
                Curve = CurveEdit.Identity();
            Curve.Load(points);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Subscribe(Curve);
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
            if (change.Property != CurveProperty)
                return;

            if (VisualRoot != null)
                Subscribe(Curve);
            InvalidateVisual();
        }

        private void Subscribe(CurveEdit? curve)
        {
            if (ReferenceEquals(_subscribed, curve))
                return;

            if (_subscribed != null)
                _subscribed.Changed -= Curve_Changed;
            _subscribed = curve;
            if (_subscribed != null)
                _subscribed.Changed += Curve_Changed;
        }

        private void Curve_Changed(object? sender, EventArgs e) => InvalidateVisual();

        // The graph takes the width it gets and the height of its aspect.
        protected override Size MeasureOverride(Size availableSize)
        {
            var aspect = Aspect();
            var width = availableSize.Width;
            if (double.IsInfinity(width))
                width = availableSize.Height / aspect;
            if (double.IsInfinity(width))
                width = 0;

            var size = new Size(width, width * aspect);
            base.MeasureOverride(size);
            return size;
        }

        private double Aspect()
        {
            if (Axis == CurveAxis.Time)
                return TimeAspect;
            return ValueAspect;
        }

        private Rect GraphBox() => new Rect(Bounds.Size);

        // X goes right and Y goes up, from 0 to 1 over the box.
        private static Point ToPlace(Rect box, float x, float y) =>
            new Point(box.X + x * box.Width, box.Bottom - y * box.Height);

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var curve = Curve;
            var box = GraphBox();
            if (curve == null || box.Width <= 0 || box.Height <= 0)
                return;

            var thickness = ThemeResource.Get(this, LineThicknessKey, 0d);
            context.DrawRectangle(Background, null, new RoundedRect(box, CornerRadius));
            DrawGrid(context, curve, box, thickness);
            if (Axis == CurveAxis.Value)
                DrawDiagonal(context, box, thickness);
            DrawCurve(context, curve, box, thickness);
            DrawPoints(context, curve, box, thickness);
            context.DrawRectangle(null, new Pen(BorderBrush, thickness), new RoundedRect(box.Deflate(thickness / 2), CornerRadius));
        }

        private void DrawGrid(DrawingContext context, CurveEdit curve, Rect box, double thickness)
        {
            var pen = new Pen(ThemeResource.Find<IBrush>(this, GridBrushKey), thickness);
            for (var i = 1; i < curve.GridColumns; i++)
            {
                var x = box.X + box.Width * i / curve.GridColumns;
                context.DrawLine(pen, new Point(x, box.Top), new Point(x, box.Bottom));
            }

            for (var i = 1; i < curve.GridRows; i++)
            {
                var y = box.Y + box.Height * i / curve.GridRows;
                context.DrawLine(pen, new Point(box.Left, y), new Point(box.Right, y));
            }
        }

        private void DrawDiagonal(DrawingContext context, Rect box, double thickness)
        {
            var pen = new Pen(ThemeResource.Find<IBrush>(this, DiagonalBrushKey), thickness, DashStyle.Dash);
            context.DrawLine(pen, box.BottomLeft, box.TopRight);
        }

        // One sample for each pixel of the width.
        private void DrawCurve(DrawingContext context, CurveEdit curve, Rect box, double thickness)
        {
            var count = Math.Max(2, (int)Math.Ceiling(box.Width) + 1);
            var geometry = new StreamGeometry();
            using (var figure = geometry.Open())
            {
                figure.BeginFigure(ToPlace(box, 0f, ValueAt(curve.Points, 0f)), false);
                for (var i = 1; i < count; i++)
                {
                    var x = (float)i / (count - 1);
                    figure.LineTo(ToPlace(box, x, ValueAt(curve.Points, x)));
                }

                figure.EndFigure(false);
            }

            context.DrawGeometry(null, new Pen(CurveBrush, thickness), geometry);
        }

        private float ValueAt(IReadOnlyList<CurvePoint> points, float x)
        {
            if (Axis == CurveAxis.Time)
                return CurveEditMath.TimeAt(points, x);
            return CurveEditMath.ToneAt(points, x);
        }

        // A selected point is filled with the brush of the curve. Another point is filled with the background.
        private void DrawPoints(DrawingContext context, CurveEdit curve, Rect box, double thickness)
        {
            var half = ThemeResource.Get(this, PointSizeKey, 0d) / 2;
            var pen = new Pen(CurveBrush, thickness);
            for (var i = 0; i < curve.Points.Count; i++)
            {
                var point = curve.Points[i];
                var fill = Background;
                if (curve.Selection.Contains(i))
                    fill = CurveBrush;
                DrawPoint(context, point.Shape, ToPlace(box, point.X, point.Y), half, fill, pen);
            }
        }

        // Smooth is a circle, Corner a diamond and Hold a square.
        private static void DrawPoint(DrawingContext context, CurvePointShape shape, Point center, double half, IBrush? fill, IPen pen)
        {
            if (shape == CurvePointShape.Corner)
            {
                context.DrawGeometry(fill, pen, Diamond(center, half * Math.Sqrt(2)));
                return;
            }

            if (shape == CurvePointShape.Hold)
            {
                context.DrawRectangle(fill, pen, new Rect(center.X - half, center.Y - half, half * 2, half * 2));
                return;
            }

            context.DrawEllipse(fill, pen, center, half, half);
        }

        private static StreamGeometry Diamond(Point center, double reach)
        {
            var geometry = new StreamGeometry();
            using (var figure = geometry.Open())
            {
                figure.BeginFigure(new Point(center.X, center.Y - reach), true);
                figure.LineTo(new Point(center.X + reach, center.Y));
                figure.LineTo(new Point(center.X, center.Y + reach));
                figure.LineTo(new Point(center.X - reach, center.Y));
                figure.EndFigure(true);
            }

            return geometry;
        }

        // The index of the point nearest to the place, inside half of ControlHeightXS, or -1.
        private int PointAt(CurveEdit curve, Point place)
        {
            var box = GraphBox();
            var nearest = ThemeResource.Get(this, ReachSizeKey, 0d) / 2;
            var found = -1;
            for (var i = 0; i < curve.Points.Count; i++)
            {
                var point = ToPlace(box, curve.Points[i].X, curve.Points[i].Y);
                var dx = point.X - place.X;
                var dy = point.Y - place.Y;
                var distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > nearest)
                    continue;

                nearest = distance;
                found = i;
            }

            return found;
        }

        // A press on empty space adds a point. A press on a point selects it, and Shift adds it to the selection with no drag.
        // A drag follows the press and moves the selection.
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var curve = Curve;
            var box = GraphBox();
            if (e.Handled || curve == null || box.Width <= 0 || box.Height <= 0 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            Focus();
            e.Handled = true;
            var place = e.GetPosition(this);
            var index = PointAt(curve, place);
            if (index >= 0 && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                curve.SelectAlso(index);
                return;
            }

            if (index < 0)
            {
                var x = (place.X - box.X) / box.Width;
                var y = (box.Bottom - place.Y) / box.Height;
                index = curve.Add((float)x, (float)y);
            }
            else if (!curve.Selection.Contains(index))
            {
                curve.Select(index);
            }

            if (index < 0)
                return;

            StartDrag(curve, index, e);
        }

        private void StartDrag(CurveEdit curve, int index, PointerPressedEventArgs e)
        {
            _gesture?.CommitMode();
            _pressedIndex = index;
            _pressPoints = curve.Points.ToArray();
            _pressSelection = curve.Selection.ToArray();
            _dragged = default;
            curve.BeginMove();
            _gesture = DragGesture.Start(this, this, this, e);
        }

        // The selection moves by the whole drag from the press. Shift moves it off the grid.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            var curve = Curve;
            var box = GraphBox();
            if (curve == null || box.Width <= 0 || box.Height <= 0)
                return;

            _dragged += delta;
            var dx = (float)(_dragged.X / box.Width);
            var dy = (float)(-_dragged.Y / box.Height);
            if (modifiers.HasFlag(KeyModifiers.Shift))
            {
                curve.MoveSelectionFreeBy(dx, dy);
                return;
            }

            curve.MoveSelectionBy(dx, dy);
        }

        // A click on a point of a selection selects only that point.
        void IDragTarget.Click() => Curve?.Select(_pressedIndex);

        void IDragTarget.Restore()
        {
            var curve = Curve;
            if (curve == null || _pressPoints.Length == 0)
                return;

            curve.Load(_pressPoints);
            foreach (var index in _pressSelection)
                curve.SelectAlso(index);
        }

        // The cursor goes back on the pressed point.
        Point IDragTarget.CursorHome()
        {
            var curve = Curve;
            var box = GraphBox();
            if (curve == null || _pressedIndex < 0 || _pressedIndex >= curve.Points.Count)
                return box.Center;

            var point = curve.Points[_pressedIndex];
            return ToPlace(box, point.X, point.Y);
        }

        void IDragTarget.DragEnded()
        {
            _gesture = null;
            Curve?.EndMove();
        }

        // A key in a part of the editor is for the part.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var curve = Curve;
            if (e.Handled || e.Source != this || curve == null)
                return;

            e.Handled = HandleKey(curve, e);
        }

        private bool HandleKey(CurveEdit curve, KeyEventArgs e)
        {
            if (Matches(RemoveGesture, e))
            {
                curve.RemoveSelection();
                return true;
            }

            if (MatchesWithoutShift(NudgeLeftGesture, e))
            {
                curve.Nudge(-StepX(curve, e), 0f);
                return true;
            }

            if (MatchesWithoutShift(NudgeRightGesture, e))
            {
                curve.Nudge(StepX(curve, e), 0f);
                return true;
            }

            if (MatchesWithoutShift(NudgeUpGesture, e))
            {
                curve.Nudge(0f, StepY(e));
                return true;
            }

            if (MatchesWithoutShift(NudgeDownGesture, e))
            {
                curve.Nudge(0f, -StepY(e));
                return true;
            }

            if (Matches(CopyGesture, e))
            {
                _ = ValueMenu.CopyAsync(this, this);
                return true;
            }

            if (Matches(PasteGesture, e))
            {
                _ = ValueMenu.PasteAsync(this, this);
                return true;
            }

            if (Matches(SnapGesture, e))
            {
                curve.IsSnapping = !curve.IsSnapping;
                return true;
            }

            // The grid of the Time axis follows the beats of step 2.4, so only the Value axis changes its grid here.
            if (Axis != CurveAxis.Value)
                return false;

            if (Matches(GridFinerGesture, e))
            {
                SetGrid(curve, GridSteps.FirstOrDefault(step => step > curve.GridColumns, curve.GridColumns));
                return true;
            }

            if (Matches(GridCoarserGesture, e))
            {
                SetGrid(curve, GridSteps.LastOrDefault(step => step < curve.GridColumns, curve.GridColumns));
                return true;
            }

            return false;
        }

        private static bool Matches(KeyGesture? gesture, KeyEventArgs e) => gesture != null && gesture.Matches(e);

        // KeyGesture.Matches compares the modifiers exactly. A nudge leaves Shift out, because Shift gives the big step.
        private static bool MatchesWithoutShift(KeyGesture? gesture, KeyEventArgs e)
        {
            if (gesture == null || gesture.Key != e.Key)
                return false;

            return (gesture.KeyModifiers & ~KeyModifiers.Shift) == (e.KeyModifiers & ~KeyModifiers.Shift);
        }

        private static bool IsBigStep(KeyEventArgs e) => e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        // In the Time axis X moves by one grid column, or by BigStepColumns with Shift.
        private float StepX(CurveEdit curve, KeyEventArgs e)
        {
            if (Axis == CurveAxis.Time)
            {
                var columns = 1;
                if (IsBigStep(e))
                    columns = BigStepColumns;
                return (float)columns / curve.GridColumns;
            }

            return StepY(e);
        }

        private static float StepY(KeyEventArgs e)
        {
            if (IsBigStep(e))
                return BigStep;
            return SmallStep;
        }

        // The Value axis keeps its grid square.
        private void SetGrid(CurveEdit curve, int cells)
        {
            curve.GridColumns = cells;
            curve.GridRows = cells;
            InvalidateVisual();
        }
    }
}
