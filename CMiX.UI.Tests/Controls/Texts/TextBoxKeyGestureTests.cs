using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts;

// TextBoxKeyGesture shows a gesture as text. While it has the focus, it records the next key combination.
public class TextBoxKeyGestureTests
{
    private static (Window Window, TextBoxKeyGesture Box) ShowFocused(KeyGesture? gesture)
    {
        var box = new TextBoxKeyGesture { Gesture = gesture };
        var window = TestWindow.Show(box, 300, 100);
        box.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(box.IsFocused);
        return (window, box);
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Show_AGesture_ShowsItsText()
    {
        var box = new TextBoxKeyGesture { Gesture = new KeyGesture(Key.S, KeyModifiers.Control) };
        TestWindow.Show(box, 300, 100);

        Assert.Equal("Ctrl+S", box.ShownText);
    }

    [AvaloniaFact]
    public void Show_ANumberKey_ShowsTheDigit()
    {
        var box = new TextBoxKeyGesture { Gesture = new KeyGesture(Key.D1, KeyModifiers.Control) };
        TestWindow.Show(box, 300, 100);

        Assert.Equal("Ctrl+1", box.ShownText);
    }

    // The box is a box of the content panel: its text is at the edge, PaddingContent and SpacingContent from the outer edge.
    [AvaloniaFact]
    public void Show_AGesture_StartsItsTextAtTheTextEdge()
    {
        var box = new TextBoxKeyGesture { Gesture = new KeyGesture(Key.S, KeyModifiers.Control) };
        TestWindow.Show(box, 300, 100);
        var text = box.FindControl<TextBlock>("gestureText")!;

        var left = text.TranslatePoint(new Point(text.Padding.Left, 0), box)!.Value.X;

        Assert.Equal(Tokens.Get<Thickness>("PaddingText"), text.Padding);
        Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("SpacingContent"), left);
        Assert.Equal(Tokens.Get<double>("ControlHeightMD"), box.FindControl<Border>("frame")!.Bounds.Height);
    }

    [AvaloniaFact]
    public void Hover_TheBox_GivesTheFrameTheHoverFillAndOutline()
    {
        var box = new TextBoxKeyGesture();
        var window = TestWindow.Show(box, 300, 100);
        var frame = box.FindControl<Border>("frame")!;

        window.MouseMove(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2));
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("pointerover", frame.Classes);
        Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), ((ISolidColorBrush)frame.Background!).Color);
        Assert.Equal(Tokens.Color("OutlineInputHoverBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
    }

    [AvaloniaFact]
    public void Show_NoGesture_ShowsNone()
    {
        var box = new TextBoxKeyGesture();
        TestWindow.Show(box, 300, 100);

        Assert.Equal("None", box.ShownText);
    }

    // A gesture after None keeps its text on a change of the language.
    [AvaloniaFact]
    public void Show_AChangeOfTheLanguage_TranslatesTheTwoTextsAndNotTheGesture()
    {
        var words = new Dictionary<string, string> { ["None"] = "无", ["Press keys"] = "请按快捷键" };
        var (window, box) = ShowFocused(null);
        LanguageScope.Run(words, () => Assert.Equal("请按快捷键", box.ShownText));
        Assert.Equal("Press keys", box.ShownText);

        Press(window, Key.Escape);
        LanguageScope.Run(words, () => Assert.Equal("无", box.ShownText));
        Assert.Equal("None", box.ShownText);

        box.Gesture = new KeyGesture(Key.S, KeyModifiers.Control);
        LanguageScope.Run(words, () => Assert.Equal("Ctrl+S", box.ShownText));
        Assert.Equal("Ctrl+S", box.ShownText);
    }

    [AvaloniaFact]
    public void KeyDown_WhileFocused_RecordsTheChord()
    {
        var (window, box) = ShowFocused(null);

        Press(window, Key.Z, RawInputModifiers.Control | RawInputModifiers.Shift);

        Assert.Equal(KeyGesture.Parse("Ctrl+Shift+Z"), box.Gesture);
        Assert.False(box.IsFocused);
        Assert.Equal("Ctrl+Shift+Z", box.ShownText);
    }

    [AvaloniaFact]
    public void KeyDown_AModifierAlone_RecordsNothing()
    {
        var old = new KeyGesture(Key.S, KeyModifiers.Control);
        var (window, box) = ShowFocused(old);

        Press(window, Key.LeftCtrl, RawInputModifiers.Control);
        Press(window, Key.LeftShift, RawInputModifiers.Shift);

        Assert.Equal(old, box.Gesture);
        Assert.True(box.IsFocused);
        Assert.Equal("Press keys", box.ShownText);
    }

    [AvaloniaFact]
    public void Escape_WhileFocused_KeepsTheOldGesture()
    {
        var old = new KeyGesture(Key.S, KeyModifiers.Control);
        var (window, box) = ShowFocused(old);

        Press(window, Key.Escape);

        Assert.Equal(old, box.Gesture);
        Assert.False(box.IsFocused);
    }

    [AvaloniaFact]
    public void Backspace_WhileFocused_ClearsTheGesture()
    {
        var (window, box) = ShowFocused(new KeyGesture(Key.S, KeyModifiers.Control));

        Press(window, Key.Back);

        Assert.Null(box.Gesture);
    }

    [AvaloniaFact]
    public void Box_WithoutResetCommand_HasNoMenu()
    {
        var box = new TextBoxKeyGesture();
        TestWindow.Show(box, 300, 100);

        Assert.False(ContextMenuOpener.HasMenu(box));
    }

    [AvaloniaFact]
    public void Box_WithResetCommand_HasAResetMenuThatRunsIt()
    {
        var ran = false;
        var box = new TextBoxKeyGesture { ResetCommand = new RelayCommand(() => ran = true) };
        TestWindow.Show(box, 300, 100);

        MenuEntries.Click(ContextMenuRequest.Open(box)!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")));

        Assert.True(ran);
    }

    [AvaloniaFact]
    public void Focus_TheBox_ShowsTheRecordingLook()
    {
        var (_, box) = ShowFocused(null);
        var frame = box.FindControl<Border>("frame")!;

        Assert.True(box.Classes.Contains(":recording"));
        Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), ((ISolidColorBrush)frame.Background!).Color);
        Assert.Equal(Tokens.Color("OutlineInputBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
    }

    // A press ends the recording as PressEndsMode says: a right press cancels and is taken, a left press outside the box commits.

    private sealed record Shown(Window Window, TextBoxKeyGesture Box, Border Other);

    private static Shown ShowWithOther(KeyGesture? gesture)
    {
        var box = new TextBoxKeyGesture { Gesture = gesture, ResetCommand = new RelayCommand(() => { }) };
        var other = new Border { Height = 40, Background = Brushes.Gray };
        var window = TestWindow.Show(new StackPanel { Children = { box, other } }, 300, 200);
        return new Shown(window, box, other);
    }

    private static void StartRecording(Shown shown)
    {
        shown.Box.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(shown.Box.IsFocused);
    }

    [AvaloniaFact]
    public void LeftPress_OutsideWhileRecording_EndsTheRecordingAndKeepsTheGesture()
    {
        var shown = ShowWithOther(new KeyGesture(Key.S, KeyModifiers.Control));
        StartRecording(shown);
        Press(shown.Window, Key.Back);

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, shown.Other));

        Assert.False(shown.Box.IsFocused);
        Assert.False(shown.Box.Classes.Contains(":recording"));
        Assert.Null(shown.Box.Gesture);
    }

    [AvaloniaFact]
    public void RightPress_WhileRecording_PutsBackTheOldGestureAndOpensNoMenu()
    {
        var old = new KeyGesture(Key.S, KeyModifiers.Control);
        var shown = ShowWithOther(old);
        StartRecording(shown);
        Press(shown.Window, Key.Back);

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, shown.Box), MouseButton.Right);

        Assert.False(shown.Box.IsFocused);
        Assert.Equal(old, shown.Box.Gesture);
        Assert.Null(shown.Box.ContextMenu);
    }

    [AvaloniaFact]
    public void RightPress_WhenNotRecording_OpensTheResetMenu()
    {
        var shown = ShowWithOther(new KeyGesture(Key.S, KeyModifiers.Control));

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, shown.Box), MouseButton.Right);

        Assert.True(shown.Box.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void ContextRequest_WhileRecording_OpensNoMenu()
    {
        var box = new TextBoxKeyGesture { ResetCommand = new RelayCommand(() => { }) };
        TestWindow.Show(box, 300, 100);
        box.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(box.IsFocused);

        ContextMenuInput.Request(box);

        Assert.Null(box.ContextMenu);
    }
}
