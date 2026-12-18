// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CMiX.UI.Controls.Curves;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CoreCurve = CMiX.Core.Curves.Curve;
using CoreCurvePoint = CMiX.Core.Curves.CurvePoint;
using CoreCurvePointShape = CMiX.Core.Curves.CurvePointShape;
using CoreCurvePreset = CMiX.Core.Curves.CurvePreset;

namespace CMiX.Studio.Avalonia.Editing
{
    // Keeps the points of the editor and the Core curve value the same, in both directions.
    // The edit writes only a curve that differs from the value, so a change of the selection writes nothing.
    public sealed partial class CurveEditSync : ObservableObject, IDraggable, IDisposable
    {
        private readonly GenericValue<CoreCurve> value;

        public CurveEditSync(GenericValue<CoreCurve> value)
        {
            this.value = value;
            Editor = CurveEdit.Identity();
            LoadEditor();
            Editor.Changed += OnEditorChanged;
            value.PropertyChanged += OnValueChanged;
        }

        public CurveEdit Editor { get; }

        public ICommand ResetCommand => value.ResetCommand;

        // A drag of a point is one undo step and one send, as a drag of a number.
        public IValueDrag BeginDrag() => value.BeginDrag();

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

        private void OnEditorChanged(object? sender, EventArgs e)
        {
            ShowActivePoint();
            WriteValue();
        }

        private void ShowActivePoint()
        {
            OnPropertyChanged(nameof(HasActivePoint));
            OnPropertyChanged(nameof(ActiveX));
            OnPropertyChanged(nameof(ActiveY));
            RemoveSelectionCommand.NotifyCanExecuteChanged();
        }

        private void WriteValue()
        {
            var curve = CurveOf(Editor.Points);
            if (curve.Equals(value.Value))
                return;

            value.Value = curve;
        }

        private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<CoreCurve>.Value))
                LoadEditor();
        }

        // A value that the editor already shows keeps the selection: Load clears it.
        private void LoadEditor()
        {
            if (value.Value is null)
                return;
            if (value.Value.Equals(CurveOf(Editor.Points)))
                return;

            Editor.Load(PointsOf(value.Value));
        }

        public void Dispose()
        {
            Editor.Changed -= OnEditorChanged;
            value.PropertyChanged -= OnValueChanged;
        }
    }
}
