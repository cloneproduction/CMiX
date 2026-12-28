using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Frames;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Prompts;

// The question about the unsaved changes: the frame of the menus, a warning, the text, and three buttons.
public class UnsavedChangesPromptTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private Window Owner()
    {
        var owner = windows.Add(new Window { Width = 600, Height = 400 });
        owner.Show();
        Dispatcher.UIThread.RunJobs();
        return owner;
    }

    private static DialogMessage Dialog() => new(UnsavedChangesPrompt.Options);

    private static async Task<UnsavedChangesChoice> Answer(Task<DialogMessageResult> result) =>
        UnsavedChangesPrompt.ToChoice(await result);

    private static Button ButtonNamed(Control dialog, string name) =>
        dialog.GetVisualDescendants().OfType<Button>().Single(button => button.Name == name);

    [AvaloniaFact]
    public void Show_TheDialog_HasTheWarningTheQuestionAndThreeButtons()
    {
        var dialog = Dialog();
        dialog.Show(Owner());
        Dispatcher.UIThread.RunJobs();

        var texts = dialog.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text).ToList();
        Assert.Contains("Save change before closing ?", texts);
        Assert.Equal("Save", ButtonNamed(dialog, "SaveButton").Content);
        Assert.Equal("Don't Save", ButtonNamed(dialog, "DontSaveButton").Content);
        Assert.Equal("Cancel", ButtonNamed(dialog, "CancelButton").Content);
        Assert.Equal("Warning", dialog.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IsVisible).IconKey);
    }

    [AvaloniaFact]
    public void Options_InChineseThenInEnglish_HaveTheTextsOfTheLanguage()
    {
        string[] chinese = ["关闭前是否保存更改？", "保存", "不保存", "取消"];
        string[] english = ["Save change before closing ?", "Save", "Don't Save", "Cancel"];

        LanguageScope.ChangeTwoTimes(() => Assert.Equal(chinese, Texts()), () => Assert.Equal(english, Texts()));

        static string[] Texts()
        {
            var options = UnsavedChangesPrompt.Options;
            return [options.Text, .. options.Buttons.Select(button => button.Caption)];
        }
    }

    [AvaloniaFact]
    public void Show_TheDialog_UsesTheFrameOfTheMenusAndFlyouts()
    {
        var dialog = Dialog();
        dialog.Show(Owner());
        Dispatcher.UIThread.RunJobs();

        Assert.Single(dialog.GetVisualDescendants().OfType<PopupFrame>());
    }

    [AvaloniaTheory]
    [InlineData("SaveButton", UnsavedChangesChoice.Save)]
    [InlineData("DontSaveButton", UnsavedChangesChoice.DontSave)]
    [InlineData("CancelButton", UnsavedChangesChoice.Cancel)]
    public async Task Click_EachButton_ClosesTheDialogWithItsChoice(string buttonName, UnsavedChangesChoice expected)
    {
        var dialog = Dialog();
        var answer = Answer(dialog.ShowDialog<DialogMessageResult>(Owner()));
        Dispatcher.UIThread.RunJobs();

        ButtonNamed(dialog, buttonName).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(expected, await answer);
    }

    [AvaloniaFact]
    public async Task Press_Escape_IsCancel()
    {
        var dialog = Dialog();
        var answer = Answer(dialog.ShowDialog<DialogMessageResult>(Owner()));
        Dispatcher.UIThread.RunJobs();

        dialog.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = dialog });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(UnsavedChangesChoice.Cancel, await answer);
    }

    [AvaloniaFact]
    public async Task Press_Enter_IsSave()
    {
        var dialog = Dialog();
        var answer = Answer(dialog.ShowDialog<DialogMessageResult>(Owner()));
        Dispatcher.UIThread.RunJobs();

        dialog.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = dialog });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(UnsavedChangesChoice.Save, await answer);
    }

    [AvaloniaFact]
    public async Task Close_TheDialogWithoutAnAnswer_IsCancel()
    {
        var dialog = Dialog();
        var answer = Answer(dialog.ShowDialog<DialogMessageResult>(Owner()));
        Dispatcher.UIThread.RunJobs();

        dialog.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(UnsavedChangesChoice.Cancel, await answer);
    }
}
