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
    // In the Time axis an Alt press on a segment bends it, and a stamp tool stamps each grid cell that the drag enters.
    public class EditorCurve : TemplatedControl, IValueText, IValuePresets, ICaptioned, IDragTarget
    {
        private const float SmallStep = 0.01f;
        private const float BigStep = 0.05f;
        private const int BigStepColumns = 4;
        private static readonly int[] GridSteps = { 4, 8, 16 };
        private static readonly int[] CellsPerBeatSteps = { 1, 2, 3, 4, 6, 8 };
        private const int DefaultBeats = 4;
        private const int DefaultCellsPerBeat = 4;
        private const int BeatsPerBar = 4;
        private const int TimeRows = 4;

        // A drag over the height of the graph changes the bend by this amount.
        private const float BendPerHeight = 2f;

        private const string PointSizeKey = "IndicatorSize";
        private const string ReachSizeKey = "ControlHeightXS";
        private const string LineThicknessKey = "OutlineStrokeThickness";
        private const string GridBrushKey = "SeparatorBrush";
        private const string DiagonalBrushKey = "OutlineWidgetBrush";
        private const string BarLineBrushKey = "SeparatorBrush";
        private const string BeatLineBrushKey = "OutlineInputBrush";
        private const string CellLineBrushKey = "OutlinePanelBrush";
        private const string GhostBrushKey = "OutlineHoverBrush";
        private const string PlayheadBrushKey = "OutlineActiveBrush";
        private const string PlayheadDotBrushKey = "ActiveForegroundBrush";
        private const double ValueAspect = 1;
        private const double TimeAspect = 0.5;

        private CurveEdit? _subscribed;
        private DragGesture? _gesture;
        private DragKind _dragKind;
        private global::Avalonia.Vector _dragged;
        private Point _pressPlace;
        private int _pressedIndex = -1;
        private float _pressBend;
        private CurveStamp _stamp;
        private int _stampedColumn;

        // The points and the selection at the press, for a cancel.
        private CurvePoint[] _pressPoints = Array.Empty<CurvePoint>();
        private int[] _pressSelection = Array.Empty<int>();

        private enum DragKind
        {
            Move,
            Bend,
            Stamp,
        }

        static EditorCurve()
        {
            AffectsMeasure<EditorCurve>(AxisProperty);
            AffectsRender<EditorCurve>(AxisProperty, CurveBrushProperty, BackgroundProperty, BorderBrushProperty, CornerRadiusProperty,
                BeatsProperty, CellsPerBeatProperty, PlayheadProperty, GhostsProperty);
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

        // The number of beats of the Time axis, one at least.
        public static readonly StyledProperty<int> BeatsProperty =
            AvaloniaProperty.Register<EditorCurve, int>(nameof(Beats), DefaultBeats, coerce: (_, value) => Math.Max(1, value));
        public int Beats
        {
            get => GetValue(BeatsProperty);
            set => SetValue(BeatsProperty, value);
        }

        // The number of grid cells in one beat of the Time axis, one at least.
        public static readonly StyledProperty<int> CellsPerBeatProperty =
            AvaloniaProperty.Register<EditorCurve, int>(nameof(CellsPerBeat), DefaultCellsPerBeat, coerce: (_, value) => Math.Max(1, value));
        public int CellsPerBeat
        {
            get => GetValue(CellsPerBeatProperty);
            set => SetValue(CellsPerBeatProperty, value);
        }

        public static readonly StyledProperty<CurveTool> ToolProperty =
            AvaloniaProperty.Register<EditorCurve, CurveTool>(nameof(Tool));
        public CurveTool Tool
        {
            get => GetValue(ToolProperty);
            set => SetValue(ToolProperty, value);
        }

        // The phase from 0 to 1 that the Time axis marks with a line and a dot on the curve. NaN or a negative value shows none.
        public static readonly StyledProperty<double> PlayheadProperty =
            AvaloniaProperty.Register<EditorCurve, double>(nameof(Playhead), double.NaN);
        public double Playhead
        {
            get => GetValue(PlayheadProperty);
            set => SetValue(PlayheadProperty, value);
        }

        // The points of other curves, drawn faint under the curve. They have no points to press.
        public static readonly StyledProperty<IReadOnlyList<IReadOnlyList<CurvePoint>>?> GhostsProperty =
            AvaloniaProperty.Register<EditorCurve, IReadOnlyList<IReadOnlyList<CurvePoint>>?>(nameof(Ghosts));
        public IReadOnlyList<IReadOnlyList<CurvePoint>>? Ghosts
        {
            get => GetValue(GhostsProperty);
            set => SetValue(GhostsProperty, value);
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
            if (change.Property == AxisProperty || change.Property == BeatsProperty || change.Property == CellsPerBeatProperty)
            {
                ApplyTimeGrid();
                return;
            }

            if (change.Property != CurveProperty)
                return;

            if (VisualRoot != null)
                Subscribe(Curve);
            ApplyTimeGrid();
            InvalidateVisual();
        }

        // In the Time axis the grid has one column for each cell of each beat.
        private void ApplyTimeGrid()
        {
            var curve = Curve;
            if (curve == null || Axis != CurveAxis.Time)
                return;

            curve.GridColumns = Beats * CellsPerBeat;
            curve.GridRows = TimeRows;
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
            if (Axis == CurveAxis.Time)
            {
                DrawBeatGrid(context, curve, box, thickness);
            }
            else
            {
                DrawGrid(context, curve, box, thickness);
                DrawDiagonal(context, box, thickness);
            }

            DrawGhosts(context, box, thickness);
            DrawCurve(context, curve.Points, box, new Pen(CurveBrush, thickness));
            DrawPoints(context, curve, box, thickness);
            DrawPlayhead(context, box, thickness);
            context.DrawRectangle(null, new Pen(BorderBrush, thickness), new RoundedRect(box.Deflate(thickness / 2), CornerRadius));
        }

        // A bar line every BeatsPerBar beats is the strongest, a beat line is middle and a cell line is faint.
        private void DrawBeatGrid(DrawingContext context, CurveEdit curve, Rect box, double thickness)
        {
            var cellPen = new Pen(ThemeResource.Find<IBrush>(this, CellLineBrushKey), thickness);
            var beatPen = new Pen(ThemeResource.Find<IBrush>(this, BeatLineBrushKey), thickness);
            var barPen = new Pen(ThemeResource.Find<IBrush>(this, BarLineBrushKey), thickness);
            var cellsPerBeat = CellsPerBeat;
            for (var i = 1; i < curve.GridColumns; i++)
            {
                var x = box.X + box.Width * i / curve.GridColumns;
                context.DrawLine(ColumnPen(i, cellsPerBeat, cellPen, beatPen, barPen), new Point(x, box.Top), new Point(x, box.Bottom));
            }

            for (var i = 1; i < curve.GridRows; i++)
            {
                var y = box.Y + box.Height * i / curve.GridRows;
                context.DrawLine(cellPen, new Point(box.Left, y), new Point(box.Right, y));
            }
        }

        private static IPen ColumnPen(int column, int cellsPerBeat, IPen cellPen, IPen beatPen, IPen barPen)
        {
            if (column % (cellsPerBeat * BeatsPerBar) == 0)
                return barPen;
            if (column % cellsPerBeat == 0)
                return beatPen;
            return cellPen;
        }

        private void DrawGhosts(DrawingContext context, Rect box, double thickness)
        {
            var ghosts = Ghosts;
            if (ghosts == null)
                return;

            var pen = new Pen(ThemeResource.Find<IBrush>(this, GhostBrushKey), thickness);
            foreach (var ghost in ghosts)
            {
                if (ghost != null && ghost.Count >= CurveEdit.MinimumCount)
                    DrawCurve(context, ghost, box, pen);
            }
        }

        private void DrawPlayhead(DrawingContext context, Rect box, double thickness)
        {
            var place = PlayheadPlace();
            if (place == null)
                return;

            var at = place.Value;
            var half = ThemeResource.Get(this, PointSizeKey, 0d) / 2;
            context.DrawLine(new Pen(ThemeResource.Find<IBrush>(this, PlayheadBrushKey), thickness), new Point(at.X, box.Top), new Point(at.X, box.Bottom));
            context.DrawEllipse(ThemeResource.Find<IBrush>(this, PlayheadDotBrushKey), null, at, half, half);
        }

        // The place of the dot of the playhead on the curve, or null when the graph shows no playhead.
        internal Point? PlayheadPlace()
        {
            var curve = Curve;
            var box = GraphBox();
            var phase = Playhead;
            if (curve == null || Axis != CurveAxis.Time || double.IsNaN(phase) || phase < 0)
                return null;

            var x = (float)Math.Min(phase, 1d);
            return ToPlace(box, x, CurveEditMath.TimeAt(curve.Points, x));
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
        private void DrawCurve(DrawingContext context, IReadOnlyList<CurvePoint> points, Rect box, IPen pen)
        {
            var count = Math.Max(2, (int)Math.Ceiling(box.Width) + 1);
            var geometry = new StreamGeometry();
            using (var figure = geometry.Open())
            {
                figure.BeginFigure(ToPlace(box, 0f, ValueAt(points, 0f)), false);
                for (var i = 1; i < count; i++)
                {
                    var x = (float)i / (count - 1);
                    figure.LineTo(ToPlace(box, x, ValueAt(points, x)));
                }

                figure.EndFigure(false);
            }

            context.DrawGeometry(null, pen, geometry);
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
            if (Axis == CurveAxis.Time && Tool != CurveTool.Point)
            {
                StartStamp(curve, place, e);
                return;
            }

            var index = PointAt(curve, place);
            if (index >= 0 && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                curve.SelectAlso(index);
                return;
            }

            if (index < 0 && Axis == CurveAxis.Time && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
            {
                StartBend(curve, place, e);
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
            KeepPress(curve, DragKind.Move, index, e);
            curve.BeginMove();
            _gesture = DragGesture.Start(this, this, this, e);
        }

        // The drag bends the segment that starts at the point on the left of the press.
        private void StartBend(CurveEdit curve, Point place, PointerPressedEventArgs e)
        {
            var box = GraphBox();
            var index = CurveEditMath.SegmentAt(curve.Points, (float)((place.X - box.X) / box.Width));
            curve.Select(index);
            KeepPress(curve, DragKind.Bend, index, e);
            _pressBend = curve.Points[index].Bend;
            _gesture = DragGesture.Start(this, this, this, e);
        }

        // The stamp of the press is inside the gesture, so the press and the drag are one undo step.
        private void StartStamp(CurveEdit curve, Point place, PointerPressedEventArgs e)
        {
            KeepPress(curve, DragKind.Stamp, -1, e);
            _stamp = StampOf(Tool);
            _gesture = DragGesture.Start(this, this, this, e);
            var box = GraphBox();
            var x = (float)((place.X - box.X) / box.Width);
            _stampedColumn = ColumnAt(curve, x);
            curve.Stamp(_stamp, x, (float)((box.Bottom - place.Y) / box.Height));
        }

        // Ends a gesture that is still open and keeps the state of the press, for a cancel.
        private void KeepPress(CurveEdit curve, DragKind kind, int index, PointerPressedEventArgs e)
        {
            _gesture?.CommitMode();
            _dragKind = kind;
            _pressedIndex = index;
            _pressPlace = e.GetPosition(this);
            _pressPoints = curve.Points.ToArray();
            _pressSelection = curve.Selection.ToArray();
            _dragged = default;
        }

        private static CurveStamp StampOf(CurveTool tool)
        {
            if (tool == CurveTool.Hold)
                return CurveStamp.Hold;
            if (tool == CurveTool.RampUp)
                return CurveStamp.RampUp;
            if (tool == CurveTool.RampDown)
                return CurveStamp.RampDown;
            return CurveStamp.Triangle;
        }

        private static int ColumnAt(CurveEdit curve, float x) =>
            Math.Min((int)MathF.Floor(Math.Clamp(x, 0f, 1f) * curve.GridColumns), curve.GridColumns - 1);

        // The selection moves by the whole drag from the press. Shift moves it off the grid.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            var curve = Curve;
            var box = GraphBox();
            if (curve == null || box.Width <= 0 || box.Height <= 0)
                return;

            _dragged += delta;
            if (_dragKind == DragKind.Bend)
            {
                BendBy(curve, box);
                return;
            }

            if (_dragKind == DragKind.Stamp)
            {
                StampTo(curve, box);
                return;
            }

            var dx = (float)(_dragged.X / box.Width);
            var dy = (float)(-_dragged.Y / box.Height);
            if (modifiers.HasFlag(KeyModifiers.Shift))
            {
                curve.MoveSelectionFreeBy(dx, dy);
                return;
            }

            curve.MoveSelectionBy(dx, dy);
        }

        // A drag down pulls the segment down and a drag up pulls it up, on a rising and on a falling segment.
        private void BendBy(CurveEdit curve, Rect box)
        {
            var index = _pressedIndex;
            if (index < 0 || index >= curve.Points.Count - 1)
                return;

            var direction = 1f;
            if (curve.Points[index + 1].Y < curve.Points[index].Y)
                direction = -1f;
            curve.SetBend(index, _pressBend + direction * (float)(_dragged.Y / box.Height) * BendPerHeight);
        }

        // Stamps each cell from the last stamped cell to the cell under the pointer, at the Y of the pointer.
        private void StampTo(CurveEdit curve, Rect box)
        {
            var place = StampPlace(box);
            var column = ColumnAt(curve, (float)((place.X - box.X) / box.Width));
            if (column == _stampedColumn)
                return;

            var y = (float)((box.Bottom - place.Y) / box.Height);
            var step = Math.Sign(column - _stampedColumn);
            for (var c = _stampedColumn + step; c != column + step; c += step)
                curve.Stamp(_stamp, (c + 0.5f) / curve.GridColumns, y);
            _stampedColumn = column;
        }

        private Point StampPlace(Rect box)
        {
            var place = _pressPlace + _dragged;
            return new Point(Math.Clamp(place.X, box.Left, box.Right), Math.Clamp(place.Y, box.Top, box.Bottom));
        }

        // A click on a point of a selection selects only that point.
        void IDragTarget.Click()
        {
            if (_dragKind == DragKind.Move)
                Curve?.Select(_pressedIndex);
        }

        void IDragTarget.Restore()
        {
            var curve = Curve;
            if (curve == null || _pressPoints.Length == 0)
                return;

            curve.Load(_pressPoints);
            foreach (var index in _pressSelection)
                curve.SelectAlso(index);
        }

        // The cursor goes back on the pressed point, on the place of a bend press, or on the last stamped place.
        Point IDragTarget.CursorHome()
        {
            var curve = Curve;
            var box = GraphBox();
            if (_dragKind == DragKind.Bend)
                return _pressPlace;
            if (_dragKind == DragKind.Stamp)
                return StampPlace(box);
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

            if (Matches(GridFinerGesture, e))
            {
                GridFiner(curve);
                return true;
            }

            if (Matches(GridCoarserGesture, e))
            {
                GridCoarser(curve);
                return true;
            }

            return false;
        }

        // The Time axis steps the cells of a beat. The Value axis steps its square grid.
        private void GridFiner(CurveEdit curve)
        {
            if (Axis == CurveAxis.Time)
            {
                SetCurrentValue(CellsPerBeatProperty, CellsPerBeatSteps.FirstOrDefault(step => step > CellsPerBeat, CellsPerBeat));
                return;
            }

            SetGrid(curve, GridSteps.FirstOrDefault(step => step > curve.GridColumns, curve.GridColumns));
        }

        private void GridCoarser(CurveEdit curve)
        {
            if (Axis == CurveAxis.Time)
            {
                SetCurrentValue(CellsPerBeatProperty, CellsPerBeatSteps.LastOrDefault(step => step < CellsPerBeat, CellsPerBeat));
                return;
            }

            SetGrid(curve, GridSteps.LastOrDefault(step => step < curve.GridColumns, curve.GridColumns));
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
