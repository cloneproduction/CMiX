// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    // The line of the curve is built once and kept while only the playhead moves.
    public class EditorCurveGeometryTests
    {
        private static EditorCurve ShowTimeEditor()
        {
            var editor = new EditorCurve { Curve = CurveEdit.Identity(), Axis = CurveAxis.Time, Width = 300 };
            TestWindow.Show(new Border { Padding = new Thickness(20), Child = editor }, 340, 400);
            TestWindow.Render();
            return editor;
        }

        private static Rect Box(EditorCurve editor) => new(editor.Bounds.Size);

        [AvaloniaFact]
        public void CurveGeometry_AfterAMoveOfThePlayhead_IsTheSameLine()
        {
            var editor = ShowTimeEditor();
            var before = editor.CurveGeometry(editor.Curve!.Points, Box(editor));

            editor.Playhead = 0.5;
            TestWindow.Render();

            Assert.Same(before, editor.CurveGeometry(editor.Curve.Points, Box(editor)));
        }

        [AvaloniaFact]
        public void CurveGeometry_AfterAnEditOfTheCurve_IsANewLine()
        {
            var editor = ShowTimeEditor();
            var before = editor.CurveGeometry(editor.Curve!.Points, Box(editor));

            editor.Curve.Add(0.5f, 0.9f);

            Assert.NotSame(before, editor.CurveGeometry(editor.Curve.Points, Box(editor)));
        }

        [AvaloniaFact]
        public void CurveGeometry_AfterANewSize_IsANewLine()
        {
            var editor = ShowTimeEditor();
            var before = editor.CurveGeometry(editor.Curve!.Points, Box(editor));

            editor.Width = 200;
            TestWindow.Render();

            Assert.NotSame(before, editor.CurveGeometry(editor.Curve.Points, Box(editor)));
        }
    }
}
