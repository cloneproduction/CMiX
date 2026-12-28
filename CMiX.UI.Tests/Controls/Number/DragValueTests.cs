using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number;

using Parts = CMiX.UI.Tests.Support.Parts;

// The defaults and the steps of DragValue and DragValueInteger, the two way binding and Reset All.
// The drag steps have one source. DragSpeedTests checks the keys of a drag.
public class DragValueTests
{
    // DragValueInteger is a DragValue that starts as a whole number editor. It takes the same bindings.

    [AvaloniaFact]
    public void DragValueInteger_StartsAsWholeNumbers_WithStepsOfOne()
    {
        var box = new DragValueInteger();

        Assert.Same(NumberKind.Integer, box.Kind);
        Assert.Equal(1.0, box.SmallChange);
        Assert.Equal(1.0, box.LargeChange);
        Assert.Equal(-10000.0, box.Minimum);
        Assert.Equal(10000.0, box.Maximum);
    }

    [AvaloniaFact]
    public void DragValue_IsNotAWholeNumberEditor_ByDefault()
    {
        var drag = new DragValue();

        Assert.Same(NumberKind.Decimal, drag.Kind);
        Assert.Equal(DragValue.DefaultSmallChange, drag.SmallChange);
    }

    [AvaloniaFact]
    public void Kind_SetValue_Throws() =>
        Assert.Throws<ArgumentException>(() => new DragValue().SetValue(DragValue.KindProperty, NumberKind.Integer));

    private static NumericInput EditBoxOf(DragValue drag)
    {
        TestWindow.Show(drag, 300, 100);
        return Parts.Find<NumericInput>(drag, "numericInput");
    }

    [AvaloniaFact]
    public void Show_ADragValue_GivesItsKindToTheEditBox() =>
        Assert.Same(NumberKind.Decimal, EditBoxOf(new DragValue()).Kind);

    [AvaloniaFact]
    public void Show_ADragValueInteger_GivesItsKindToTheEditBox() =>
        Assert.Same(NumberKind.Integer, EditBoxOf(new DragValueInteger()).Kind);

    [AvaloniaFact]
    public void DragValueInteger_BoundToAModel_FollowsItBothWays()
    {
        var model = new NumberValue(4);
        var box = new DragValueInteger { DataContext = model };
        box.Bind(DragValue.ValueProperty, new Binding("Value", BindingMode.TwoWay));
        TestWindow.Show(box, 300, 100);

        model.Value += 7;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(model.Value, box.Value);

        box.Value += 3;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(box.Value, model.Value);
    }

    [AvaloniaTheory]
    [InlineData(nameof(DragValue.Maximum))]
    [InlineData(nameof(DragValue.Minimum))]
    [InlineData(nameof(DragValue.SmallChange))]
    [InlineData(nameof(DragValue.LargeChange))]
    public void Limit_BoundWithTheDefaultMode_ReadsTheSourceAndDoesNotWriteIt(string name)
    {
        var model = new NumberValue(4);
        var box = new DragValue { DataContext = model };
        var limit = (StyledProperty<double>)AvaloniaPropertyRegistry.Instance.FindRegistered(box, name)!;
        box.Bind(limit, new Binding("Value"));
        TestWindow.Show(box, 300, 100);

        model.Value = 5;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(5, box.GetValue(limit));

        box.SetCurrentValue(limit, 7);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(5, model.Value);
    }

    [AvaloniaFact]
    public void TheMenu_HasResetAll_OnlyWhileTheCommandIsSet()
    {
        var ran = "";
        var box = new DragValueInteger
        {
            ResetCommand = new RelayCommand(() => ran += "reset"),
            ResetAllCommand = new RelayCommand(() => ran += "all")
        };
        TestWindow.Show(box, 300, 100);

        var resets = ContextMenuRequest.Open(box)!.Items.OfType<MenuItem>().Where(i => i.Header is string h && h.StartsWith("Reset")).ToList();
        Assert.Equal(new object?[] { "Reset", "Reset All" }, resets.Select(i => i.Header).ToList());

        MenuEntries.Click(resets.Last());
        Assert.Equal("all", ran);

        box.ResetAllCommand = null!;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new object?[] { "Reset" }, ContextMenuRequest.Open(box)!.Items.OfType<MenuItem>().Where(i => i.Header is string h && h.StartsWith("Reset")).Select(i => i.Header).ToList());
    }

    // A right press ends the edit with a cancel and opens no menu. A left press outside the edit box commits.

    private static DragValue NewEditedDragValue(Control other, out Window window)
    {
        var drag = new DragValue { Width = 200, Height = 30, Value = 4, ResetCommand = new RelayCommand(() => { }) };
        window = TestWindow.ShowWithoutClips(new StackPanel { Children = { drag, other } }, 300, 200);
        drag.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        Parts.Find<TextBox>(drag, "PART_TextBox").Text = "7";
        return drag;
    }

    [AvaloniaFact]
    public void RightPress_OutsideInEditMode_CancelsTheTextAndOpensNoMenu()
    {
        var other = new Border
        {
            Width = 100,
            Height = 30,
            Background = Brushes.Gray,
            ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Other" } } },
        };
        var drag = NewEditedDragValue(other, out var window);

        PointerInput.Click(window, other, MouseButton.Right);

        Assert.False(drag.IsEditing);
        Assert.Equal(4, drag.Value);
        Assert.False(other.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void RightPress_OnItInEditMode_CancelsAndOpensNoResetMenu()
    {
        var drag = NewEditedDragValue(new Border(), out var window);

        PointerInput.Click(window, drag, MouseButton.Right);

        Assert.False(drag.IsEditing);
        Assert.Equal(4, drag.Value);
        Assert.Null(drag.ContextMenu);
    }

    [AvaloniaFact]
    public void RightPress_OnItNotEditing_OpensTheResetMenu()
    {
        var drag = new DragValue { Width = 200, Height = 30, ResetCommand = new RelayCommand(() => { }) };
        var window = TestWindow.ShowWithoutClips(drag, 300, 200);

        PointerInput.Click(window, drag, MouseButton.Right);

        Assert.True(drag.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void LeftPress_OnTheTrailingButtonInEditMode_CommitsTheText()
    {
        var button = new Button { Content = "Assign" };
        var drag = new DragValue { Width = 200, Height = 30, Value = 4, TrailingContent = button };
        TestWindow.ShowWithoutClips(drag, 300, 200);
        drag.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        Parts.Find<TextBox>(drag, "PART_TextBox").Text = "7";

        PointerInput.Click((Window)TopLevel.GetTopLevel(drag)!, button, MouseButton.Left);

        Assert.False(drag.IsEditing);
        Assert.Equal(7, drag.Value);
    }

    // The drag steps have one source. The step of the + and - buttons is smaller than the step of a pixel of drag.

    [AvaloniaFact]
    public void DragValue_ButtonStep_IsSmallerThanTheDragStep()
    {
        var drag = new DragValue();

        Assert.Equal(DragValue.DefaultLargeChange, drag.LargeChange);
        Assert.Equal(DragValue.DefaultSmallChange, drag.SmallChange);
        Assert.True(drag.SmallChange < drag.LargeChange);
    }

    [AvaloniaFact]
    public void RangeValue_BothSides_HaveTheLimitsAndTheStepsOfADragValue()
    {
        var plain = new DragValue();
        var range = new RangeValue();
        TestWindow.Show(range, 400, 100);

        var sides = range.GetVisualDescendants().OfType<DragValue>().ToList();

        Assert.Equal(2, sides.Count);
        Assert.All(sides, side =>
        {
            Assert.Equal(plain.Minimum, side.Minimum);
            Assert.Equal(plain.Maximum, side.Maximum);
            Assert.Equal(plain.SmallChange, side.SmallChange);
            Assert.Equal(plain.LargeChange, side.LargeChange);
        });
    }

    // The themes share one template and draw the value as DisplayText. DragValueInlineCaption shows the caption part.

    [AvaloniaFact]
    public void DisplayText_Default_ShowsTheValueWithThreeDecimals()
    {
        var drag = new DragValue { Value = 1.5 };
        TestWindow.Show(drag, 300, 100);

        Assert.Equal(ValueText.FormatDisplay(1.5), Parts.Find<TextBlock>(drag, "valueDisplay").Text);
    }

    [AvaloniaFact]
    public void DisplayText_Integer_ShowsAWholeNumber()
    {
        var drag = new DragValueInteger { Value = 7 };
        TestWindow.Show(drag, 300, 100);

        Assert.Equal(ValueText.FormatDisplayInteger(7), Parts.Find<TextBlock>(drag, "valueDisplay").Text);
    }

    private static void AssertShownTexts(DragValue drag, string first, string second)
    {
        CultureScope.Run("en-US", () =>
        {
            drag.Value = 7.4;
            TestWindow.Show(drag, 300, 100);
            Assert.Equal(first, Parts.Find<TextBlock>(drag, "valueDisplay").Text);

            drag.Value = 8.2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(second, Parts.Find<TextBlock>(drag, "valueDisplay").Text);
        });
    }

    [AvaloniaFact]
    public void DisplayText_OfADragValue_ShowsThreeDecimalsAndFollowsTheValue() =>
        AssertShownTexts(new DragValue(), "7.400", "8.200");

    [AvaloniaFact]
    public void DisplayText_OfADragValueInteger_ShowsNoDecimalsAndFollowsTheValue() =>
        AssertShownTexts(new DragValueInteger(), "7", "8");

    // ShownValue changes only the text. The value and its source stay.

    private static void AssertShownText(DragValue drag, double expected)
    {
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(drag.Kind.DisplayText(expected), Parts.Find<TextBlock>(drag, "valueDisplay").Text);
    }

    private static void AssertShownValueKeepsTheSource(DragValue drag)
    {
        var model = new NumberValue(4);
        drag.DataContext = model;
        drag.Bind(DragValue.ValueProperty, new Binding("Value", BindingMode.TwoWay));
        TestWindow.Show(drag, 300, 100);

        drag.ShownValue = 7;

        AssertShownText(drag, 7);
        Assert.Equal(4, drag.Value);
        Assert.Equal(4, model.Value);
    }

    [AvaloniaFact]
    public void ShownValue_Set_ChangesTheTextAndNotTheValue() =>
        AssertShownValueKeepsTheSource(new DragValue());

    [AvaloniaFact]
    public void ShownValue_SetOnADragValueInteger_ChangesTheTextAndNotTheValue() =>
        AssertShownValueKeepsTheSource(new DragValueInteger());

    [AvaloniaFact]
    public void ShownValue_SetToNull_ShowsTheValueAgain()
    {
        var drag = new DragValue { Value = 4 };
        TestWindow.Show(drag, 300, 100);

        for (var round = 0; round < 2; round++)
        {
            drag.ShownValue = 7;
            AssertShownText(drag, 7);

            drag.ShownValue = null;
            AssertShownText(drag, 4);
        }
    }

    [AvaloniaFact]
    public void CopyValueText_WithAShownValue_IsTheValue()
    {
        var drag = new DragValue { Value = 4, ShownValue = 7 };

        Assert.Equal(ValueText.Format(4), ((IValueText)drag).CopyValueText());
    }

    [AvaloniaFact]
    public void Value_ChangedWhileAShownValueIsSet_KeepsTheTextOfTheShownValue()
    {
        var drag = new DragValue { Value = 4, ShownValue = 7 };
        TestWindow.Show(drag, 300, 100);
        var raised = 0;
        drag.PropertyChanged += (_, change) =>
        {
            if (change.Property == DragValue.DisplayTextProperty)
                raised++;
        };

        drag.Value = 5;

        AssertShownText(drag, 7);
        Assert.Equal(0, raised);

        drag.ShownValue = null;
        AssertShownText(drag, 5);
    }

    // The display text follows ValueText, as the slider does: no group separator.
    [AvaloniaFact]
    public void DisplayTemplate_ALargeValue_ShowsNoGroupSeparator()
    {
        CultureScope.Run("en-US", () =>
        {
            var drag = new DragValue { Minimum = 0, Maximum = 10000, Value = 1234.5 };
            TestWindow.Show(drag, 300, 100);

            Assert.Equal("1234.500", Parts.Find<TextBlock>(drag, "valueDisplay").Text);
        });
    }

    [AvaloniaFact]
    public void DisplayTemplate_ALargeInteger_ShowsNoGroupSeparator()
    {
        CultureScope.Run("en-US", () =>
        {
            var drag = new DragValueInteger { Minimum = 0, Maximum = 10000, Value = 1234 };
            TestWindow.Show(drag, 300, 100);

            Assert.Equal("1234", Parts.Find<TextBlock>(drag, "valueDisplay").Text);
        });
    }

    [AvaloniaFact]
    public void DisplayTemplate_InlineCaption_ShowsTheCaptionInsideAndNoCaptionColumn()
    {
        var drag = new DragValue { Value = 2, Caption = "Size", Theme = Tokens.Theme("DragValueInlineCaption") };
        TestWindow.Show(drag, 300, 100);

        var area = Parts.Find<Border>(drag, "borderValueDisplay");
        var caption = Parts.Find<TextBlock>(drag, "captionDisplay");
        Assert.True(caption.IsVisible);
        Assert.Equal("Size", caption.Text);
        Assert.Equal(ValueText.FormatDisplay(2), Parts.Find<TextBlock>(drag, "valueDisplay").Text);
        Assert.Equal(drag.Bounds.Width, area.Bounds.Width);
    }

    // The places in a value: the content panel pads PaddingContent, a button takes IconSize, the parts are SpacingContent apart.
    private static double Pad => Tokens.Get<Thickness>("PaddingContent").Left;

    private static double ButtonPart => Pad + Tokens.Get<double>("IconSize") + Tokens.Get<double>("SpacingContent");

    // The sub and add buttons of a value 160 wide, and its text. The default theme has a caption column of 64.
    private static (Window Window, DragValue Drag) ShowSideButtons(string? theme)
    {
        var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, SmallChange = 0.1, Width = 160, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        if (theme == "DragValueInlineCaption")
            drag.Caption = "Speed";
        if (theme is not null)
            drag.Theme = Tokens.Theme(theme);
        var window = TestWindow.ShowWithoutClips(drag, 300, 100);
        return (window, drag);
    }

    private static Rect BoundsIn(Visual root, Control control) =>
        new(control.TranslatePoint(default, root)!.Value, control.Bounds.Size);

    private static Point CenterIn(Window window, Control control) => BoundsIn(window, control).Center;

    // A button is a hit area of ControlHeightMD at the edge of the frame. The default theme has a caption column of 64.
    [AvaloniaTheory]
    [InlineData(null, 64)]
    [InlineData("DragValuePlain", 0)]
    [InlineData("DragValueInlineCaption", 0)]
    public void Show_TheSideButtons_TakeAHitAreaOfAControlHeightAtTheEdges(string? theme, double frameLeft)
    {
        var (_, drag) = ShowSideButtons(theme);
        var height = Tokens.Get<double>("ControlHeightMD");

        Assert.Equal(new Rect(frameLeft, 0, height, height), BoundsIn(drag, Parts.Find<Button>(drag, "SubButton")));
        Assert.Equal(new Rect(drag.Bounds.Width - height, 0, height, height), BoundsIn(drag, Parts.Find<Button>(drag, "AddButton")));
    }

    // The value fills the part between the buttons, centred. With the caption inside, the caption is the part after the
    // sub button and the value is at the right of its part. A hidden button keeps its place, so the texts do not move.
    [AvaloniaTheory]
    [InlineData(null, 64)]
    [InlineData("DragValuePlain", 0)]
    [InlineData("DragValueInlineCaption", 0)]
    public void Show_TheValueText_IsAPartBetweenTheButtons(string? theme, double frameLeft)
    {
        var (_, drag) = ShowSideButtons(theme);
        var value = Parts.Find<TextBlock>(drag, "valueDisplay");
        var part = Parts.Find<Border>(drag, "displayBorder");
        var shown = BoundsIn(drag, part);

        Assert.Equal(Tokens.Get<Thickness>("PaddingText"), part.Padding);
        Assert.Equal(drag.Bounds.Width - ButtonPart, shown.Right);
        if (theme == "DragValueInlineCaption")
        {
            Assert.Equal(TextAlignment.Right, value.TextAlignment);
            Assert.Equal(ButtonPart, BoundsIn(drag, Parts.Find<Border>(drag, "captionBorder")).Left);
        }
        else
        {
            Assert.Equal(TextAlignment.Center, value.TextAlignment);
            Assert.Equal(frameLeft + ButtonPart, shown.Left);
        }

        PseudoClassInput.Force(Parts.Find<Border>(drag, "mainBorder"), ":pointerover");
        Assert.Equal(shown, BoundsIn(drag, part));
    }

    // The pointer goes over the value first, so the buttons show, then over a button.
    private static Button HoverSideButton(Window window, DragValue drag, string name)
    {
        window.MouseMove(CenterIn(window, Parts.Find<Border>(drag, "borderValueDisplay")));
        Dispatcher.UIThread.RunJobs();
        var button = Parts.Find<Button>(drag, name);
        window.MouseMove(CenterIn(window, button));
        Dispatcher.UIThread.RunJobs();
        return button;
    }

    [AvaloniaTheory]
    [InlineData("SubButton")]
    [InlineData("AddButton")]
    public void MouseMove_OverASideButton_KeepsTheHoverOfTheFrame(string name)
    {
        var (window, drag) = ShowSideButtons("DragValuePlain");
        var frame = Parts.Find<Border>(drag, "borderValueDisplay");

        var button = HoverSideButton(window, drag, name);

        Assert.Contains(":pointerover", button.Classes);
        Assert.Contains("pointerover", frame.Classes);
        Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), ((ISolidColorBrush)frame.Background!).Color);
    }

    [AvaloniaTheory]
    [InlineData("SubButton")]
    [InlineData("AddButton")]
    public void MouseMove_OverASideButton_DoesNotShowTheCursorOfADrag(string name)
    {
        var (window, drag) = ShowSideButtons("DragValuePlain");

        var button = HoverSideButton(window, drag, name);

        Assert.NotEqual(StandardCursorType.SizeWestEast.ToString(), button.Cursor?.ToString());
    }

    [AvaloniaTheory]
    [InlineData("SubButton", 0.4)]
    [InlineData("AddButton", 0.6)]
    public void Click_OnASideButton_StepsBySmallChangeAndStartsNoDrag(string name, double expected)
    {
        using var spy = new CursorSpy();
        var (window, drag) = ShowSideButtons("DragValuePlain");
        var at = CenterIn(window, HoverSideButton(window, drag, name));

        window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(":pressed", drag.Classes);

        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(expected, drag.Value, 9);
        Assert.False(drag.IsEditing);
    }

    // A point 3 inside the gap after the sub button: outside its icon, inside its hit area.
    private static Point NearTheSubButton(Window window, DragValue drag)
    {
        var frame = BoundsIn(window, Parts.Find<Border>(drag, "borderValueDisplay"));
        return new Point(frame.Left + Pad + Tokens.Get<double>("IconSize") + 3, frame.Center.Y);
    }

    [AvaloniaFact]
    public void Click_NearASideButton_StepsOnceAndStartsNoDrag()
    {
        var (window, drag) = ShowSideButtons("DragValuePlain");
        var at = NearTheSubButton(window, drag);
        window.MouseMove(at);
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(":pointerover", Parts.Find<Button>(drag, "SubButton").Classes);

        window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(":pressed", drag.Classes);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.4, drag.Value, 9);
    }

    [AvaloniaFact]
    public void PressMoveRelease_NearASideButton_ChangesNothing()
    {
        var (window, drag) = ShowSideButtons("DragValuePlain");
        var at = NearTheSubButton(window, drag);
        window.MouseMove(at);
        Dispatcher.UIThread.RunJobs();

        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Vector(10, 0));
        window.MouseUp(at + new Vector(10, 0), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.5, drag.Value, 9);
        Assert.DoesNotContain(":pressed", drag.Classes);
    }

    [AvaloniaFact]
    public void Click_OnASideButton_KeepsTheFocusOnTheOtherControl()
    {
        var other = new Button { Content = "Other", Width = 160 };
        var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, SmallChange = 0.1, Width = 160, Theme = Tokens.Theme("DragValuePlain") };
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        panel.Children.Add(other);
        panel.Children.Add(drag);
        var window = TestWindow.ShowWithoutClips(panel, 300, 100);
        other.Focus();
        Dispatcher.UIThread.RunJobs();
        var add = HoverSideButton(window, drag, "AddButton");
        var at = CenterIn(window, add);

        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.6, drag.Value, 9);
        Assert.True(other.IsFocused);
        Assert.False(add.IsFocused);
        Assert.DoesNotContain(add.GetVisualDescendants().OfType<InputElement>(), element => element.IsFocused);
    }

    [AvaloniaFact]
    public void PasteValueText_Expression_KeepsTheValue()
    {
        var drag = new DragValue { Minimum = 0, Maximum = 10, Value = 3 };
        TestWindow.Show(drag, 300, 100);
        var text = (IValueText)drag;

        Assert.False(text.CanPasteValueText("2*3"));
        text.PasteValueText("2*3");

        Assert.Equal(3, drag.Value);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("DragValueInlineCaption")]
    public void Caption_InChinese_IsDrawnInChineseAndStaysEnglish(string? theme)
    {
        var drag = new DragValue { Caption = "Position X" };
        if (theme is not null)
            drag.Theme = Tokens.Theme(theme);
        TestWindow.Show(drag, 300, 60);
        var text = drag.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "captionDisplay");

        LanguageScope.Run(new() { ["Position"] = "位置" }, () =>
        {
            Assert.Equal("位置 X", text.Text);
            Assert.Equal("Position X", drag.Caption);
        });
        Assert.Equal("Position X", text.Text);
    }
}
