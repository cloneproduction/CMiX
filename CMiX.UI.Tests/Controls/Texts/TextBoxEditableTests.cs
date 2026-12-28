// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Texts;
using CMiX.UI.KeyHints;
using CMiX.UI.Popups.Input;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts;

// The name of an entry: a text that a double tap turns into an input, with a suffix that follows the text.
public class TextBoxEditableTests
{
    private sealed record Shown(Window Window, TextBoxEditable Box, TextBlock Text, TextBox Input, Button Other);

    // The box and a second focusable control, so the box can lose the focus.
    private static Shown Show(string text = "Layer 1", Control? suffix = null)
    {
        var box = new TextBoxEditable { Text = text, Suffix = suffix };
        var other = new Button { Content = "other", Focusable = true };
        var window = TestWindow.Show(new StackPanel { Children = { box, other } }, 400, 200);
        return new Shown(window, box, box.FindControl<TextBlock>("textDisplay")!, box.FindControl<TextBox>("inputValue")!, other);
    }

    // The box in an entry of a list that has its own menu.
    private static (Shown Shown, Border Entry) ShowInAnEntry()
    {
        var box = new TextBoxEditable { Text = "Name" };
        var entry = new Border
        {
            Width = 200,
            Height = 30,
            Child = box,
            ContextMenu = new ContextMenu { ItemsSource = new[] { new MenuItem { Header = "Rename" } } }
        };
        var window = TestWindow.Show(entry, 300, 200);
        var shown = new Shown(window, box, box.FindControl<TextBlock>("textDisplay")!, box.FindControl<TextBox>("inputValue")!, new Button());
        return (shown, entry);
    }

    private static void StartEdit(Shown shown, string newText)
    {
        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        shown.Input.Text = newText;
    }

    private static void Press(Window window, Key key, PhysicalKey physicalKey)
    {
        window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
        Dispatcher.UIThread.RunJobs();
    }

    // Raises a double tap on a control, as the pointer would. Tells if a handler took it.
    private static bool DoubleTap(Window window, Control source)
    {
        var pressed = new PointerPressedEventArgs(source, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), window, new Point(5, 5), 2,
            new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None);
        var tapped = new TappedEventArgs(InputElement.DoubleTappedEvent, pressed);
        source.RaiseEvent(tapped);
        Dispatcher.UIThread.RunJobs();
        return tapped.Handled;
    }

    private static void DoubleClick(Window window, Point point)
    {
        window.UpdateLayout();
        TestWindow.Render();
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void RightClick(Window window, Control control) =>
        PointerInput.Click(window, control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value, MouseButton.Right);

    private static double SuffixLeft(Shown shown, Control suffix) => suffix.TranslatePoint(new Point(0, 0), shown.Window)!.Value.X;

    // The start of the edit: a double tap on the text starts it, a double tap on the rest of the entry is left to the entry.

    [AvaloniaFact]
    public void DoubleTap_OnTheText_StartsTheEditModeAndHandlesTheTap()
    {
        var shown = Show();

        var handled = DoubleTap(shown.Window, shown.Text);

        Assert.True(shown.Input.IsVisible);
        Assert.True(handled);
    }

    [AvaloniaFact]
    public void DoubleTap_OnTheText_SetsIsEditing()
    {
        var shown = Show();

        DoubleTap(shown.Window, shown.Text);

        Assert.True(shown.Box.IsEditing);
    }

    [AvaloniaFact]
    public void Enter_AfterADoubleTap_CommitsTheTextAndClearsIsEditing()
    {
        var shown = Show("Layer.001");
        DoubleTap(shown.Window, shown.Text);
        shown.Input.Text = "Floor";

        Press(shown.Window, Key.Enter, PhysicalKey.Enter);

        Assert.Equal("Floor", shown.Box.Text);
        Assert.False(shown.Box.IsEditing);
        Assert.False(shown.Input.IsVisible);
    }

    [AvaloniaFact]
    public void Escape_AfterADoubleTap_KeepsTheOldTextAndClearsIsEditing()
    {
        var shown = Show("Layer.001");
        DoubleTap(shown.Window, shown.Text);
        shown.Input.Text = "Floor";

        Press(shown.Window, Key.Escape, PhysicalKey.Escape);

        Assert.Equal("Layer.001", shown.Box.Text);
        Assert.False(shown.Box.IsEditing);
        Assert.False(shown.Input.IsVisible);
    }

    [AvaloniaFact]
    public void RightClick_AfterADoubleTap_CancelsTheEditAndOpensNoMenu()
    {
        var (shown, entry) = ShowInAnEntry();
        DoubleTap(shown.Window, shown.Text);
        shown.Input.Text = "Floor";

        RightClick(shown.Window, shown.Box);

        Assert.Equal("Name", shown.Box.Text);
        Assert.False(shown.Box.IsEditing);
        Assert.False(shown.Input.IsVisible);
        Assert.False(entry.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void DoubleTap_OnAHighlightedText_StartsTheEditModeWithTheWholeText()
    {
        var shown = Show();
        shown.Box.HighlightText = "Layer";
        var display = Assert.IsType<TextBlockHighlighted>(shown.Text);
        Assert.NotNull(display.HighlightRun);

        var handled = DoubleTap(shown.Window, shown.Text);

        Assert.True(shown.Input.IsVisible);
        Assert.True(handled);
        Assert.Equal("Layer 1", shown.Input.Text);
    }

    [AvaloniaFact]
    public void DoubleTap_OnTheTextOfAReadOnlyBox_LeavesTheTapToTheEntryAndStartsNoEdit()
    {
        var shown = Show();
        shown.Box.IsReadOnly = true;

        var handled = DoubleTap(shown.Window, shown.Text);
        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        Assert.False(shown.Input.IsVisible);
        Assert.False(handled);
        Assert.False(shown.Box.IsEditing);
    }

    [AvaloniaFact]
    public void DoubleTap_AwayFromTheText_LeavesTheTapToTheEntry()
    {
        var shown = Show();
        var rest = (Grid)shown.Box.Content!;

        var handled = DoubleTap(shown.Window, rest);

        Assert.False(shown.Input.IsVisible);
        Assert.False(handled);
    }

    [AvaloniaFact]
    public void DoubleTap_InTheInputWhileEditing_KeepsTheEditModeAndHandlesTheTap()
    {
        var shown = Show();
        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(shown.Input.IsVisible);

        var handled = DoubleTap(shown.Window, shown.Input);

        Assert.True(shown.Input.IsVisible);
        Assert.True(handled);
    }

    [AvaloniaFact]
    public void DoubleClick_OnTheTextOrTheEntry_StartsTheEditModeOnTheTextOnly()
    {
        var shown = Show();
        var onText = shown.Text.TranslatePoint(new Point(shown.Text.Bounds.Width / 2, shown.Text.Bounds.Height / 2), shown.Window)!.Value;
        var away = shown.Box.TranslatePoint(new Point(shown.Box.Bounds.Width - 20, shown.Box.Bounds.Height / 2), shown.Window)!.Value;

        DoubleClick(shown.Window, away);
        Assert.False(shown.Input.IsVisible);

        DoubleClick(shown.Window, onText);
        Assert.True(shown.Input.IsVisible);
    }

    // The end of the edit: Enter commits, Escape and a removal from the tree cancel, an empty text keeps the old one.

    [AvaloniaFact]
    public void Escape_DuringAnEdit_KeepsTheOldText()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "Floor");

        Press(shown.Window, Key.Escape, PhysicalKey.Escape);

        Assert.Equal("Layer.001", shown.Box.Text);
        Assert.False(shown.Input.IsVisible);
        Assert.False(shown.Box.IsEditing);
        Assert.False(shown.Box.HasTopLevelHandlers);
    }

    [AvaloniaFact]
    public void Enter_DuringAnEdit_CommitsTheText()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "Floor");

        Press(shown.Window, Key.Enter, PhysicalKey.Enter);

        Assert.Equal("Floor", shown.Box.Text);
        Assert.False(shown.Input.IsVisible);
    }

    [AvaloniaFact]
    public void Edit_AndMoveAway_ShowsTheConfirmAndCancelHintsUntilTheEnd()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "Floor");
        var other = shown.Other.TranslatePoint(new Point(shown.Other.Bounds.Width / 2, shown.Other.Bounds.Height / 2), shown.Window)!.Value;

        shown.Window.MouseMove(other);
        Dispatcher.UIThread.RunJobs();
        Assert.Same(TextBoxEditable.EditingHints, KeyHintPointer.GetContent(shown.Window)?.Hints);

        Press(shown.Window, Key.Enter, PhysicalKey.Enter);

        Assert.NotSame(TextBoxEditable.EditingHints, KeyHintPointer.GetContent(shown.Window)?.Hints);
    }

    [AvaloniaFact]
    public void Detach_DuringAnEdit_KeepsTheOldTextAndRemovesTheHandlers()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "Floor");
        Assert.True(shown.Box.HasTopLevelHandlers);

        shown.Window.Content = new Border();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Layer.001", shown.Box.Text);
        Assert.False(shown.Input.IsVisible);
        Assert.False(shown.Box.HasTopLevelHandlers);
    }

    [AvaloniaFact]
    public void Enter_WithAnEmptyText_KeepsTheOldText()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, string.Empty);

        Press(shown.Window, Key.Enter, PhysicalKey.Enter);

        Assert.Equal("Layer.001", shown.Box.Text);
        Assert.False(shown.Input.IsVisible);
    }

    [AvaloniaFact]
    public void Enter_WithOnlySpaces_KeepsTheOldText()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "   ");

        Press(shown.Window, Key.Enter, PhysicalKey.Enter);

        Assert.Equal("Layer.001", shown.Box.Text);
    }

    [AvaloniaFact]
    public void LostFocus_WithAnEmptyText_KeepsTheOldText()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, string.Empty);

        shown.Other.Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Layer.001", shown.Box.Text);
    }

    [AvaloniaFact]
    public void Edit_AfterAnEmptyText_ShowsTheOldTextAgain()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, string.Empty);
        Press(shown.Window, Key.Enter, PhysicalKey.Enter);

        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Layer.001", shown.Input.Text);
    }

    [AvaloniaFact]
    public void LostFocus_WithoutAnEdit_WritesNoStaleText()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "Floor");
        shown.Box.IsEditing = false;
        shown.Other.Focus();
        Dispatcher.UIThread.RunJobs();
        shown.Box.Text = "Changed outside";

        shown.Other.Focus();
        shown.Input.Focus();
        shown.Other.Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Changed outside", shown.Box.Text);
    }

    // The menu of the entry: it does not open in the edit mode, nor on the right click that ends the edit mode.

    [AvaloniaFact]
    public void ContextRequest_OutsideTheEditMode_OpensTheMenuOfTheEntry()
    {
        var (shown, entry) = ShowInAnEntry();

        ContextMenuInput.Request(shown.Input);

        Assert.True(entry.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void ContextRequest_WhileEditing_OpensNoMenu()
    {
        var (shown, entry) = ShowInAnEntry();
        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        ContextMenuInput.Request(shown.Input);

        Assert.False(entry.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void ContextRequest_AfterADoubleClickEditMode_OpensNoMenu()
    {
        var (shown, entry) = ShowInAnEntry();
        DoubleTap(shown.Window, shown.Text);
        Assert.True(shown.Input.IsVisible);

        ContextMenuInput.Request(shown.Input);

        Assert.False(entry.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void RightClick_WhileEditing_EndsTheEditAndKeepsTheMenuClosed()
    {
        var (shown, entry) = ShowInAnEntry();
        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        RightClick(shown.Window, shown.Box);

        Assert.False(shown.Box.IsEditing);
        Assert.False(shown.Input.IsVisible);
        Assert.False(entry.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void ContextRequest_AfterTheRightClickThatEndedEditing_OpensTheMenu()
    {
        var (shown, entry) = ShowInAnEntry();
        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        RightClick(shown.Window, shown.Box);

        ContextMenuInput.Request(shown.Input);

        Assert.True(entry.ContextMenu!.IsOpen);
    }

    // A press ends the edit as PressEndsMode says: a right press cancels and is taken, a left press outside the input commits.

    [AvaloniaFact]
    public void RightPress_OutsideWhileEditing_CancelsAndOpensNoMenuOnTheControlUnderIt()
    {
        var shown = Show("Layer.001");
        var requests = 0;
        shown.Other.ContextRequested += (_, e) => { requests++; e.Handled = true; };
        StartEdit(shown, "Floor");

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, shown.Other), MouseButton.Right);

        Assert.Equal("Layer.001", shown.Box.Text);
        Assert.False(shown.Input.IsVisible);
        Assert.Equal(0, requests);
    }

    [AvaloniaFact]
    public void LeftPress_OutsideWhileEditing_CommitsAndThePressGoesOn()
    {
        var shown = Show("Layer.001");
        var clicks = 0;
        shown.Other.Click += (_, _) => clicks++;
        StartEdit(shown, "Floor");

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, shown.Other));

        Assert.Equal("Floor", shown.Box.Text);
        Assert.False(shown.Input.IsVisible);
        Assert.Equal(1, clicks);
    }

    [AvaloniaFact]
    public void LeftPress_InTheInputWhileEditing_KeepsTheEdit()
    {
        var shown = Show("Layer.001");
        StartEdit(shown, "Floor");

        PointerInput.Click(shown.Window, shown.Input, MouseButton.Left);

        Assert.True(shown.Input.IsVisible);
        Assert.Equal("Floor", shown.Input.Text);
        Assert.Equal("Layer.001", shown.Box.Text);
    }

    [AvaloniaFact]
    public void LeftPress_OutsideAPopupWithARename_CommitsTheTypedName()
    {
        var box = new TextBoxEditable { Text = "Layer.001", Width = 200 };
        var toggle = new ToggleButton { Content = "Open", Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        var popup = new Popup { Child = new Border { Background = Brushes.Gray, Padding = new Thickness(10), Child = box } };
        TogglePopup.SetToggle(popup, toggle);
        PopupClose.SetClosesOnPointerAway(popup, false);
        var below = new Button { Content = "Below", Width = 200, Height = 40, Margin = new Thickness(600, 300, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        var window = TestWindow.Show(new StackPanel { Children = { toggle, popup, below } }, 1200, 800);
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        box.FindControl<TextBox>("inputValue")!.Text = "Floor";

        PointerInput.Click(window, PointerInput.CenterOf(window, below));

        Assert.Equal("Floor", box.Text);
        Assert.False(box.IsEditing);
    }

    // The layout: the text is as wide as its text and does not move when the edit starts. The suffix follows the text.

    [AvaloniaFact]
    public void Show_TheText_IsAsWideAsItsTextAndNotAsTheBox()
    {
        var shown = Show("Layer 1");

        Assert.True(shown.Text.Bounds.Width < shown.Box.Bounds.Width / 2, $"The text is {shown.Text.Bounds.Width} px wide in a box of {shown.Box.Bounds.Width} px.");
    }

    [AvaloniaFact]
    public void Show_AnEmptyName_KeepsATextToDoubleTap()
    {
        var shown = Show("");
        var height = Tokens.Get<double>("ControlHeightMD");

        Assert.True(shown.Box.FindControl<Border>("textDisplayBorder")!.Bounds.Width >= height);
    }

    [AvaloniaFact]
    public void Edit_AnyText_KeepsTheTextInTheSamePlace()
    {
        var box = new TextBoxEditable { Text = "Layer 1", FontSize = 12.5 };
        TestWindow.Show(box, 300, 60);
        var grid = (Grid)box.Content!;
        var block = box.FindControl<TextBlock>("textDisplay")!;
        var shownOrigin = block.TranslatePoint(new Point(block.Padding.Left, block.Padding.Top), grid)!.Value;

        box.IsEditing = true;
        box.FindControl<TextBox>("inputValue")!.IsVisible = true;
        Dispatcher.UIThread.RunJobs();
        var presenter = box.GetVisualDescendants().OfType<TextPresenter>().First();
        var editedOrigin = presenter.TranslatePoint(new Point(0, 0), grid)!.Value;

        Assert.Equal(shownOrigin.X, editedOrigin.X);
        Assert.Equal(shownOrigin.Y, editedOrigin.Y);
    }

    // The edit box of a name has the fill of an input and no outline.
    [AvaloniaFact]
    public void Edit_AnyText_ShowsTheInputFillAndNoOutline()
    {
        var shown = Show();

        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        var border = shown.Input.GetVisualDescendants().OfType<Border>().First(part => part.Name == "border");
        var fill = "SurfaceInputBrush";
        if (shown.Input.IsFocused)
            fill = "SurfaceInputPressedBrush";

        Assert.Equal(default, border.BorderThickness);
        Assert.Equal(Tokens.Color(fill), ((ISolidColorBrush)border.Background!).Color);
    }

    // The text is a text part: it starts at the padding of a text, in the display and in the edit box, which has no outline.
    [AvaloniaFact]
    public void Edit_AnyText_StartsTheTextAtThePaddingOfAText()
    {
        var box = new TextBoxEditable { Text = "Layer 1" };
        TestWindow.Show(box, 300, 60);
        var grid = (Grid)box.Content!;
        var block = box.FindControl<TextBlock>("textDisplay")!;
        var start = Tokens.Get<Thickness>("PaddingText").Left;

        Assert.Equal(start, block.TranslatePoint(new Point(block.Padding.Left, 0), grid)!.Value.X);

        box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        var presenter = box.GetVisualDescendants().OfType<TextPresenter>().First();

        Assert.Equal(start, presenter.TranslatePoint(new Point(0, 0), grid)!.Value.X);
    }

    [AvaloniaFact]
    public void Show_AnyText_KeepsTheSuffixAtAFixedDistanceFromItsEnd()
    {
        var suffix = new Border { Width = 20, Height = 10 };
        var shown = Show(suffix: suffix);

        var text = shown.Box.FindControl<Border>("textDisplayBorder")!;
        var textRight = text.TranslatePoint(new Point(text.Bounds.Width, 0), shown.Window)!.Value.X;

        Assert.Equal(4, SuffixLeft(shown, suffix) - textRight, 1);
    }

    [AvaloniaFact]
    public void Show_ALongerText_MovesTheSuffix()
    {
        var shortSuffix = new Border { Width = 20, Height = 10 };
        var shortLeft = SuffixLeft(Show("A", shortSuffix), shortSuffix);

        var longSuffix = new Border { Width = 20, Height = 10 };
        var longLeft = SuffixLeft(Show("A much longer name", longSuffix), longSuffix);

        Assert.True(longLeft > shortLeft);
    }

    [AvaloniaFact]
    public void Show_TheSuffix_IsCenteredInTheHeightOfTheBox()
    {
        var suffix = new Border { Width = 20, Height = 10 };
        var shown = Show(suffix: suffix);

        var middle = suffix.TranslatePoint(new Point(0, suffix.Bounds.Height / 2), shown.Box)!.Value.Y;

        Assert.Equal(shown.Box.Bounds.Height / 2, middle, 1);
    }

    [AvaloniaFact]
    public void Edit_TheText_HidesTheSuffix()
    {
        var suffix = new Border { Width = 20, Height = 10 };
        var shown = Show(suffix: suffix);
        Assert.True(suffix.IsEffectivelyVisible);

        shown.Box.IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        Assert.False(suffix.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Show_ABoxWithoutASuffix_KeepsTheTextPlace()
    {
        var withSuffix = Show(suffix: new Border { Width = 20, Height = 10 }).Text.Bounds;

        var withoutSuffix = Show().Text.Bounds;

        Assert.Equal(withoutSuffix, withSuffix);
    }

    private const string LongName = "A very long name that never fits in a box of four hundred pixels, whatever the font of the test machine is";

    [AvaloniaFact]
    public void Show_ALongTextWithATrimming_TrimsItAndKeepsTheSuffixInTheBox()
    {
        var suffix = new Border { Width = 20, Height = 10 };
        var shown = Show(LongName, suffix);

        shown.Box.TextTrimming = TextTrimming.CharacterEllipsis;
        Dispatcher.UIThread.RunJobs();

        Assert.True(shown.Text.TextLayout.TextLines[0].HasCollapsed);
        Assert.Equal(20, suffix.Bounds.Width);
        Assert.True(SuffixLeft(shown, suffix) + suffix.Bounds.Width <= shown.Box.Bounds.Width);
    }

    [AvaloniaFact]
    public void Show_ALongTextWithNoTrimming_StaysAsWideAsItsText()
    {
        var shown = Show(LongName);

        Assert.False(shown.Text.TextLayout.TextLines[0].HasCollapsed);
        Assert.True(shown.Text.Bounds.Width > shown.Box.Bounds.Width);
    }

    [AvaloniaFact]
    public void Show_ATextThatFitsWithATrimming_KeepsItsWidth()
    {
        var shown = Show();
        var width = shown.Text.Bounds.Width;

        shown.Box.TextTrimming = TextTrimming.CharacterEllipsis;
        Dispatcher.UIThread.RunJobs();

        Assert.False(shown.Text.TextLayout.TextLines[0].HasCollapsed);
        Assert.Equal(width, shown.Text.Bounds.Width);
    }

    // The shown name: the box shows 模糊 and Text keeps Blur.

    private static Shown ShowBlur()
    {
        var shown = Show("Blur");
        shown.Box.ShownText = "模糊";
        Dispatcher.UIThread.RunJobs();
        return shown;
    }

    private static void EndEdit(Shown shown, string end)
    {
        switch (end)
        {
            case "Enter":
                Press(shown.Window, Key.Enter, PhysicalKey.Enter);
                break;
            case "Tab":
                Press(shown.Window, Key.Tab, PhysicalKey.Tab);
                break;
            case "Escape":
                Press(shown.Window, Key.Escape, PhysicalKey.Escape);
                break;
            case "Press outside":
                PointerInput.Click(shown.Window, shown.Other, MouseButton.Left);
                break;
            case "Lost focus":
                shown.Other.Focus();
                Dispatcher.UIThread.RunJobs();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(end), end, "Not an end of an edit.");
        }
    }

    private static void AssertShown(string shownText, Shown shown)
    {
        Assert.False(shown.Box.IsEditing);
        Assert.Equal(shownText, shown.Text.Text);
        Assert.Equal(shownText, shown.Input.Text);
    }

    [AvaloniaTheory]
    [InlineData("Enter")]
    [InlineData("Tab")]
    [InlineData("Press outside")]
    [InlineData("Lost focus")]
    [InlineData("Escape")]
    public void ShownText_AnEditWithNoChange_WritesNothing(string end)
    {
        var shown = ShowBlur();
        var writes = 0;
        shown.Box.PropertyChanged += (_, e) => writes += e.Property == TextBoxEditable.TextProperty ? 1 : 0;

        for (var i = 0; i < 2; i++)
        {
            shown.Box.IsEditing = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("模糊", shown.Input.Text);
            Assert.Equal("模糊", shown.Input.SelectedText);

            EndEdit(shown, end);

            AssertShown("模糊", shown);
            Assert.Equal("Blur", shown.Box.Text);
            Assert.Equal(0, writes);
        }
    }

    [AvaloniaTheory]
    [InlineData("", "Enter")]
    [InlineData("  ", "Enter")]
    [InlineData("", "Lost focus")]
    [InlineData("Floor", "Escape")]
    public void ShownText_ATextThatIsNotWritten_PutsBackTheShownText(string typed, string end)
    {
        var shown = ShowBlur();

        for (var i = 0; i < 2; i++)
        {
            StartEdit(shown, typed);
            EndEdit(shown, end);

            AssertShown("模糊", shown);
            Assert.Equal("Blur", shown.Box.Text);
        }
    }

    [AvaloniaTheory]
    [InlineData("Enter")]
    [InlineData("Tab")]
    [InlineData("Press outside")]
    [InlineData("Lost focus")]
    public void ShownText_ATypedText_IsWritten(string end)
    {
        var shown = ShowBlur();

        StartEdit(shown, "背景");
        EndEdit(shown, end);

        Assert.Equal("背景", shown.Box.Text);
    }

    // The language changes while the box is open. The box keeps its text, and the end of the edit shows the new language.
    [AvaloniaTheory]
    [InlineData("模糊", "Blur", "Enter")]
    [InlineData("Blur", "模糊", "Enter")]
    [InlineData("模糊", "Blur", "Lost focus")]
    [InlineData("Blur", "模糊", "Lost focus")]
    [InlineData("模糊", "Blur", "Escape")]
    public void ShownText_ChangedDuringAnEdit_WritesNothingAndShowsAtTheEnd(string atStart, string atEnd, string end)
    {
        var shown = Show("Blur");

        for (var i = 0; i < 2; i++)
        {
            shown.Box.ShownText = atStart;
            shown.Box.IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            shown.Box.ShownText = atEnd;
            Assert.Equal(atStart, shown.Input.Text);

            EndEdit(shown, end);

            AssertShown(atEnd, shown);
            Assert.Equal("Blur", shown.Box.Text);
        }
    }
}
