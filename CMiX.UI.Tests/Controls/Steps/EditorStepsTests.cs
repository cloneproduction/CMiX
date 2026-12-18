// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Steps
{
    // The step graph: the aspect of the curve editor, one bar for each step, and the brushes of the hover, the press and the current step.
    public class EditorStepsTests
    {
        private const double EditorWidth = 320;
        private const int Precision = 6;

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
    }
}
