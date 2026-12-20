// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number;

using Parts = CMiX.UI.Tests.Support.Parts;

// The text editor of DragValue and SliderCMiX: the commit of a typed value and the end of an edit on detach.
public class NumericInputTests
{
    private static NumericInput StartEdit(double value, bool isInteger)
    {
        var input = new NumericInput { Value = value, Minimum = 0, Maximum = 10, IsInteger = isInteger };
        var panel = new StackPanel();
        panel.Children.Add(input);
        TestWindow.Show(panel);
        input.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        return input;
    }

    private static TextBox EditBox(NumericInput input) => Parts.Find<TextBox>(input, "PART_TextBox");

    [AvaloniaFact]
    public void Commit_IntegerText_RoundsTheValue()
    {
        var input = StartEdit(1, isInteger: true);

        EditBox(input).Text = "2.7";
        input.Commit();

        Assert.Equal(3, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void Commit_TextOutOfRange_ClampsTheValue()
    {
        var input = StartEdit(1, isInteger: false);

        EditBox(input).Text = "25";
        input.Commit();

        Assert.Equal(10, input.Value);
    }

    [AvaloniaFact]
    public void Commit_TextNotANumber_KeepsTheValue()
    {
        var input = StartEdit(4, isInteger: false);

        EditBox(input).Text = "abc";
        input.Commit();

        Assert.Equal(4, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void Commit_Expression_SetsTheResult()
    {
        var input = StartEdit(1, isInteger: false);

        EditBox(input).Text = "2*3";
        input.Commit();

        Assert.Equal(6, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void Commit_ExpressionInAnIntegerField_RoundsTheResult()
    {
        var input = StartEdit(1, isInteger: true);

        EditBox(input).Text = "7/2";
        input.Commit();

        Assert.Equal(4, input.Value);
    }

    [AvaloniaFact]
    public void Commit_ExpressionOutOfRange_ClampsTheResult()
    {
        var input = StartEdit(1, isInteger: false);

        EditBox(input).Text = "25*2";
        input.Commit();

        Assert.Equal(10, input.Value);
    }

    [AvaloniaFact]
    public void Commit_InvalidExpression_RaisesEvaluationFailedAndKeepsTheValue()
    {
        var input = StartEdit(4, isInteger: false);
        var errors = new List<string>();
        input.EvaluationFailed += (_, e) => errors.Add(e.Error);

        EditBox(input).Text = "2*";
        input.Commit();

        Assert.Equal(4, input.Value);
        Assert.False(input.IsEditing);
        var error = Assert.Single(errors);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [AvaloniaFact]
    public void Commit_ValidExpression_RaisesNoEvaluationFailed()
    {
        var input = StartEdit(1, isInteger: false);
        var count = 0;
        input.EvaluationFailed += (_, _) => count++;

        EditBox(input).Text = "2*3";
        input.Commit();

        Assert.Equal(6, input.Value);
        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void Detach_WhileEditing_KeepsTheValueAndStopsEditing()
    {
        var input = StartEdit(4, isInteger: false);
        EditBox(input).Text = "7";
        input.Value = 6;

        ((StackPanel)input.Parent!).Children.Remove(input);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(6, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void EditBox_Text_StartsAtTheSameXAsThePlainTextBox()
    {
        var input = StartEdit(4, isInteger: false);
        var plain = new TextBox { Width = EditBox(input).Bounds.Width, Text = "4" };
        TestWindow.Show(plain);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(TextStartX(plain), TextStartX(EditBox(input)));
    }

    private static double TextStartX(TextBox box)
    {
        var presenter = box.GetVisualDescendants().OfType<TextPresenter>().First();
        return presenter.TranslatePoint(new Point(0, 0), box)!.Value.X;
    }
}
