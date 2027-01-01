// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.BaseControls;
using CMiX.UI.Controls.Curves;
using CommunityToolkit.Mvvm.Input;
using CoreCurve = CMiX.Core.Curves.Curve;
using CoreCurvePoint = CMiX.Core.Curves.CurvePoint;
using CoreCurvePointShape = CMiX.Core.Curves.CurvePointShape;
using CoreCurvePreset = CMiX.Core.Curves.CurvePreset;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the points of the editor and the Core curve value the same, in both directions.
public sealed partial class CurveEditSync : EditSync<CoreCurve, CurveEdit>
{
    public CurveEditSync(GenericValue<CoreCurve> value)
        : base(value, CurveEdit.Identity())
    {
        Start();
    }

    public bool HasActivePoint => Editor.ActiveIndex >= 0;

    // The X of the active point. A new X moves only the active point. With no active point it is 0 and a new X changes nothing.
    public double ActiveX
    {
        get => ActivePoint().X;
        set => Editor.MoveActiveTo((float)value, ActivePoint().Y);
    }

    // The Y of the active point. A new Y moves only the active point. With no active point it is 0 and a new Y changes nothing.
    public double ActiveY
    {
        get => ActivePoint().Y;
        set => Editor.MoveActiveTo(ActivePoint().X, (float)value);
    }

    [RelayCommand(CanExecute = nameof(HasDefaultPoint))]
    private void ResetActiveX() => ActiveX = DefaultValue!.Points[Editor.ActiveIndex].X;

    [RelayCommand(CanExecute = nameof(HasDefaultPoint))]
    private void ResetActiveY() => ActiveY = DefaultValue!.Points[Editor.ActiveIndex].Y;

    // An added or a removed point changes the order, so a point has a default only while the curve has as many points as its default.
    private bool HasDefaultPoint() => HasActivePoint && DefaultValue?.Points.Count == Editor.Points.Count;

    // Removes the selected points that are not ends, as the remove key of the editor.
    [RelayCommand(CanExecute = nameof(CanRemoveSelection))]
    private void RemoveSelection() => Editor.RemoveSelection();

    private bool CanRemoveSelection() => Editor.CanRemoveSelection;

    public static IReadOnlyList<CurvePoint> PointsOf(CoreCurve curve) =>
        curve.Points.Select(point => new CurvePoint(point.X, point.Y, (CurvePointShape)point.Shape, point.Bend)).ToList();

    public static CoreCurve CurveOf(IReadOnlyList<CurvePoint> points) =>
        new CoreCurve(points.Select(point => new CoreCurvePoint(point.X, point.Y, (CoreCurvePointShape)point.Shape, point.Bend)).ToList());

    public static IReadOnlyList<CurvePreset> PresetsOf(IReadOnlyList<CoreCurvePreset> presets) =>
        presets.Select(preset => new CurvePreset(preset.Name, PointsOf(preset.Curve))).ToList();

    private CurvePoint ActivePoint()
    {
        var index = Editor.ActiveIndex;
        if (index < 0)
            return new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f);
        return Editor.Points[index];
    }

    protected override CoreCurve ValueOf(CurveEdit editor) => CurveOf(editor.Points);

    protected override void Load(CurveEdit editor, CoreCurve value) => editor.Load(PointsOf(value));

    internal override IReadOnlyList<int> Selection => Editor.Selection;

    internal override int PointCount => Editor.Points.Count;

    protected override void Select(CurveEdit editor, IReadOnlyList<int> selection)
    {
        foreach (var index in selection)
            editor.SelectAlso(index);
    }

    protected override void ShowActive()
    {
        OnPropertyChanged(nameof(HasActivePoint));
        OnPropertyChanged(nameof(ActiveX));
        OnPropertyChanged(nameof(ActiveY));
        RemoveSelectionCommand.NotifyCanExecuteChanged();
    }
}
