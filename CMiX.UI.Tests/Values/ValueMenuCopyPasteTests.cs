using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Values;

// Copy and Paste in the menu of a value editor go through IValueText: a drag value, an integer, a slider,
// a toggle, a combo box and the color selector.
public class ValueMenuCopyPasteTests
{
    private enum Mode { Add, Multiply }

    private static T Show<T>(T editor) where T : Control
    {
        TestWindow.Show(editor, 300, 100);
        return editor;
    }

    private static IValueText Text(Control editor) => (IValueText)editor;

    private static DragValue Drag(double value = 0, string caption = "Position X") =>
        Show(new DragValue { Caption = caption, Value = value, Minimum = 0, Maximum = 10, ResetCommand = new RelayCommand(() => { }) });

    private static MenuItem Entry(Control editor, string header) =>
        ContextMenuRequest.Open(editor)!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

    private static void Click(MenuItem entry)
    {
        entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Copy_OnOneValueThenPasteOnAnother_MovesTheValue()
    {
        var clipboard = new FakeClipboard();
        var source = Drag(2.5);
        var target = Drag(9);
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(source)!, clipboard);
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(target)!, clipboard);

        Click(Entry(source, "Copy"));
        Click(Entry(target, "Paste"));

        Assert.Equal(2.5, target.Value);
    }

    [AvaloniaFact]
    public void CopyThenPaste_OnTheValuesOfAPopup_MovesTheValueAndKeepsThePopupOpen()
    {
        var source = new DragValue { Value = 2.5, Minimum = 0, Maximum = 10, ResetCommand = new RelayCommand(() => { }) };
        var target = new DragValue { Value = 9, Minimum = 0, Maximum = 10, ResetCommand = new RelayCommand(() => { }) };
        var toggle = Show(new ToggleButtonPopup { Content = "Open", PopupContent = new StackPanel { Children = { source, target } } });
        var clipboard = new FakeClipboard();
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(toggle)!, clipboard);
        toggle.Open();
        Dispatcher.UIThread.RunJobs();

        Click(Entry(source, "Copy"));
        Assert.Equal("2.5", clipboard.Text);
        Assert.True(toggle.IsChecked);

        Click(Entry(target, "Paste"));
        Assert.Equal(2.5, target.Value);
        Assert.True(toggle.IsChecked);
    }

    // An error of an async void reaches the dispatcher only when a job of the dispatcher starts it.
    private static void ClickInAJob(MenuItem entry)
    {
        Dispatcher.UIThread.Post(() => entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));
        Dispatcher.UIThread.RunJobs();
    }

    private static List<string> ErrorsOf(Control editor)
    {
        var errors = new List<string>();
        editor.AddHandler(ClipboardText.FailedEvent, (_, e) => errors.Add(e.Error));
        return errors;
    }

    [AvaloniaFact]
    public void Copy_AClipboardThatFailsTwice_RaisesTwoEventsAndTheNextCopyWorks()
    {
        var clipboard = new FakeClipboard { Error = new TimeoutException("busy") };
        var box = Drag(2.5);
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(box)!, clipboard);
        var errors = ErrorsOf(box);

        ClickInAJob(Entry(box, "Copy"));
        ClickInAJob(Entry(box, "Copy"));
        Assert.Equal(["busy", "busy"], errors);
        Assert.Equal(2.5, box.Value);

        clipboard.Error = null;
        ClickInAJob(Entry(box, "Copy"));

        Assert.Equal("2.5", clipboard.Text);
        Assert.Equal(2, errors.Count);
    }

    // The clipboard fails after the menu opened, so Paste is on.
    [AvaloniaFact]
    public void Paste_AClipboardThatFailsTwice_KeepsTheValueAndTheNextPasteWorks()
    {
        var clipboard = new FakeClipboard { Text = "7" };
        var box = Drag(2.5);
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(box)!, clipboard);
        var errors = ErrorsOf(box);

        for (var call = 1; call <= 2; call++)
        {
            clipboard.Error = null;
            var paste = Entry(box, "Paste");
            Assert.True(paste.IsEnabled);
            clipboard.Error = new TimeoutException("busy");
            ClickInAJob(paste);
            Assert.Equal(call, errors.Count);
            Assert.Equal(2.5, box.Value);
        }

        clipboard.Error = null;
        ClickInAJob(Entry(box, "Paste"));

        Assert.Equal(7, box.Value);
        Assert.Equal(2, errors.Count);
    }

    [AvaloniaFact]
    public void Open_AClipboardThatCannotBeRead_GreysPasteAndRaisesNoEvent()
    {
        var clipboard = new FakeClipboard { Text = "7", Error = new TimeoutException("busy") };
        var box = Drag(2.5);
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(box)!, clipboard);
        var errors = ErrorsOf(box);

        Assert.False(Entry(box, "Paste").IsEnabled);
        Assert.False(Entry(box, "Paste").IsEnabled);

        Assert.Empty(errors);
    }

    [AvaloniaFact]
    public void Paste_OnADragValue_KeepsTheValueInItsRange()
    {
        var box = Drag();

        Text(box).PasteValueText("50");
        Assert.Equal(10, box.Value);

        Text(box).PasteValueText("-3");
        Assert.Equal(0, box.Value);
    }

    [AvaloniaFact]
    public void Paste_OnADragValueInteger_RoundsTheValue()
    {
        var box = Show(new DragValueInteger { Value = 0, Minimum = 0, Maximum = 10 });

        Text(box).PasteValueText("3.6");

        Assert.Equal(4, box.Value);
    }

    [AvaloniaFact]
    public void Copy_ANumber_WritesItWithoutTheCulture()
    {
        var box = Drag(1.5);

        Assert.Equal("1.5", Text(box).CopyValueText());
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("NaN")]
    public void Paste_ATextThatIsNotANumber_IsRefused(string text)
    {
        var box = Drag(3);

        Assert.False(Text(box).CanPasteValueText(text));
        Text(box).PasteValueText(text);
        Assert.Equal(3, box.Value);
    }

    [AvaloniaFact]
    public void Paste_OnAReadOnlyDragValue_IsRefused()
    {
        var box = Drag(3);
        box.IsReadOnly = true;

        Assert.False(Text(box).CanPasteValueText("5"));
        Text(box).PasteValueText("5");
        Assert.Equal(3, box.Value);
    }

    [AvaloniaFact]
    public void CopyAndPaste_OnASlider_KeepTheValue()
    {
        var slider = Show(new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.25 });

        Assert.Equal("0.25", Text(slider).CopyValueText());
        Text(slider).PasteValueText("5");
        Assert.Equal(1, slider.Value);
    }

    [AvaloniaFact]
    public void CopyAndPaste_OnAToggle_KeepTheState()
    {
        var toggle = Show(new ToggleButtonCMiX { IsChecked = true });

        Assert.Equal("True", Text(toggle).CopyValueText());
        Text(toggle).PasteValueText("False");
        Assert.False(toggle.IsChecked);
        Assert.False(Text(toggle).CanPasteValueText("3"));
    }

    [AvaloniaFact]
    public void CopyAndPaste_OnACombo_UseTheNameOfTheItem()
    {
        var combo = Show(new ComboBoxCaptioned { ItemsSource = new[] { Mode.Add, Mode.Multiply }, SelectedItem = Mode.Add });

        Assert.True(Text(combo).CanCopyValueText());
        Assert.Equal("Add", Text(combo).CopyValueText());

        Text(combo).PasteValueText("multiply");
        Assert.Equal(Mode.Multiply, combo.SelectedItem);
        Assert.False(Text(combo).CanPasteValueText("Divide"));
    }

    [AvaloniaFact]
    public void Copy_OnAComboOfObjects_HasNothing()
    {
        var combo = Show(new ComboBoxCaptioned { ItemsSource = new[] { new object(), new object() } });
        combo.SelectedItem = ((object[])combo.ItemsSource)[0];

        Assert.False(Text(combo).CanCopyValueText());
        Assert.False(Text(combo).CanPasteValueText("System.Object"));
    }

    // The SelectorColor has the same menu as the other value editors.

    private static (SelectorColor Selector, StringValue Model) ShowSelector(string value = "#FF336699")
    {
        var model = new StringValue { Value = value };
        var selector = new SelectorColor { Caption = "Color", DataContext = model, Width = 200, Height = 40 };
        TestWindow.Show(selector, 300, 100);
        return (selector, model);
    }

    [AvaloniaFact]
    public void Open_TheMenuOfASelectorColor_HasTheTitleResetCopyAndPaste()
    {
        var (selector, _) = ShowSelector();

        var menu = ContextMenuRequest.Open(selector)!;

        Assert.Equal("Color", PopupTitle.GetText(menu));
        Assert.Equal(["Reset", "-", "Copy", "Paste"], menu.Items.OfType<MenuItem>().Select(item => item.Header).ToArray());
    }

    [AvaloniaFact]
    public void SelectedColor_OfASelectorColor_FollowsTheModelBothWays()
    {
        var (selector, model) = ShowSelector();

        Assert.Equal("#FF336699", Text(selector).CopyValueText());

        model.Value = "#80FF0000";
        Assert.Equal("#80FF0000", Text(selector).CopyValueText());
    }

    [AvaloniaTheory]
    [InlineData("#FF00FF00", "#FF00FF00")]
    [InlineData("#00FF00", "#FF00FF00")]
    [InlineData("  red ", "#FFFF0000")]
    public void Paste_OnASelectorColor_SetsTheModel(string text, string expected)
    {
        var (selector, model) = ShowSelector();

        Assert.True(Text(selector).CanPasteValueText(text));
        Text(selector).PasteValueText(text);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(expected, model.Value);
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("not a color")]
    [InlineData("12.5")]
    public void Paste_ATextThatIsNotAColor_IsRefused(string text)
    {
        var (selector, model) = ShowSelector();

        Assert.False(Text(selector).CanPasteValueText(text));
        Text(selector).PasteValueText(text);

        Assert.Equal("#FF336699", model.Value);
    }

    [AvaloniaFact]
    public void Reset_OnASelectorColor_RestoresTheModel()
    {
        var (selector, model) = ShowSelector();

        Click(Entry(selector, "Reset"));

        Assert.Equal("#FF000000", model.Value);
    }
}
