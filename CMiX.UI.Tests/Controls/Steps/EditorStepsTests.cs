// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Steps;
using CMiX.UI.KeyHints;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Steps
{
    // The step graph: the aspect of the curve editor, one bar for each step, the brushes of the hover, the press and the current step,
    // the drag, the click and the wheel on a bar, and the menu of a value.
    public class EditorStepsTests
    {
        private const double EditorWidth = 320;
        private const int Precision = 6;
        private const float Near = 0.001f;

        private sealed record Shown(Window Window, EditorSteps Editor);

        private static Shown Show(StepsEdit steps)
        {
            var editor = new EditorSteps { Steps = steps, Width = EditorWidth };
            var card = new StackPanel();
            card.Children.Add(editor);
            var window = TestWindow.Show(new Border { Padding = new Thickness(20), Child = card }, 360, 300);
            TestWindow.Render();
            return new Shown(window, editor);
        }

        // A ramp from 0 up to 1 over the shown steps.
        private static StepsEdit Ramp(int count)
        {
            var steps = new StepsEdit();
            steps.SetCount(count);
            steps.Load(Enumerable.Range(0, count).Select(i => (float)(i + 1) / count).ToArray());
            return steps;
        }

        private static Color? ColorOf(IBrush? brush) => (brush as ISolidColorBrush)?.Color;

        private static void HoverColumn(Shown shown, int index)
        {
            var column = shown.Editor.ColumnBox(index);
            shown.Window.MouseMove(shown.Editor.TranslatePoint(column.Center, shown.Window)!.Value);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Measure_AnyCount_HasTheHeightOfTheTimeAxisOfTheCurveEditor()
        {
            var few = Show(Ramp(4));
            var many = Show(Ramp(64));

            Assert.Equal(EditorWidth, few.Editor.Bounds.Width);
            Assert.Equal(EditorWidth / 2, few.Editor.Bounds.Height);
            Assert.Equal(few.Editor.Bounds.Height, many.Editor.Bounds.Height);
        }

        [AvaloniaTheory]
        [InlineData(16)]
        [InlineData(64)]
        public void BarBox_EachStep_FillsItsColumnFromTheBottomToItsValue(int count)
        {
            var steps = Ramp(count);
            var shown = Show(steps);
            var inset = Tokens.Get<double>("OutlineStrokeThickness");
            var height = shown.Editor.Bounds.Height;
            var columnWidth = EditorWidth / count;

            for (var index = 0; index < count; index++)
            {
                var column = shown.Editor.ColumnBox(index);
                Assert.Equal(index * columnWidth, column.Left, Precision);
                Assert.Equal(columnWidth, column.Width, Precision);

                var bar = shown.Editor.BarBox(index);
                Assert.Equal(column.Left + inset, bar.Left, Precision);
                Assert.Equal(columnWidth - 2 * inset, bar.Width, Precision);
                Assert.Equal(height, bar.Bottom, Precision);
                Assert.Equal(steps.Values[index] * height, bar.Height, Precision);
            }
        }

        [AvaloniaFact]
        public void BarBox_Bipolar_GrowsFromTheMiddleLine()
        {
            var steps = new StepsEdit();
            steps.Load(new[] { 0.75f, 0.25f, 0.5f });
            var shown = Show(steps);
            shown.Editor.IsBipolar = true;
            var middle = shown.Editor.Bounds.Height / 2;
            var quarter = shown.Editor.Bounds.Height / 4;

            var up = shown.Editor.BarBox(0);
            Assert.Equal(middle - quarter, up.Top, Precision);
            Assert.Equal(middle, up.Bottom, Precision);

            var down = shown.Editor.BarBox(1);
            Assert.Equal(middle, down.Top, Precision);
            Assert.Equal(middle + quarter, down.Bottom, Precision);

            Assert.Equal(0, shown.Editor.BarBox(2).Height, Precision);
        }

        [AvaloniaFact]
        public void BarBrush_AtRest_IsTheFillOfASliderAndTheColumnShowsTheGraph()
        {
            var shown = Show(Ramp(16));

            Assert.Equal(Tokens.Color("SliderFillBrush"), ColorOf(shown.Editor.BarBrush(3)));
            Assert.Null(shown.Editor.ColumnBrush(3));
        }

        [AvaloniaFact]
        public void PointerMove_OverAColumn_LightsTheColumnAndItsBarAsTheHoverOfASlider()
        {
            var shown = Show(Ramp(16));

            HoverColumn(shown, 3);

            Assert.Equal(3, shown.Editor.HoveredIndex);
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), ColorOf(shown.Editor.ColumnBrush(3)));
            Assert.Equal(Tokens.Color("SliderFillHoverBrush"), ColorOf(shown.Editor.BarBrush(3)));
            Assert.Null(shown.Editor.ColumnBrush(4));
            Assert.Equal(Tokens.Color("SliderFillBrush"), ColorOf(shown.Editor.BarBrush(4)));
        }

        [AvaloniaFact]
        public void PointerMove_OutOfTheGraph_LightsNoColumn()
        {
            var shown = Show(Ramp(16));
            HoverColumn(shown, 3);

            shown.Window.MouseMove(new Point(1, 1));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(-1, shown.Editor.HoveredIndex);
            Assert.Null(shown.Editor.ColumnBrush(3));
        }

        [AvaloniaFact]
        public void PressedIndex_Set_DrawsTheColumnAndTheBarAsAPressedSlider()
        {
            var shown = Show(Ramp(16));

            shown.Editor.PressedIndex = 5;

            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), ColorOf(shown.Editor.ColumnBrush(5)));
            Assert.Equal(Tokens.Color("SliderFillPressedBrush"), ColorOf(shown.Editor.BarBrush(5)));
        }

        [AvaloniaFact]
        public void Playhead_InAStep_LightsTheBarOfThatStepOnly()
        {
            var shown = Show(Ramp(16));

            shown.Editor.Playhead = 2.5 / 16;

            Assert.Equal(Tokens.Color("TextMutedBrush"), ColorOf(shown.Editor.BarBrush(2)));
            Assert.Null(shown.Editor.ColumnBrush(2));
            Assert.Equal(Tokens.Color("SliderFillBrush"), ColorOf(shown.Editor.BarBrush(3)));
        }

        [AvaloniaFact]
        public void Playhead_NaN_LightsNoBar()
        {
            var shown = Show(Ramp(16));

            Assert.All(Enumerable.Range(0, 16), index => Assert.Equal(Tokens.Color("SliderFillBrush"), ColorOf(shown.Editor.BarBrush(index))));
        }

        // The drawings of one Render of the editor.
        private static GeometryDrawing[] DrawingsOf(EditorSteps editor)
        {
            var group = new DrawingGroup();
            using (var context = group.Open())
                editor.Render(context);
            return group.Children.OfType<GeometryDrawing>().ToArray();
        }

        private static GeometryDrawing[] StrokedWith(GeometryDrawing[] drawings, string brushKey) =>
            drawings.Where(drawing => ColorOf(drawing.Pen?.Brush) == Tokens.Color(brushKey)).ToArray();

        [AvaloniaFact]
        public void ColumnOutlinePen_TheActiveBar_HasTheActiveOutlineAndAnotherBarHasNone()
        {
            var steps = Ramp(16);
            var shown = Show(steps);

            steps.Select(5);

            var pen = shown.Editor.ColumnOutlinePen(5);
            Assert.NotNull(pen);
            Assert.Equal(Tokens.Color("OutlineActiveBrush"), ColorOf(pen!.Brush));
            Assert.Equal(Tokens.Get<double>("OutlineStrokeThickness"), pen.Thickness);
            Assert.Null(shown.Editor.ColumnOutlinePen(4));
        }

        [AvaloniaFact]
        public void Select_AnotherBar_MovesTheOutlineToItsColumn()
        {
            var steps = Ramp(16);
            var shown = Show(steps);
            steps.Select(5);

            var before = Assert.Single(StrokedWith(DrawingsOf(shown.Editor), "OutlineActiveBrush"));
            steps.Select(9);
            var after = Assert.Single(StrokedWith(DrawingsOf(shown.Editor), "OutlineActiveBrush"));

            Assert.True(shown.Editor.ColumnBox(5).Contains(before.Geometry!.Bounds));
            Assert.True(shown.Editor.ColumnBox(9).Contains(after.Geometry!.Bounds));
            Assert.Null(shown.Editor.ColumnOutlinePen(5));
        }

        [AvaloniaFact]
        public void Render_SixteenSteps_DrawsACellLineBetweenTheStepsAndFourRows()
        {
            var shown = Show(Ramp(16));

            var lines = StrokedWith(DrawingsOf(shown.Editor), "OutlinePanelBrush").Select(drawing => drawing.Geometry!.Bounds).ToArray();

            Assert.Equal(15, lines.Count(line => line.Width == 0));
            Assert.Equal(3, lines.Count(line => line.Height == 0));
        }

        // Every bar at the same value.
        private static StepsEdit Flat(float value)
        {
            var steps = new StepsEdit();
            steps.Load(Enumerable.Repeat(value, StepsEdit.ValueCount).ToArray());
            return steps;
        }

        // The place in the window at the middle of a column, at a part of the height from the bottom.
        private static Point At(Shown shown, int index, double height)
        {
            var column = shown.Editor.ColumnBox(index);
            var y = column.Bottom - height * column.Height;
            return shown.Editor.TranslatePoint(new Point(column.Center.X, y), shown.Window)!.Value;
        }

        private static void Hold(Shown shown, Point at)
        {
            shown.Window.MouseMove(at);
            shown.Window.MouseDown(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static void MoveTo(Shown shown, Point to, RawInputModifiers modifiers)
        {
            shown.Window.MouseMove(to, RawInputModifiers.LeftMouseButton | modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        private static void MoveTo(Shown shown, Point to) => MoveTo(shown, to, RawInputModifiers.None);

        private static void Release(Shown shown, Point at)
        {
            shown.Window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static string[] WordsOf(EditorSteps editor) => KeyHintSource.GetHints(editor)!.Select(hint => hint.Words).ToArray();

        [AvaloniaFact]
        public void Drag_UpByHalfTheHeight_AddsAHalfToThePressedBar()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            Hold(shown, At(shown, 3, 0.1));
            Assert.Equal(0.25f, steps.Values[3], Near);
            MoveTo(shown, At(shown, 3, 0.35));
            MoveTo(shown, At(shown, 3, 0.6));
            Assert.Equal(3, shown.Editor.PressedIndex);
            Release(shown, At(shown, 3, 0.6));

            Assert.Equal(0.75f, steps.Values[3], Near);
            Assert.Equal(-1, shown.Editor.PressedIndex);
        }

        [AvaloniaFact]
        public void Drag_WithShift_AddsATenthOfTheMove()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            Hold(shown, At(shown, 3, 0.1));
            MoveTo(shown, At(shown, 3, 0.6), RawInputModifiers.Shift);
            Release(shown, At(shown, 3, 0.6));

            Assert.Equal(0.3f, steps.Values[3], Near);
        }

        [AvaloniaFact]
        public void Drag_WithCtrl_SnapsToATenth()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            Hold(shown, At(shown, 3, 0.1));
            MoveTo(shown, At(shown, 3, 0.22), RawInputModifiers.Control);
            Release(shown, At(shown, 3, 0.22));

            Assert.Equal(0.4f, steps.Values[3], Near);
        }

        [AvaloniaFact]
        public void Drag_OverOtherBars_ChangesOnlyThePressedBar()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            Hold(shown, At(shown, 3, 0.1));
            MoveTo(shown, At(shown, 5, 0.35));
            MoveTo(shown, At(shown, 8, 0.6));
            Release(shown, At(shown, 8, 0.6));

            Assert.Equal(0.75f, steps.Values[3], Near);
            Assert.All(Enumerable.Range(0, 16).Where(index => index != 3), index => Assert.Equal(0.25f, steps.Values[index]));
        }

        [AvaloniaFact]
        public void RightPress_DuringADrag_PutsTheValueBack()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            Hold(shown, At(shown, 3, 0.1));
            MoveTo(shown, At(shown, 3, 0.6));
            Assert.Equal(0.75f, steps.Values[3], Near);
            var at = At(shown, 3, 0.6);
            shown.Window.MouseDown(at, MouseButton.Right);
            shown.Window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            MoveTo(shown, At(shown, 3, 0.9));
            Release(shown, At(shown, 3, 0.9));

            Assert.Equal(0.25f, steps.Values[3]);
            Assert.Equal(-1, shown.Editor.PressedIndex);
        }

        [AvaloniaFact]
        public void Click_OnABar_SelectsItAndKeepsItsValue()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            Hold(shown, At(shown, 5, 0.8));
            Release(shown, At(shown, 5, 0.8));

            Assert.Equal(5, steps.ActiveIndex);
            Assert.Equal(0.25f, steps.Values[5]);
        }

        [AvaloniaFact]
        public void CtrlWheel_OverABar_StepsItsValue()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);
            var at = At(shown, 2, 0.5);

            shown.Window.MouseMove(at);
            shown.Window.MouseWheel(at, new Vector(0, 1), RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0.26f, steps.Values[2], Near);

            shown.Window.MouseWheel(at, new Vector(0, -1), RawInputModifiers.Control);
            shown.Window.MouseWheel(at, new Vector(0, -1), RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0.24f, steps.Values[2], Near);
            Assert.Equal(0.25f, steps.Values[3]);
        }

        [AvaloniaFact]
        public void Wheel_WithoutCtrl_KeepsTheValue()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);
            var at = At(shown, 2, 0.5);

            shown.Window.MouseMove(at);
            shown.Window.MouseWheel(at, new Vector(0, 1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0.25f, steps.Values[2]);
        }

        [AvaloniaFact]
        public void Hints_Idle_ShowTheActionsOnABar()
        {
            var editor = new EditorSteps();

            Assert.Equal(new[] { "change", "paint", "select", "step", "menu" }, WordsOf(editor));
            Assert.Equal(new[] { ValueKeyHints.Drag, "Alt+Drag", ValueKeyHints.Click, ValueKeyHints.CtrlWheel, ValueKeyHints.RightClick },
                KeyHintSource.GetHints(editor)!.SelectMany(hint => hint.Keys));
        }

        [AvaloniaFact]
        public void Drag_ABar_ShowsTheDragHintsUntilTheRelease()
        {
            var shown = Show(Flat(0.25f));

            Hold(shown, At(shown, 3, 0.1));
            MoveTo(shown, At(shown, 3, 0.3));
            var during = KeyHintSource.GetHints(shown.Editor)!;
            Release(shown, At(shown, 3, 0.3));

            Assert.Equal(new[] { "fine", "snap", "cancel" }, during.Select(hint => hint.Words));
            Assert.Equal(new[] { ValueKeyHints.Shift, ValueKeyHints.Ctrl, ValueKeyHints.RightClick, ValueKeyHints.Escape },
                during.SelectMany(hint => hint.Keys));
            Assert.Equal(new[] { "change", "paint", "select", "step", "menu" }, WordsOf(shown.Editor));
        }

        private static void HoldWithAlt(Shown shown, Point at)
        {
            shown.Window.MouseMove(at);
            shown.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Alt);
            Dispatcher.UIThread.RunJobs();
        }

        // Alt and a press on bar 3, then a move over bars 4, 5 and 6, all at a part of the height from the bottom.
        private static void PaintFourBars(Shown shown, double height)
        {
            HoldWithAlt(shown, At(shown, 3, height));
            for (var index = 4; index <= 6; index++)
                MoveTo(shown, At(shown, index, height), RawInputModifiers.Alt);
        }

        private static void AssertBars(StepsEdit steps, int first, int last, float painted)
        {
            for (var index = 0; index < 16; index++)
            {
                var expected = 0.25f;
                if (index >= first && index <= last)
                    expected = painted;
                Assert.Equal(expected, steps.Values[index], Near);
            }
        }

        [AvaloniaFact]
        public void Paint_WithAltOverFourBars_SetsTheFourBarsToTheHeightOfThePointer()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            HoldWithAlt(shown, At(shown, 3, 0.6));
            Assert.Equal(0.6f, steps.Values[3], Near);
            for (var index = 4; index <= 6; index++)
                MoveTo(shown, At(shown, index, 0.6), RawInputModifiers.Alt);
            var during = WordsOf(shown.Editor);
            Release(shown, At(shown, 6, 0.6));

            AssertBars(steps, 3, 6, 0.6f);
            Assert.Equal(new[] { "cancel" }, during);
            Assert.Equal(new[] { "change", "paint", "select", "step", "menu" }, WordsOf(shown.Editor));
            Assert.Equal(-1, shown.Editor.PressedIndex);
        }

        [AvaloniaFact]
        public void Paint_AFastMoveOverSkippedColumns_SetsTheSkippedBars()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            HoldWithAlt(shown, At(shown, 3, 0.6));
            MoveTo(shown, At(shown, 8, 0.6), RawInputModifiers.Alt);
            Release(shown, At(shown, 8, 0.6));

            AssertBars(steps, 3, 8, 0.6f);
        }

        // Counts the drag handles that the undo host gives, and how each one ends.
        private sealed class CountedDrag : IValueDrag
        {
            public int Commits { get; private set; }
            public int Cancels { get; private set; }

            public void Dispose() => Commits++;

            public void Cancel() => Cancels++;
        }

        [AvaloniaFact]
        public void Paint_OverFourBars_IsOneDragHandle()
        {
            var saved = ValueDragSource.BeginDragHandler;
            var handles = new System.Collections.Generic.List<CountedDrag>();
            ValueDragSource.BeginDragHandler = _ =>
            {
                var handle = new CountedDrag();
                handles.Add(handle);
                return handle;
            };
            try
            {
                var shown = Show(Flat(0.25f));
                shown.Editor.DataContext = new object();

                PaintFourBars(shown, 0.6);
                Release(shown, At(shown, 6, 0.6));

                var handle = Assert.Single(handles);
                Assert.Equal(1, handle.Commits);
                Assert.Equal(0, handle.Cancels);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void RightPress_DuringAPaint_PutsTheFourBarsBack()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            PaintFourBars(shown, 0.6);
            AssertBars(steps, 3, 6, 0.6f);
            var at = At(shown, 6, 0.6);
            shown.Window.MouseDown(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            shown.Window.MouseUp(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            MoveTo(shown, At(shown, 9, 0.9));
            Release(shown, At(shown, 9, 0.9));

            AssertBars(steps, 0, -1, 0.25f);
            Assert.Equal(-1, shown.Editor.PressedIndex);
            Assert.NotEqual(true, shown.Editor.ContextMenu?.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_DuringAPaint_PutsTheFourBarsBack()
        {
            var steps = Flat(0.25f);
            var shown = Show(steps);

            PaintFourBars(shown, 0.6);
            shown.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();
            MoveTo(shown, At(shown, 9, 0.9));
            Release(shown, At(shown, 9, 0.9));

            AssertBars(steps, 0, -1, 0.25f);
            Assert.Equal(-1, shown.Editor.PressedIndex);
        }

        // Values that are not short as text: a copy must keep each bit.
        private static StepsEdit Sevenths()
        {
            var steps = new StepsEdit();
            steps.Load(Enumerable.Range(0, StepsEdit.ValueCount).Select(i => i % 8 / 7f).ToArray());
            return steps;
        }

        private static readonly StepPatternPreset[] TwoPresets =
        {
            new("Flat", Enumerable.Repeat(0.5f, StepsEdit.ValueCount).ToArray()),
            new("Alternate", Enumerable.Range(0, StepsEdit.ValueCount).Select(i => (float)((i + 1) % 2)).ToArray()),
        };

        // The editor has a reset command and two presets, so it has the menu of a value.
        private static Shown ShowWithMenu(StepsEdit steps)
        {
            var shown = Show(steps);
            shown.Editor.ResetCommand = new RelayCommand(() => { });
            shown.Editor.Presets = TwoPresets;
            Dispatcher.UIThread.RunJobs();
            return shown;
        }

        [AvaloniaFact]
        public void CopyPaste_APattern_GivesTheSameValues()
        {
            var source = Sevenths();
            var target = Flat(0.25f);
            IValueText from = Show(source).Editor;
            IValueText to = Show(target).Editor;

            var text = from.CopyValueText();
            Assert.True(to.CanPasteValueText(text));
            to.PasteValueText(text);

            Assert.Equal(source.Values, target.Values);
        }

        public static TheoryData<string?> BadTexts()
        {
            var values = Enumerable.Repeat("0.5", StepsEdit.ValueCount).ToArray();
            var outOfRange = values.ToArray();
            outOfRange[3] = "1.5";
            var notANumber = values.ToArray();
            notANumber[3] = "NaN";
            var word = values.ToArray();
            word[3] = "high";
            return new TheoryData<string?>
            {
                null,
                "",
                "0.5",
                string.Join(';', values.Skip(1)),
                string.Join(';', values.Append("0.5")),
                string.Join(';', outOfRange),
                string.Join(';', notANumber),
                string.Join(';', word),
            };
        }

        [AvaloniaTheory]
        [MemberData(nameof(BadTexts))]
        public void Paste_BadText_KeepsTheValues(string? text)
        {
            var steps = Sevenths();
            var before = steps.Values.ToArray();
            IValueText editor = Show(steps).Editor;

            Assert.False(editor.CanPasteValueText(text));
            editor.PasteValueText(text);

            Assert.Equal(before, steps.Values);
        }

        [AvaloniaFact]
        public void LoadPreset_TheSecondPreset_LoadsItsValues()
        {
            var steps = Flat(0.25f);
            IValuePresets editor = ShowWithMenu(steps).Editor;

            Assert.Equal(new[] { "Flat", "Alternate" }, editor.PresetNames());
            editor.LoadPreset(1);

            Assert.Equal(TwoPresets[1].Values, steps.Values);
        }

        [AvaloniaFact]
        public void RightPress_WithNoDrag_OpensTheMenuWithCopyPasteAndThePresets()
        {
            var shown = ShowWithMenu(Flat(0.25f));
            var at = At(shown, 3, 0.5);

            shown.Window.MouseMove(at);
            shown.Window.MouseDown(at, MouseButton.Right);
            shown.Window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            var menu = shown.Editor.ContextMenu!;
            Assert.True(menu.IsOpen);
            var headers = menu.Items.OfType<MenuItem>().Select(item => item.Header).ToArray();
            Assert.Equal(new object[] { "Reset", "-", "Copy", "Paste", "-", "Flat", "Alternate" }, headers);
            menu.Close();
        }

        [AvaloniaFact]
        public void RightPress_DuringADrag_OpensNoMenu()
        {
            var shown = ShowWithMenu(Flat(0.25f));

            Hold(shown, At(shown, 3, 0.1));
            MoveTo(shown, At(shown, 3, 0.6));
            var at = At(shown, 3, 0.6);
            shown.Window.MouseDown(at, MouseButton.Right);
            shown.Window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            Release(shown, at);

            Assert.Null(shown.Editor.ContextMenu);
        }

        [AvaloniaFact]
        public void RightPress_DuringAPaint_OpensNoMenu()
        {
            var shown = ShowWithMenu(Flat(0.25f));

            PaintFourBars(shown, 0.6);
            var at = At(shown, 6, 0.6);
            shown.Window.MouseDown(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            shown.Window.MouseUp(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Release(shown, at);

            Assert.Null(shown.Editor.ContextMenu);
        }
    }
}
