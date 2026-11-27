// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The text editor of DragValue and SliderCMiX: the commit of a typed value and the end of an edit on detach.
    public class NumericInputTests
    {
        private static NumericInput StartEdit(StackPanel panel, double value, bool isInteger)
        {
            var input = new NumericInput { Value = value, Minimum = 0, Maximum = 10, IsInteger = isInteger };
            panel.Children.Add(input);
            TestWindow.Show(panel);
            input.IsEditing = true;
            Dispatcher.UIThread.RunJobs();
            return input;
        }

        private static TextBox EditBox(NumericInput input) =>
            input.GetVisualDescendants().OfType<TextBox>().First(box => box.Name == "PART_TextBox");

        [AvaloniaFact]
        public void Commit_IntegerText_RoundsTheValue()
        {
            var input = StartEdit(new StackPanel(), 1, isInteger: true);

            EditBox(input).Text = "2.7";
            input.Commit();

            Assert.Equal(3, input.Value);
            Assert.False(input.IsEditing);
        }

        [AvaloniaFact]
        public void Commit_TextOutOfRange_ClampsTheValue()
        {
            var input = StartEdit(new StackPanel(), 1, isInteger: false);

            EditBox(input).Text = "25";
            input.Commit();

            Assert.Equal(10, input.Value);
        }

        [AvaloniaFact]
        public void Commit_TextNotANumber_KeepsTheValue()
        {
            var input = StartEdit(new StackPanel(), 4, isInteger: false);

            EditBox(input).Text = "abc";
            input.Commit();

            Assert.Equal(4, input.Value);
            Assert.False(input.IsEditing);
        }

        [AvaloniaFact]
        public void Detach_WhileEditing_RestoresTheValueAndStopsEditing()
        {
            var panel = new StackPanel();
            var input = StartEdit(panel, 4, isInteger: false);
            EditBox(input).Text = "7";
            input.Value = 6;

            panel.Children.Remove(input);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(4, input.Value);
            Assert.False(input.IsEditing);
        }
    }
}
