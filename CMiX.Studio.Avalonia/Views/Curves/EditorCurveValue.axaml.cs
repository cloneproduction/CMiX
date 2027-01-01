// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Graphs;
using CoreCurve = CMiX.Core.Curves.Curve;
using CoreCurvePreset = CMiX.Core.Curves.CurvePreset;

namespace CMiX.Studio.Avalonia.Views.Curves;

// Edits one curve value with an EditorCurve, the list of the point shapes and the fields of the active point.
// The sync of the value lives while the control is in the visual tree.
public partial class EditorCurveValue : UserControl
{
    private readonly EditSyncLifetime<CoreCurve, CurveEdit, CurveEditSync> editSyncLifetime;
    private IReadOnlyList<GenericValue<CoreCurve>> watchedGhosts = [];

    public EditorCurveValue()
    {
        editSyncLifetime = new(this, ValueProperty, value => new CurveEditSync(value), Show, Hide);
        InitializeComponent();
        editor.DataContext = null;
        panelPoint.DataContext = null;
    }

    public static readonly StyledProperty<GenericValue<CoreCurve>?> ValueProperty =
        AvaloniaProperty.Register<EditorCurveValue, GenericValue<CoreCurve>?>(nameof(Value));
    public GenericValue<CoreCurve>? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    // The content of the line above the graph, as the channels of a color curve. Empty by default.
    public static readonly StyledProperty<object?> LeadProperty =
        AvaloniaProperty.Register<EditorCurveValue, object?>(nameof(Lead));
    public object? Lead
    {
        get => GetValue(LeadProperty);
        set => SetValue(LeadProperty, value);
    }

    // The other curves of the same owner. The editor draws them faint.
    public static readonly StyledProperty<IReadOnlyList<GenericValue<CoreCurve>>?> GhostsProperty =
        AvaloniaProperty.Register<EditorCurveValue, IReadOnlyList<GenericValue<CoreCurve>>?>(nameof(Ghosts));
    public IReadOnlyList<GenericValue<CoreCurve>>? Ghosts
    {
        get => GetValue(GhostsProperty);
        set => SetValue(GhostsProperty, value);
    }

    public static readonly StyledProperty<CurveAxis> AxisProperty =
        EditorCurve.AxisProperty.AddOwner<EditorCurveValue>();
    public CurveAxis Axis
    {
        get => GetValue(AxisProperty);
        set => SetValue(AxisProperty, value);
    }

    public static readonly StyledProperty<IReadOnlyList<CurvePointShape>> PointShapesProperty =
        AvaloniaProperty.Register<EditorCurveValue, IReadOnlyList<CurvePointShape>>(nameof(PointShapes),
            [CurvePointShape.Smooth, CurvePointShape.Corner, CurvePointShape.Hold]);
    public IReadOnlyList<CurvePointShape> PointShapes
    {
        get => GetValue(PointShapesProperty);
        set => SetValue(PointShapesProperty, value);
    }

    public static readonly StyledProperty<IReadOnlyList<CoreCurvePreset>?> PresetsProperty =
        AvaloniaProperty.Register<EditorCurveValue, IReadOnlyList<CoreCurvePreset>?>(nameof(Presets));
    public IReadOnlyList<CoreCurvePreset>? Presets
    {
        get => GetValue(PresetsProperty);
        set => SetValue(PresetsProperty, value);
    }

    public static readonly StyledProperty<TimeGrid> GridProperty =
        EditorCurve.GridProperty.AddOwner<EditorCurveValue>();
    public TimeGrid Grid
    {
        get => GetValue(GridProperty);
        set => SetValue(GridProperty, value);
    }

    public static readonly StyledProperty<double> PlayheadProperty =
        EditorCurve.PlayheadProperty.AddOwner<EditorCurveValue>();
    public double Playhead
    {
        get => GetValue(PlayheadProperty);
        set => SetValue(PlayheadProperty, value);
    }

    public static readonly StyledProperty<bool> IsPlayheadDimmedProperty =
        EditorCurve.IsPlayheadDimmedProperty.AddOwner<EditorCurveValue>();
    public bool IsPlayheadDimmed
    {
        get => GetValue(IsPlayheadDimmedProperty);
        set => SetValue(IsPlayheadDimmedProperty, value);
    }

    public static readonly StyledProperty<IBrush?> CurveBrushProperty =
        EditorCurve.CurveBrushProperty.AddOwner<EditorCurveValue>();
    public IBrush? CurveBrush
    {
        get => GetValue(CurveBrushProperty);
        set => SetValue(CurveBrushProperty, value);
    }

    public static readonly StyledProperty<IReadOnlyList<IBrush?>?> GhostBrushesProperty =
        EditorCurve.GhostBrushesProperty.AddOwner<EditorCurveValue>();
    public IReadOnlyList<IBrush?>? GhostBrushes
    {
        get => GetValue(GhostBrushesProperty);
        set => SetValue(GhostBrushesProperty, value);
    }

    public static readonly StyledProperty<string> CaptionProperty =
        EditorCurve.CaptionProperty.AddOwner<EditorCurveValue>();
    public string Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == GhostsProperty)
        {
            WatchGhosts();
            return;
        }

        if (change.Property == PresetsProperty)
        {
            ShowPresets();
            return;
        }

        if (change.Property == PointShapesProperty)
        {
            ApplyPointShapes();
            ShowShape();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        WatchGhosts();
        ShowPresets();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        UnwatchGhosts();
    }

    private void Show(CurveEditSync sync)
    {
        sync.Editor.PointShapes = PointShapes;
        sync.Editor.Changed += Editor_Changed;
        editor.DataContext = sync;
        panelPoint.DataContext = sync;
        ShowShape();
    }

    // The live sync is already null here, so ShowShape selects no shape.
    private void Hide(CurveEditSync sync)
    {
        editor.DataContext = null;
        panelPoint.DataContext = null;
        sync.Editor.Changed -= Editor_Changed;
        ShowShape();
    }

    private void ApplyPointShapes()
    {
        var sync = editSyncLifetime.Sync;
        if (sync is not null)
            sync.Editor.PointShapes = PointShapes;
    }

    private void Editor_Changed(object? sender, EventArgs e) => ShowShape();

    // A picked shape goes to the selected points. The list then shows the shape of the selected points again.
    private void ListBoxShape_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (listBoxShape.SelectedItem is CurvePointShape shape)
            editSyncLifetime.Sync?.Editor.SetShape(shape);
        ShowShape();
    }

    // The shape of the selected points is selected. With no selection or with mixed shapes, no shape is selected.
    private void ShowShape()
    {
        listBoxShape.SelectedItem = SelectedShape();
    }

    private CurvePointShape? SelectedShape()
    {
        var curve = editSyncLifetime.Sync?.Editor;
        if (curve is null || curve.Selection.Count == 0)
            return null;

        var shape = curve.Points[curve.Selection[0]].Shape;
        if (curve.Selection.Any(index => curve.Points[index].Shape != shape))
            return null;
        return shape;
    }

    private void ShowPresets()
    {
        var presets = Presets;
        if (presets is null)
        {
            editor.Presets = null;
            return;
        }

        editor.Presets = CurveEditSync.PresetsOf(presets);
    }

    // A ghost value that changes draws again.
    private void WatchGhosts()
    {
        UnwatchGhosts();
        if (VisualRoot is null)
            return;

        watchedGhosts = Ghosts ?? [];
        foreach (var ghost in watchedGhosts)
            ghost.PropertyChanged += Ghost_PropertyChanged;
        ShowGhosts();
    }

    private void UnwatchGhosts()
    {
        foreach (var ghost in watchedGhosts)
            ghost.PropertyChanged -= Ghost_PropertyChanged;
        watchedGhosts = [];
    }

    private void Ghost_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<CoreCurve>.Value))
            ShowGhosts();
    }

    private void ShowGhosts()
    {
        editor.Ghosts = watchedGhosts
            .Where(ghost => ghost.Value is not null)
            .Select(ghost => CurveEditSync.PointsOf(ghost.Value))
            .ToList();
    }
}
