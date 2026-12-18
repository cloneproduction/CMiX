// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;

namespace CMiX.UI.Controls.Curves
{
    // What the axis of a curve gives to its editor: the grid, the aspect, the playhead, the bend and the steps.
    internal abstract class CurveAxisStrategy
    {
        private static readonly CurveAxisStrategy Time = new CurveAxisStrategyTime();
        private static readonly CurveAxisStrategy Value = new CurveAxisStrategyValue();

        public static CurveAxisStrategy Of(CurveAxis axis) => axis switch
        {
            CurveAxis.Time => Time,
            _ => Value,
        };

        // Sets the snap grid of the curve from the grid of the editor.
        public abstract void ApplyGrid(EditorCurve editor, CurveEdit curve);

        // The height of the graph for each unit of its width.
        public abstract double Aspect(bool isReadOnly);

        public abstract void DrawGrid(EditorCurve editor, DrawingContext context, CurveEdit curve, Rect box, double thickness);

        public abstract bool HasBands { get; }

        public abstract bool ShowsPlayhead { get; }

        public abstract float ValueAt(IReadOnlyList<CurvePoint> points, float x);

        // True when an Alt press on a segment bends it.
        public abstract bool BendsOnAlt { get; }

        public abstract void GridFiner(EditorCurve editor, CurveEdit curve);

        public abstract void GridCoarser(EditorCurve editor, CurveEdit curve);

        // The step of a point along X for an arrow key.
        public abstract float StepX(CurveEdit curve, KeyEventArgs e);

        private sealed class CurveAxisStrategyTime : CurveAxisStrategy
        {
            private const int Rows = 4;
            private const int BigStepColumns = 4;
            private const double AspectEditable = 0.5;
            private const double AspectReadOnly = 0.25;
            private static readonly int[] CellsPerUnitSteps = { 1, 2, 3, 4, 6, 8 };

            // The snap has one column for each cell of the grid.
            public override void ApplyGrid(EditorCurve editor, CurveEdit curve)
            {
                curve.GridColumns = editor.Grid.Columns;
                curve.GridRows = Rows;
            }

            // A read-only graph takes no input, so it is flatter.
            public override double Aspect(bool isReadOnly)
            {
                if (isReadOnly)
                    return AspectReadOnly;
                return AspectEditable;
            }

            public override void DrawGrid(EditorCurve editor, DrawingContext context, CurveEdit curve, Rect box, double thickness) =>
                editor.DrawBandGrid(context, curve, box, thickness);

            public override bool HasBands => true;

            public override bool ShowsPlayhead => true;

            public override float ValueAt(IReadOnlyList<CurvePoint> points, float x) => CurveEditMath.TimeAt(points, x);

            public override bool BendsOnAlt => true;

            public override void GridFiner(EditorCurve editor, CurveEdit curve)
            {
                var cellsPerUnit = editor.Grid.CellsPerUnit;
                editor.StepCellsPerUnit(CellsPerUnitSteps.FirstOrDefault(step => step > cellsPerUnit, cellsPerUnit));
            }

            public override void GridCoarser(EditorCurve editor, CurveEdit curve)
            {
                var cellsPerUnit = editor.Grid.CellsPerUnit;
                editor.StepCellsPerUnit(CellsPerUnitSteps.LastOrDefault(step => step < cellsPerUnit, cellsPerUnit));
            }

            // X moves by one grid column, or by BigStepColumns with Shift.
            public override float StepX(CurveEdit curve, KeyEventArgs e)
            {
                var columns = 1;
                if (EditorCurve.IsBigStep(e))
                    columns = BigStepColumns;
                return (float)columns / curve.GridColumns;
            }
        }

        private sealed class CurveAxisStrategyValue : CurveAxisStrategy
        {
            private const double AspectSquare = 1;
            private static readonly int[] GridSteps = { 4, 8, 16 };

            public override void ApplyGrid(EditorCurve editor, CurveEdit curve)
            {
            }

            public override double Aspect(bool isReadOnly) => AspectSquare;

            public override void DrawGrid(EditorCurve editor, DrawingContext context, CurveEdit curve, Rect box, double thickness)
            {
                editor.DrawGrid(context, curve, box, thickness);
                editor.DrawDiagonal(context, box, thickness);
            }

            public override bool HasBands => false;

            public override bool ShowsPlayhead => false;

            public override float ValueAt(IReadOnlyList<CurvePoint> points, float x) => CurveEditMath.ToneAt(points, x);

            public override bool BendsOnAlt => false;

            // The grid stays square.
            public override void GridFiner(EditorCurve editor, CurveEdit curve) =>
                editor.SetGrid(curve, GridSteps.FirstOrDefault(step => step > curve.GridColumns, curve.GridColumns));

            public override void GridCoarser(EditorCurve editor, CurveEdit curve) =>
                editor.SetGrid(curve, GridSteps.LastOrDefault(step => step < curve.GridColumns, curve.GridColumns));

            public override float StepX(CurveEdit curve, KeyEventArgs e) => EditorCurve.StepY(e);
        }
    }
}
