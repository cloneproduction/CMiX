// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Controls.Parts;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Curves;

// Edits the points of a curve in a graph, drawn with Y up. A press on empty space adds a point, a press on a point selects it,
// and a drag moves the selection. In the Time axis an Alt press on a segment that starts at a Corner point bends it.
// The control holds the curve and its settings. CurveDrag takes the pointer, CurveKeys takes the keys, and each part of the graph draws itself.
public class EditorCurve : EditorGraphBase, IValueText, IValuePresets, ICaptioned
{
    private static readonly TimeGrid DefaultGrid = TimeGrid.Beats(4);

    private const string LineThicknessKey = "OutlineStrokeThickness";

    private readonly CurveDrag _drag;

    static EditorCurve()
    {
        AffectsMeasure<EditorCurve>(AxisProperty, IsReadOnlyProperty);
        AffectsRender<EditorCurve>(AxisProperty, CurveBrushProperty, BackgroundProperty, CornerRadiusProperty,
            GridProperty, PlayheadProperty, IsPlayheadDimmedProperty, GhostsProperty, GhostBrushesProperty, IsReadOnlyProperty);
    }

    // The default curve is made per control, so two editors never share one.
    public EditorCurve()
    {
        _drag = new CurveDrag(this);
        SetCurrentValue(CurveProperty, CurveEdit.Identity());
        ContextMenuGuard.InstallWithEditMode(this, () => IsReadOnly);
        ShowKeyHints();
    }

    // The line of the curve, as the last Render made it.
    internal CurveLine Line { get; } = new();

    // The control is the one writer of its key hints.
    internal void ShowKeyHints() => KeyHintSource.SetHints(this, CurveKeyHints.Of(this, _drag.Hints));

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

    // A dimmed playhead is faint and moves on.
    public static readonly StyledProperty<bool> IsPlayheadDimmedProperty =
        AvaloniaProperty.Register<EditorCurve, bool>(nameof(IsPlayheadDimmed));
    public bool IsPlayheadDimmed
    {
        get => GetValue(IsPlayheadDimmedProperty);
        set => SetValue(IsPlayheadDimmedProperty, value);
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

    bool IValueText.CanCopyValueText() => Curve is not null;

    string IValueText.CopyValueText()
    {
        if (Curve is null)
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
        if (presets is null)
            return [];
        return presets.Select(preset => preset.Name).ToArray();
    }

    void IValuePresets.LoadPreset(int index)
    {
        var presets = Presets;
        if (presets is null || index < 0 || index >= presets.Count)
            return;

        LoadPoints(presets[index].Points);
    }

    private void LoadPoints(IReadOnlyList<CurvePoint> points)
    {
        if (Curve is null)
            Curve = CurveEdit.Identity();
        Curve.Load(points);
    }

    protected override IEditorData? Data => Curve;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (CurveKeyHints.Read(change.Property))
            ShowKeyHints();

        if (change.Property == AxisProperty || change.Property == CurveProperty)
            Line.Clear();

        if (change.Property == AxisProperty || change.Property == GridProperty)
        {
            ApplyGrid();
            return;
        }

        if (change.Property != CurveProperty)
            return;

        WatchData();
        ApplyGrid();
        InvalidateVisual();
    }

    private void ApplyGrid()
    {
        var curve = Curve;
        if (curve is null)
            return;

        CurveAxisStrategy.Of(Axis).ApplyGrid(this, curve);
    }

    protected override void OnDataChanged()
    {
        Line.Clear();
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = GraphFrame.SizeOf(availableSize, AspectOfAxis());
        base.MeasureOverride(size);
        return size;
    }

    private double AspectOfAxis()
    {
        var strategy = CurveAxisStrategy.Of(Axis);
        if (IsReadOnly)
            return strategy.AspectReadOnly;
        return strategy.Aspect;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var curve = Curve;
        var box = GraphFrame.BoxOf(this);
        if (curve is null || box.Width <= 0 || box.Height <= 0)
            return;

        var thickness = ThemeResource.Get(this, LineThicknessKey, 0d);
        GraphFrame.DrawBackground(this, context, box);
        CurveAxisStrategy.Of(Axis).DrawGrid(this, context, curve, box, thickness);

        CurveGhosts.Draw(this, context, box, thickness);
        context.DrawGeometry(null, new Pen(CurveBrush, thickness), Line.GeometryOf(curve.Points, Axis, box));
        if (!IsReadOnly)
            CurvePointMarks.Draw(this, context, curve, box, thickness);
        CurvePlayhead.Draw(this, context, box, thickness);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _drag.Press(e);
    }

    // A key in a part of the editor is for the part.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var curve = Curve;
        if (e.Handled || IsReadOnly || e.Source != this || curve is null)
            return;

        e.Handled = CurveKeys.Handle(this, curve, e);
    }

    // A new length from the owner of the grid sets its own cells again.
    internal void StepCellsPerUnit(int cellsPerUnit) =>
        SetCurrentValue(GridProperty, Grid with { CellsPerUnit = cellsPerUnit });

    // The Value axis keeps its grid square.
    internal void SetGrid(CurveEdit curve, int cells)
    {
        curve.GridColumns = cells;
        curve.GridRows = cells;
        InvalidateVisual();
    }
}
