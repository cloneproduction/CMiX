// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Curves
{
    // Edits the points of a curve in a graph. A press on empty space adds a point, a press on a point selects it,
    // and a drag moves the selection. The control draws the graph, the curve and the points in Render, with Y up.
    // In the Time axis an Alt press on a segment that starts at a Corner point bends it.
    public class EditorCurve : TemplatedControl, IValueText, IValuePresets, ICaptioned, IDragTarget
    {
        private const float SmallStep = 0.01f;
        private const float BigStep = 0.05f;
        private static readonly TimeGrid DefaultGrid = TimeGrid.Beats(4);

        // A drag over the height of the graph changes the bend by this amount.
        private const float BendPerHeight = 2f;

        private const string PointSizeKey = "IndicatorSize";
        private const string ReachSizeKey = "ControlHeightXS";
        private const string LineThicknessKey = "OutlineStrokeThickness";
        private const string GridBrushKey = "SeparatorBrush";
        private const string DiagonalBrushKey = "OutlineWidgetBrush";
        private const string CellLineBrushKey = "OutlinePanelBrush";
        private const string BandBrushKey = "SurfaceSubBandBrush";
        private const string BandLineBrushKey = "OutlineInputBrush";
        private const string BandLabelBrushKey = "TextMutedBrush";
        private const string BandLabelFontSizeKey = "FontSizeXS";
        private const string BandLabelInsetKey = "SpacingSM";
        private const string GhostBrushKey = "OutlineHoverBrush";
        private const string GhostOpacityKey = "OpacityDimmed";
        private const string PlayheadBrushKey = "OutlineActiveBrush";
        private const string PlayheadDotBrushKey = "ActiveForegroundBrush";

        private CurveEdit? _subscribed;
        private StreamGeometry? _curveGeometry;
        private Size _curveGeometrySize;
        private DragGesture? _gesture;
        private DragKind _dragKind;
        private global::Avalonia.Vector _dragged;
        private Point _pressPlace;
        private int _pressedIndex = -1;
        private float _pressBend;

        // The points and the selection at the press, for a cancel.
        private CurvePoint[] _pressPoints = Array.Empty<CurvePoint>();
        private int[] _pressSelection = Array.Empty<int>();

        private enum DragKind
        {
            Move,
            Bend,
        }

        static EditorCurve()
        {
            AffectsMeasure<EditorCurve>(AxisProperty, IsReadOnlyProperty);
            AffectsRender<EditorCurve>(AxisProperty, CurveBrushProperty, BackgroundProperty, BorderBrushProperty, CornerRadiusProperty,
                GridProperty, PlayheadProperty, GhostsProperty, GhostBrushesProperty, IsReadOnlyProperty);
        }

        // The default curve is made per control, so two editors never share one.
        public EditorCurve()
        {
            SetCurrentValue(CurveProperty, CurveEdit.Identity());
            ContextMenuGuard.InstallWithEditMode(this, () => IsReadOnly);
            ValueMenu.FollowWithPresets(this, ResetCommandProperty, PresetsProperty);
            ShowKeyHints();
        }

        private const string AltDrag = "Alt+Drag";

        private static readonly KeyHint FineHint = new(ValueKeyHints.Shift, "fine") { Modifiers = KeyModifiers.Shift };
        private static readonly KeyHint CancelHint = new(new[] { ValueKeyHints.RightClick, ValueKeyHints.Escape }, "cancel");

        // The drag of a point: Shift makes it fine and Ctrl snaps it to the grid.
        private static readonly IReadOnlyList<KeyHint> MoveDragHints = new[]
        {
            FineHint,
            new KeyHint(ValueKeyHints.Ctrl, "snap") { Modifiers = KeyModifiers.Control },
            CancelHint,
        };

        // The drag of a bend: Shift makes it fine. A bend does not snap.
        private static readonly IReadOnlyList<KeyHint> BendDragHints = new[] { FineHint, CancelHint };

        // The control is the one writer of its key hints. A read only editor takes no gesture.
        // A drag shows its modifiers and the cancel. Else the editor shows the actions on a point.
        private void ShowKeyHints()
        {
            if (IsReadOnly)
            {
                KeyHintSource.SetHints(this, Array.Empty<KeyHint>());
                return;
            }

            if (_gesture != null)
            {
                var dragHints = MoveDragHints;
                if (_dragKind == DragKind.Bend)
                    dragHints = BendDragHints;
                KeyHintSource.SetHints(this, dragHints);
                return;
            }

            var hints = new List<KeyHint?>
            {
                new KeyHint(ValueKeyHints.Click, "add"),
                new KeyHint(ValueKeyHints.Drag, "move"),
            };
            if (CurveAxisStrategy.Of(Axis).BendsOnAlt)
                hints.Add(new KeyHint(AltDrag, "bend") { Modifiers = KeyModifiers.Alt });
            hints.Add(KeyHint.Of("remove", RemoveGesture));
            hints.Add(KeyHint.Of("move point", NudgeLeftGesture, NudgeRightGesture, NudgeUpGesture, NudgeDownGesture));
            hints.Add(KeyHint.Of("copy / paste", CopyGesture, PasteGesture));
            hints.Add(new KeyHint(ValueKeyHints.RightClick, "menu"));

            KeyHintSource.SetHints(this, hints.OfType<KeyHint>().ToList());
        }

        private static bool IsHintProperty(AvaloniaProperty property) =>
            property == IsReadOnlyProperty || property == AxisProperty || property == RemoveGestureProperty
            || property == NudgeLeftGestureProperty || property == NudgeRightGestureProperty || property == NudgeUpGestureProperty
            || property == NudgeDownGestureProperty || property == CopyGestureProperty || property == PasteGestureProperty;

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

        // The grid of the Time axis: its length, its bands and its cells. Null gives 4 beats.
        public static readonly StyledProperty<TimeGrid> GridProperty =
            AvaloniaProperty.Register<EditorCurve, TimeGrid>(nameof(Grid), DefaultGrid, coerce: (_, value) => value ?? DefaultGrid);
        public TimeGrid Grid
        {
            get => GetValue(GridProperty);
            set => SetValue(GridProperty, value);
        }

        // The phase from 0 to 1 that the Time axis marks with a line and a dot on the curve. NaN or a negative value shows none.
        public static readonly StyledProperty<double> PlayheadProperty =
            AvaloniaProperty.Register<EditorCurve, double>(nameof(Playhead), double.NaN);
        public double Playhead
        {
            get => GetValue(PlayheadProperty);
            set => SetValue(PlayheadProperty, value);
        }

        // A read-only graph draws the curve, the grid and the playhead, and takes no press, no key, no menu and no focus.
        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<EditorCurve, bool>(nameof(IsReadOnly));
        public bool IsReadOnly
        {
            get => GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        // The points of other curves, drawn faint under the curve. They have no points to press.
        public static readonly StyledProperty<IReadOnlyList<IReadOnlyList<CurvePoint>>?> GhostsProperty =
            AvaloniaProperty.Register<EditorCurve, IReadOnlyList<IReadOnlyList<CurvePoint>>?>(nameof(Ghosts));
        public IReadOnlyList<IReadOnlyList<CurvePoint>>? Ghosts
        {
            get => GetValue(GhostsProperty);
            set => SetValue(GhostsProperty, value);
        }

        // The brush of each ghost, in the order of Ghosts. A ghost with a brush is drawn dimmed in it. A ghost with no brush is drawn gray.
        public static readonly StyledProperty<IReadOnlyList<IBrush?>?> GhostBrushesProperty =
            AvaloniaProperty.Register<EditorCurve, IReadOnlyList<IBrush?>?>(nameof(GhostBrushes));
        public IReadOnlyList<IBrush?>? GhostBrushes
        {
            get => GetValue(GhostBrushesProperty);
            set => SetValue(GhostBrushesProperty, value);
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
            _curveGeometry = null;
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
            if (IsHintProperty(change.Property))
                ShowKeyHints();

            if (change.Property == AxisProperty || change.Property == CurveProperty)
                _curveGeometry = null;

            if (change.Property == AxisProperty || change.Property == GridProperty)
            {
                ApplyGrid();
                return;
            }

            if (change.Property != CurveProperty)
                return;

            if (VisualRoot != null)
                Subscribe(Curve);
            ApplyGrid();
            InvalidateVisual();
        }

        private void ApplyGrid()
        {
            var curve = Curve;
            if (curve == null)
                return;

            CurveAxisStrategy.Of(Axis).ApplyGrid(this, curve);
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

        private void Curve_Changed(object? sender, EventArgs e)
        {
            _curveGeometry = null;
            InvalidateVisual();
        }

        // The graph takes the width it gets and the height of its aspect.
        protected override Size MeasureOverride(Size availableSize)
        {
            var aspect = CurveAxisStrategy.Of(Axis).Aspect(IsReadOnly);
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
            CurveAxisStrategy.Of(Axis).DrawGrid(this, context, curve, box, thickness);

            DrawGhosts(context, box, thickness);
            context.DrawGeometry(null, new Pen(CurveBrush, thickness), CurveGeometry(curve.Points, box));
            if (!IsReadOnly)
                DrawPoints(context, curve, box, thickness);
            DrawPlayhead(context, box, thickness);
            context.DrawRectangle(null, new Pen(BorderBrush, thickness), new RoundedRect(box.Deflate(thickness / 2), CornerRadius));
        }

        // Every other band is darker. A faint line marks each cell, and a stronger line starts each band after the first.
        // Each band shows its start unit at its bottom left.
        internal void DrawBandGrid(DrawingContext context, CurveEdit curve, Rect box, double thickness)
        {
            var bands = Bands();
            for (var index = 1; index < bands.Count; index += 2)
                context.DrawRectangle(ThemeResource.Find<IBrush>(this, BandBrushKey), null, BandShape(bands[index], index == bands.Count - 1));

            var cellPen = new Pen(ThemeResource.Find<IBrush>(this, CellLineBrushKey), thickness);
            for (var i = 1; i < curve.GridColumns; i++)
            {
                var x = box.X + box.Width * i / curve.GridColumns;
                context.DrawLine(cellPen, new Point(x, box.Top), new Point(x, box.Bottom));
            }

            for (var i = 1; i < curve.GridRows; i++)
            {
                var y = box.Y + box.Height * i / curve.GridRows;
                context.DrawLine(cellPen, new Point(box.Left, y), new Point(box.Right, y));
            }

            var bandPen = new Pen(ThemeResource.Find<IBrush>(this, BandLineBrushKey), thickness);
            for (var index = 0; index < bands.Count; index++)
            {
                if (index > 0)
                    context.DrawLine(bandPen, bands[index].TopLeft, bands[index].BottomLeft);
                DrawBandLabel(context, bands[index], BandLabel(index));
            }
        }

        // The last band takes the right corners of the graph, so its fill stays inside the round outline.
        private RoundedRect BandShape(Rect band, bool isLast)
        {
            if (!isLast)
                return new RoundedRect(band);

            var corners = CornerRadius;
            return new RoundedRect(band, new CornerRadius(0, corners.TopRight, corners.BottomRight, 0));
        }

        private void DrawBandLabel(DrawingContext context, Rect band, string text)
        {
            var inset = ThemeResource.Get(this, BandLabelInsetKey, 0d);
            var label = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily),
                ThemeResource.Get(this, BandLabelFontSizeKey, 0d), ThemeResource.Find<IBrush>(this, BandLabelBrushKey));
            context.DrawText(label, new Point(band.Left + inset, band.Bottom - inset - label.Height));
        }

        // The box of each band of the Time axis, from the left. The last band ends at the length, so it can be a part of a band.
        internal IReadOnlyList<Rect> Bands()
        {
            var bands = new List<Rect>();
            var grid = Grid;
            if (!CurveAxisStrategy.Of(Axis).HasBands || !grid.HasLength)
                return bands;

            var box = GraphBox();
            var perBand = grid.UnitsPerBand;
            for (var index = 0; index * perBand < grid.Length; index++)
            {
                var left = box.X + box.Width * index * perBand / grid.Length;
                var right = box.X + box.Width * Math.Min(1, (index + 1) * perBand / grid.Length);
                bands.Add(new Rect(left, box.Top, right - left, box.Height));
            }
            return bands;
        }

        // The start unit of a band, the text of its label.
        internal string BandLabel(int index) =>
            (index * Grid.UnitsPerBand).ToString(CultureInfo.InvariantCulture);

        private void DrawGhosts(DrawingContext context, Rect box, double thickness)
        {
            var ghosts = Ghosts;
            if (ghosts == null)
                return;

            for (var index = 0; index < ghosts.Count; index++)
            {
                var ghost = ghosts[index];
                if (ghost != null && ghost.Count >= CurveEdit.MinimumCount)
                    context.DrawGeometry(null, new Pen(GhostBrushAt(index), thickness), BuildCurveGeometry(ghost, box));
            }
        }

        // The brush of a ghost: its brush of GhostBrushes at the dimmed opacity, else the gray of a ghost.
        internal IBrush? GhostBrushAt(int index)
        {
            var brushes = GhostBrushes;
            if (brushes == null || index >= brushes.Count || brushes[index] is not ISolidColorBrush brush)
                return ThemeResource.Find<IBrush>(this, GhostBrushKey);

            return new ImmutableSolidColorBrush(brush.Color, brush.Opacity * ThemeResource.Get(this, GhostOpacityKey, 1d));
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
            if (curve == null || !CurveAxisStrategy.Of(Axis).ShowsPlayhead || double.IsNaN(phase) || phase < 0)
                return null;

            var x = (float)Math.Min(phase, 1d);
            return ToPlace(box, x, CurveEditMath.TimeAt(curve.Points, x));
        }

        internal void DrawGrid(DrawingContext context, CurveEdit curve, Rect box, double thickness)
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

        internal void DrawDiagonal(DrawingContext context, Rect box, double thickness)
        {
            var pen = new Pen(ThemeResource.Find<IBrush>(this, DiagonalBrushKey), thickness, DashStyle.Dash);
            context.DrawLine(pen, box.BottomLeft, box.TopRight);
        }

        // The line of the curve, built again only when the curve, the axis or the size changes. A move of the playhead keeps it.
        internal StreamGeometry CurveGeometry(IReadOnlyList<CurvePoint> points, Rect box)
        {
            if (_curveGeometry == null || _curveGeometrySize != box.Size)
            {
                _curveGeometry = BuildCurveGeometry(points, box);
                _curveGeometrySize = box.Size;
            }
            return _curveGeometry;
        }

        // One sample for each pixel of the width.
        private StreamGeometry BuildCurveGeometry(IReadOnlyList<CurvePoint> points, Rect box)
        {
            var count = Math.Max(2, (int)Math.Ceiling(box.Width) + 1);
            var geometry = new StreamGeometry();
            using (var figure = geometry.Open())
            {
                var axis = CurveAxisStrategy.Of(Axis);
                figure.BeginFigure(ToPlace(box, 0f, axis.ValueAt(points, 0f)), false);
                for (var i = 1; i < count; i++)
                {
                    var x = (float)i / (count - 1);
                    figure.LineTo(ToPlace(box, x, axis.ValueAt(points, x)));
                }

                figure.EndFigure(false);
            }

            return geometry;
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

        // A press on empty space adds a point, and Ctrl puts it on the grid. A press on a point selects it, and Shift adds it to the selection with no drag.
        // A drag follows the press and moves the selection.
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var curve = Curve;
            var box = GraphBox();
            if (e.Handled || IsReadOnly || curve == null || box.Width <= 0 || box.Height <= 0 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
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

            if (index < 0 && CurveAxisStrategy.Of(Axis).BendsOnAlt && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
            {
                StartBend(curve, place, e);
                return;
            }

            if (index < 0)
            {
                var x = (place.X - box.X) / box.Width;
                var y = (box.Bottom - place.Y) / box.Height;
                if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
                    index = curve.AddSnapped((float)x, (float)y);
                else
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
            ShowKeyHints();
        }

        // The drag bends the segment that starts at the point on the left of the press. Only a Corner point has a bend.
        private void StartBend(CurveEdit curve, Point place, PointerPressedEventArgs e)
        {
            var box = GraphBox();
            var index = CurveEditMath.SegmentAt(curve.Points, (float)((place.X - box.X) / box.Width));
            if (curve.Points[index].Shape != CurvePointShape.Corner)
                return;

            curve.Select(index);
            KeepPress(curve, DragKind.Bend, index, e);
            _pressBend = curve.Points[index].Bend;
            _gesture = DragGesture.Start(this, this, this, e);
            ShowKeyHints();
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

        // The selection moves by the whole drag from the press. Shift makes each move fine. Ctrl snaps the selection to the grid.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            var curve = Curve;
            var box = GraphBox();
            if (curve == null || box.Width <= 0 || box.Height <= 0)
                return;

            _dragged += delta * DragStepRules.FineFactorOf(modifiers);
            if (_dragKind == DragKind.Bend)
            {
                BendBy(curve, box);
                return;
            }

            var dx = (float)(_dragged.X / box.Width);
            var dy = (float)(-_dragged.Y / box.Height);
            if (modifiers.HasFlag(KeyModifiers.Control))
            {
                curve.MoveSelectionSnappedBy(dx, dy);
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

        // The cursor goes back on the pressed point, or on the place of a bend press.
        Point IDragTarget.CursorHome()
        {
            var curve = Curve;
            var box = GraphBox();
            if (_dragKind == DragKind.Bend)
                return _pressPlace;
            if (curve == null || _pressedIndex < 0 || _pressedIndex >= curve.Points.Count)
                return box.Center;

            var point = curve.Points[_pressedIndex];
            return ToPlace(box, point.X, point.Y);
        }

        void IDragTarget.DragEnded()
        {
            _gesture = null;
            Curve?.EndMove();
            ShowKeyHints();
        }

        // A key in a part of the editor is for the part.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var curve = Curve;
            if (e.Handled || IsReadOnly || e.Source != this || curve == null)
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

        // The Time axis steps the cells of a unit. The Value axis steps its square grid.
        private void GridFiner(CurveEdit curve) => CurveAxisStrategy.Of(Axis).GridFiner(this, curve);

        private void GridCoarser(CurveEdit curve) => CurveAxisStrategy.Of(Axis).GridCoarser(this, curve);

        // A new length from the owner of the grid sets its own cells again.
        internal void StepCellsPerUnit(int cellsPerUnit) =>
            SetCurrentValue(GridProperty, Grid with { CellsPerUnit = cellsPerUnit });

        private static bool Matches(KeyGesture? gesture, KeyEventArgs e) => gesture != null && gesture.Matches(e);

        // KeyGesture.Matches compares the modifiers exactly. A nudge leaves Shift out, because Shift gives the big step.
        private static bool MatchesWithoutShift(KeyGesture? gesture, KeyEventArgs e)
        {
            if (gesture == null || gesture.Key != e.Key)
                return false;

            return (gesture.KeyModifiers & ~KeyModifiers.Shift) == (e.KeyModifiers & ~KeyModifiers.Shift);
        }

        internal static bool IsBigStep(KeyEventArgs e) => e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        private float StepX(CurveEdit curve, KeyEventArgs e) => CurveAxisStrategy.Of(Axis).StepX(curve, e);

        internal static float StepY(KeyEventArgs e)
        {
            if (IsBigStep(e))
                return BigStep;
            return SmallStep;
        }

        // The Value axis keeps its grid square.
        internal void SetGrid(CurveEdit curve, int cells)
        {
            curve.GridColumns = cells;
            curve.GridRows = cells;
            InvalidateVisual();
        }
    }
}
