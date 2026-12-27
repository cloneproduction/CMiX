// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
    private static NumericInput StartEdit(double value, NumberKind kind)
    {
        var input = new NumericInput { Value = value, Minimum = 0, Maximum = 10, Kind = kind };
        var panel = new StackPanel();
        panel.Children.Add(input);
        TestWindow.Show(panel);
        input.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        return input;
    }

    private static TextBox EditBox(NumericInput input) => Parts.Find<TextBox>(input, "PART_TextBox");

    [AvaloniaFact]
    public void IsEditing_EachKind_StartsWithTheTextOfTheKind()
    {
        CultureScope.Run("en-US", () =>
        {
            Assert.Equal("7.400", EditBox(StartEdit(7.4, NumberKind.Decimal)).Text);
            Assert.Equal("7", EditBox(StartEdit(7.4, NumberKind.Integer)).Text);
        });
    }

    [AvaloniaFact]
    public void Commit_IntegerText_RoundsTheValue()
    {
        var input = StartEdit(1, NumberKind.Integer);

        EditBox(input).Text = "2.7";
        input.Commit();

        Assert.Equal(3, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void Commit_TextOutOfRange_ClampsTheValue()
    {
        var input = StartEdit(1, NumberKind.Decimal);

        EditBox(input).Text = "25";
        input.Commit();

        Assert.Equal(10, input.Value);
    }

    [AvaloniaFact]
    public void Commit_TextNotANumber_KeepsTheValue()
    {
        var input = StartEdit(4, NumberKind.Decimal);

        EditBox(input).Text = "abc";
        input.Commit();

        Assert.Equal(4, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void Commit_Expression_SetsTheResult()
    {
        var input = StartEdit(1, NumberKind.Decimal);

        EditBox(input).Text = "2*3";
        input.Commit();

        Assert.Equal(6, input.Value);
        Assert.False(input.IsEditing);
    }

    [AvaloniaFact]
    public void Commit_ExpressionInAnIntegerField_RoundsTheResult()
    {
        var input = StartEdit(1, NumberKind.Integer);

        EditBox(input).Text = "7/2";
        input.Commit();

        Assert.Equal(4, input.Value);
    }

    [AvaloniaFact]
    public void Commit_ExpressionOutOfRange_ClampsTheResult()
    {
        var input = StartEdit(1, NumberKind.Decimal);

        EditBox(input).Text = "25*2";
        input.Commit();

        Assert.Equal(10, input.Value);
    }

    [AvaloniaFact]
    public void Commit_InvalidExpression_RaisesEvaluationFailedAndKeepsTheValue()
    {
        var input = StartEdit(4, NumberKind.Decimal);
        var errors = new List<string>();
        input.AddHandler(NumericInput.EvaluationFailedEvent, (_, e) => errors.Add(e.Error));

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
        var input = StartEdit(1, NumberKind.Decimal);
        var count = 0;
        input.AddHandler(NumericInput.EvaluationFailedEvent, (_, _) => count++);

        EditBox(input).Text = "2*3";
        input.Commit();

        Assert.Equal(6, input.Value);
        Assert.Equal(0, count);
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("  ")]
    public void Commit_EmptyText_RaisesNoEvaluationFailedAndKeepsTheValue(string text)
    {
        var input = StartEdit(4, NumberKind.Decimal);
        var count = 0;
        input.AddHandler(NumericInput.EvaluationFailedEvent, (_, _) => count++);

        EditBox(input).Text = text;
        input.Commit();

        Assert.Equal(4, input.Value);
        Assert.False(input.IsEditing);
        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void Detach_WhileEditing_KeepsTheValueAndStopsEditing()
    {
        var input = StartEdit(4, NumberKind.Decimal);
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
        var input = StartEdit(4, NumberKind.Decimal);
        var plain = new TextBox { Width = EditBox(input).Bounds.Width, Text = "4" };
        TestWindow.Show(plain);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(TextStartX(plain), TextStartX(EditBox(input)));
    }

    // A click on the value of a DragValue opens the edit box with all the text selected.
    private static TextBox OpenEditWithAClick()
    {
        var drag = new DragValue { Width = 200, Height = 30, Value = 1 };
        var window = TestWindow.ShowWithoutClips(drag, 300, 100);
        PointerInput.Click(window, PointerInput.CenterOf(window, Parts.Find<Border>(drag, "borderValueDisplay")));
        return EditBox(Parts.Find<NumericInput>(drag, "numericInput"));
    }

    private static Window WindowOf(TextBox box) => (Window)TopLevel.GetTopLevel(box)!;

    // A left press and a release on the text of the box, with the click count of the press.
    private static void PressText(TextBox box, double x, int clickCount) => DragText(box, x, clickCount);

    // A left press on the text of the box, a move to each x with the button down, and a release at the last point.
    private static void DragText(TextBox box, double x, int clickCount, params double[] path)
    {
        var window = WindowOf(box);
        var presenter = TextOf(box);
        var at = TextPoint(window, presenter, x);
        var pointer = PointerInput.NewPointer();
        presenter.RaiseEvent(new PointerPressedEventArgs(presenter, pointer, window, at, 0,
            new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None, clickCount));
        Dispatcher.UIThread.RunJobs();
        foreach (var pathX in path)
        {
            at = TextPoint(window, presenter, pathX);
            PointerInput.Move(presenter, pointer, at, window, buttons: RawInputModifiers.LeftMouseButton);
        }

        PointerInput.Release(presenter, pointer, at, window);
    }

    private static TextPresenter TextOf(TextBox box) => box.GetVisualDescendants().OfType<TextPresenter>().First();

    private static Point TextPoint(Window window, TextPresenter presenter, double x) =>
        presenter.TranslatePoint(new Point(x, presenter.Bounds.Height / 2), window)!.Value;

    private static double RightOfTheText(TextBox box) => TextOf(box).Bounds.Width - 1;

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(2)]
    public void SecondPress_AfterTheOpeningClick_PlacesTheCursor(int clickCount)
    {
        var box = OpenEditWithAClick();
        Assert.Equal("1.000", box.SelectedText);

        PressText(box, RightOfTheText(box), clickCount);

        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(5, box.SelectionEnd);
        Assert.Equal(5, box.CaretIndex);
    }

    [AvaloniaFact]
    public void SecondPress_ThenMove_KeepsTheCursorWithNoSelection()
    {
        var box = OpenEditWithAClick();
        var right = RightOfTheText(box);

        DragText(box, right, 2, right - 1, right - 4);

        Assert.Equal("", box.SelectedText);
        Assert.Equal(5, box.CaretIndex);
        Assert.True(box.IsFocused);
    }

    [AvaloniaFact]
    public void DoubleClick_WithNoSelection_SelectsAWord()
    {
        var box = OpenEditWithAClick();
        PressText(box, 1, clickCount: 1);
        Assert.Equal("", box.SelectedText);

        PressText(box, 1, clickCount: 2);

        Assert.Equal("1", box.SelectedText);
    }

    private static double TextStartX(TextBox box)
    {
        var presenter = TextOf(box);
        return presenter.TranslatePoint(new Point(0, 0), box)!.Value.X;
    }
}
